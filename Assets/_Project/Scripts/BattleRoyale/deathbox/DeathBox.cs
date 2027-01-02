// PATH: Assets/_Project/Scripts/BattleRoyale/deathbox/DeathBox.cs
//
// صندوق الموت. مكانش موجود في المشروع خالص — لا كلاس ولا كلمة DeathBox.
// اللي كان بيحصل: PlayerStateMachine.Die() بيعمل راجدول وبس، واللي كان شايله بيختفي معاه.
//
// الملف ده بيعمل:
//   • الصندوق بياخد كل اللي كان مع اللاعب + بانر
//   • المحتوى مرتّب ٧ أقسام (سلاح → بقاء) زي المرجع
//   • لمعان بلون أعلى فئة جواه
//   • بيختفي لما يفضى ومفيش بانر
//   • فيزياء + سكون بعد ٥ ثواني
//   • الإنعاش في المكان: ٧ ثواني، بترجع فوق الصندوق بـ٢٠ صحة
//   • قفل لكل لاعب يمنع التكرار
//
// سطور التحقق: DBOX_SPAWN · DBOX_TAKE · DBOX_EMPTY · DBOX_DESPAWN
//             · DBOX_SLEEP · DBOX_INPLACE_START · DBOX_INPLACE_DONE · DBOX_INPLACE_LOCK

using System.Collections.Generic;
using Mirror;
using UnityEngine;
using Awlamy.BattleRoyale.Inventory;
using Reshyl.Inventory;

namespace Awlamy.BattleRoyale.DeathBox
{
    /// <summary>ترتيب الأقسام السبعة — ده اللي بيخلي اللاعب يلاقي اللي محتاجه تحت النار.</summary>
    public enum BoxSection { Weapon = 0, Ammo = 1, Gear = 2, Heal = 3, Grenade = 4, Attachment = 5, Survival = 6 }

    [RequireComponent(typeof(NetworkIdentity))]
    public class DeathBox : NetworkBehaviour
    {
        public const int SectionCount = 7;
        public const float InPlaceRespawnSeconds = 7f;
        public const int InPlaceRespawnHealth = 20;
        public const float InPlaceLockoutSeconds = 180f;   // «كام دقيقة» في المرجع
        public const float SleepAfterSeconds = 5f;

        [Header("الشكل")]
        [SerializeField] private float _size = 0.9f;
        [SerializeField] private float _glowIntensity = 2.2f;

        // ── متزامن ────────────────────────────────────────────────
        [SyncVar] private int _itemCount;
        [SyncVar] private int _topSection = -1;
        [SyncVar] private Color _glowColor = Color.white;
        [SyncVar] private bool _hasBanner;
        [SyncVar] private string _ownerId = "";
        [SyncVar] private int _killCount;

        public int ItemCount => _itemCount;
        public bool HasBanner => _hasBanner;
        public string OwnerId => _ownerId;
        public int KillCount => _killCount;

        // ── سيرفر ─────────────────────────────────────────────────
        private readonly List<InventoryCore.Slot> _contents = new List<InventoryCore.Slot>();
        private readonly Dictionary<uint, double> _lastInPlaceAt = new Dictionary<uint, double>();
        private Rigidbody _rb;
        private float _restTimer;
        private bool _asleep;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            if (_rb == null) _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 18f;
            _rb.drag = 1.5f;
            _rb.angularDrag = 3f;
        }

        // ── التهيئة ───────────────────────────────────────────────
        [Server]
        public void ServerInit(string ownerId, List<InventoryCore.Slot> contents, bool hasBanner, int killCount)
        {
            _ownerId = ownerId ?? "";
            _killCount = killCount;
            _hasBanner = hasBanner;

            _contents.Clear();
            if (contents != null) _contents.AddRange(contents);

            // ثبّت على أقرب أرض — لو مات في الهوا أو نزل من حرف
            SnapToGround();

            Refresh();
            Debug.Log($"DBOX_SPAWN owner={_ownerId} items={_contents.Count} banner={_hasBanner} kills={_killCount} pos={transform.position.x:F1},{transform.position.z:F1}");
        }

        [Server]
        private void SnapToGround()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 2f, Vector3.down, out var hit, 200f))
                transform.position = hit.point + Vector3.up * (_size * 0.5f + 0.05f);
        }

        /// <summary>بيحدّث المتزامن بعد أي تغيير في المحتوى.</summary>
        [Server]
        private void Refresh()
        {
            _itemCount = 0;
            for (int i = 0; i < _contents.Count; i++) _itemCount += Mathf.Max(1, _contents[i].Amount);

            int best = -1;
            Color bestColor = Color.white;
            float bestRank = -1f;

            for (int i = 0; i < _contents.Count; i++)
            {
                var item = Lookup(_contents[i].ItemId);
                int sec = (int)SectionOf(_contents[i].ItemId, item);
                if (sec > best) best = sec;

                float rank = RarityRank(_contents[i].ItemId, item);
                if (rank > bestRank) { bestRank = rank; bestColor = ColorOf(_contents[i].ItemId, item); }
            }

            _topSection = best;
            _glowColor = _contents.Count > 0 ? bestColor : Color.white;

            ApplyGlow();
        }

        // ── السحب ─────────────────────────────────────────────────
        [Command(requiresAuthority = false)]
        public void CmdTake(string itemId, int amount, NetworkConnectionToClient sender = null)
        {
            if (!isServer || sender == null) return;
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;

            int taken = 0;
            for (int i = _contents.Count - 1; i >= 0 && taken < amount; i--)
            {
                if (_contents[i].ItemId != itemId) continue;
                int take = Mathf.Min(_contents[i].Amount, amount - taken);
                var s = _contents[i];
                s.Amount -= take;
                taken += take;
                if (s.Amount <= 0) _contents.RemoveAt(i); else _contents[i] = s;
            }

            if (taken == 0) { Debug.Log($"DBOX_TAKE miss item={itemId}"); return; }

            Debug.Log($"DBOX_TAKE item={itemId} amount={taken} left={_contents.Count} by={sender.connectionId}");
            Refresh();

            if (_contents.Count == 0 && !_hasBanner)
            {
                Debug.Log($"DBOX_EMPTY owner={_ownerId}");
                Invoke(nameof(ServerDespawn), 0.5f);
            }
        }

        [Server]
        public void ServerTakeBanner()
        {
            if (!_hasBanner) return;
            _hasBanner = false;
            Debug.Log($"DBOX_BANNER taken owner={_ownerId}");
            if (_contents.Count == 0) Invoke(nameof(ServerDespawn), 0.5f);
        }

        [Server]
        private void ServerDespawn()
        {
            if (_contents.Count > 0 || _hasBanner) return;
            Debug.Log($"DBOX_DESPAWN owner={_ownerId}");
            NetworkServer.Destroy(gameObject);
        }

        // ── الإنعاش في المكان ─────────────────────────────────────
        [Command(requiresAuthority = false)]
        public void CmdRequestInPlaceRespawn(NetworkConnectionToClient sender = null)
        {
            if (!isServer || sender == null || sender.identity == null) return;

            uint id = sender.identity.netId;

            if (_lastInPlaceAt.TryGetValue(id, out double last) &&
                NetworkTime.time - last < InPlaceLockoutSeconds)
            {
                Debug.Log($"DBOX_INPLACE_LOCK netId={id} left={InPlaceLockoutSeconds - (NetworkTime.time - last):F0}");
                return;
            }

            var psm = sender.identity.GetComponent<PlayerStateMachine>();
            if (psm == null) return;
            if (!psm.IsDead) { Debug.Log($"DBOX_INPLACE_REJECT netId={id} reason=alive"); return; }

            _lastInPlaceAt[id] = NetworkTime.time;

            // الرجوع بياخد ٧ ثواني — أطول من إنعاش الزميل (٦) وده مقصود
            StartCoroutine(InPlaceRespawn(sender.identity, psm));
        }

        private System.Collections.IEnumerator InPlaceRespawn(NetworkIdentity identity, PlayerStateMachine psm)
        {
            Debug.Log($"DBOX_INPLACE_START netId={identity.netId} seconds={InPlaceRespawnSeconds}");

            // شعاع أخضر للسما — مبني من الكود، مفيش شغل فني
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "RespawnBeam";
            var bc = beam.GetComponent<Collider>(); if (bc != null) Destroy(bc);
            beam.transform.position = transform.position + Vector3.up * 60f;
            beam.transform.localScale = new Vector3(0.6f, 60f, 0.6f);
            var mr = beam.GetComponent<MeshRenderer>();
            var mat = new Material(Shader.Find("Unlit/Color"));
            mat.color = new Color(0.2f, 1f, 0.45f, 0.35f);
            mr.material = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            yield return new WaitForSeconds(InPlaceRespawnSeconds);

            if (beam != null) Destroy(beam);

            if (identity == null || psm == null) yield break;

            var pos = transform.position + Vector3.up * 1.2f;
            psm.ServerReviveAt(pos, InPlaceRespawnHealth);

            // الدرع بيتجدد لوحده — بيرجع نص الدرع فورًا والباقي مع الوقت
            var armor = identity.GetComponent<ArmorSystem>();
            if (armor != null) armor.ServerAddArmor(Mathf.RoundToInt(armor.MaxArmor * 0.5f));

            Debug.Log($"DBOX_INPLACE_DONE netId={identity.netId} hp={InPlaceRespawnHealth} pos={pos.x:F1},{pos.z:F1}");

            // ٢ يناير: البانر كان بيتاخدش — ServerTakeBanner صفر مستدعي، فـ_hasBanner بيفضل true
            // وServerDespawn بيرجع دايمًا والصندوق ما بيختفيش. الإنعاش في المكان هو استهلاك البانر.
            if (_hasBanner)
            {
                ServerTakeBanner();
                Debug.Log($"DBOX_BANNER_CONSUMED netId={identity.netId} owner={_ownerId}");
            }
            else Debug.Log($"DBOX_BANNER_NONE netId={identity.netId} owner={_ownerId}");
        }

        // ── الفيزياء ──────────────────────────────────────────────
        [ServerCallback]
        private void FixedUpdate()
        {
            if (_asleep || _rb == null) return;

            if (_rb.velocity.sqrMagnitude < 0.02f && Mathf.Abs(_rb.angularVelocity.sqrMagnitude) < 0.02f)
            {
                _restTimer += Time.fixedDeltaTime;
                if (_restTimer >= SleepAfterSeconds)
                {
                    _rb.isKinematic = true;
                    _asleep = true;
                    Debug.Log($"DBOX_SLEEP owner={_ownerId} after={SleepAfterSeconds}s");
                }
            }
            else _restTimer = 0f;
        }

        // ── الشكل ─────────────────────────────────────────────────
        [Server]
        private void ApplyGlow()
        {
            var rend = GetComponent<MeshRenderer>();
            if (rend == null) return;

            var mat = rend.material;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", _glowColor * (_contents.Count > 0 ? _glowIntensity : 0f));
            mat.color = _glowColor * 0.7f;
        }

        // ── التصنيف ───────────────────────────────────────────────
        private static Item Lookup(string id)
        {
            var all = Resources.FindObjectsOfTypeAll<Item>();
            for (int i = 0; i < all.Length; i++) if (all[i] != null && all[i].id == id) return all[i];
            return null;
        }

        /// <summary>القسم السبعة. بيعتمد على ItemCatalog للشفاء والدرع والذخيرة، والباقي بالمعرّف.</summary>
        public static BoxSection SectionOf(string itemId, Item item = null)
        {
            if (string.IsNullOrEmpty(itemId)) return BoxSection.Survival;

            var spec = ItemCatalog.Get(itemId);
            if (spec != null)
            {
                switch (spec.Kind)
                {
                    case ItemCatalog.Kind.Heal: return BoxSection.Heal;
                    case ItemCatalog.Kind.Ammo: return BoxSection.Ammo;
                    case ItemCatalog.Kind.Armor:
                    case ItemCatalog.Kind.Helmet:
                    case ItemCatalog.Kind.Bag:
                    case ItemCatalog.Kind.Scope: return BoxSection.Gear;
                }
            }

            string id = itemId.ToLowerInvariant();
            if (id.Contains("grenade") || id.Contains("frag") || id.Contains("arc") || id.Contains("thermite")) return BoxSection.Grenade;
            if (id.Contains("scope") || id.Contains("barrel") || id.Contains("mag") || id.Contains("stock")) return BoxSection.Attachment;
            if (id.Contains("ammo")) return BoxSection.Ammo;
            if (id.Contains("med") || id.Contains("syringe") || id.Contains("battery") || id.Contains("cell") || id.Contains("phoenix")) return BoxSection.Heal;
            if (item != null && item.isEquippable && item.equipmentSlot != null &&
                item.equipmentSlot.name.ToLowerInvariant().Contains("weapon")) return BoxSection.Weapon;

            return BoxSection.Survival;
        }

        private static float RarityRank(string itemId, Item item)
        {
            if (item == null) return 0f;
            var c = item.color;
            // الأحمر/الذهبي أعلى من الرمادي — تقدير من اللون لحد ما يبقى فيه جدول فئات
            return c.r * 2f + c.g + c.b * 0.5f;
        }

        private static Color ColorOf(string itemId, Item item)
        {
            if (item != null && item.color != Color.white) return item.color;
            switch (SectionOf(itemId, item))
            {
                case BoxSection.Weapon: return new Color(1f, 0.85f, 0.3f);
                case BoxSection.Heal: return new Color(0.35f, 1f, 0.45f);
                case BoxSection.Ammo: return new Color(0.8f, 0.8f, 0.85f);
                case BoxSection.Gear: return new Color(0.45f, 0.7f, 1f);
                case BoxSection.Grenade: return new Color(1f, 0.5f, 0.2f);
                case BoxSection.Attachment: return new Color(0.6f, 0.9f, 1f);
                default: return new Color(0.9f, 0.9f, 0.9f);
            }
        }

        /// <summary>قايمة المحتوى مرتّبة سبعة أقسام — للواجهة.</summary>
        public List<InventoryCore.Slot> SortedContents()
        {
            var copy = new List<InventoryCore.Slot>(_contents);
            copy.Sort((a, b) => SectionOf(a.ItemId).CompareTo(SectionOf(b.ItemId)));
            return copy;
        }
    }
}
