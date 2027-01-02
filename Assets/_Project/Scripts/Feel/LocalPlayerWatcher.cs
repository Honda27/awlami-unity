// LocalPlayerWatcher.cs — مصدر واحد لأحداث اللاعب المحلي، بيشتغل على العميل والسيرفر.
// ملف جديد. مابيلمسش أي ملف موجود.
//
// ليه ده موجود:
//   [متوقف] PlayerHealth.ApplyDamage بترفض على العميل ("سيرفر-سلطة")، وأحداث OnAnyDamage/OnAnyDeath
//   بتتنادى على السيرفر بس. يعني أي هزّة أو إشعار أو XP متوصّل بالأحداث دي
//   كان هيشتغل على الهوست بس، واللاعب العادي مش هيشوف حاجة.
//
//   الحل: الصحة IsAlive/Health عليهم [SyncVar] — يعني بتوصل للعميل.
//   الفايل ده بيراقب اللاعب المحلي كل فريم ويطلّع الأحداث من الفرق.
//
// الأحداث:
//   Damaged(amount, healthBefore, healthAfter)
//   Died()
//   WeaponChanged(name)
//   DistanceStep(meters)
//
// سطور التحقق: LOCAL_READY · LOCAL_DAMAGE · LOCAL_DEATH · LOCAL_WEAPON

using System;
using UnityEngine;

namespace Awlamy.Feel
{
    public sealed class LocalPlayerWatcher : MonoBehaviour
    {
        public static LocalPlayerWatcher Instance { get; private set; }

        public event Action<float, float, float> Damaged;   // (amount, before, after)
        public event Action Died;
        public event Action<string> WeaponChanged;
        public event Action<int> DistanceStep;

#if AWLAMI_PLAYER_HEALTH_PRESENT
        PlayerHealth _player;
        GameObject _phOwner;
        PlayerHealth _phCached;
#endif
        int _lastHealth = -1;
        bool _lastAlive = true;
        string _lastWeapon = "";
        Vector3 _lastPos;
        bool _hasPos;
        float _distanceBuffer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("LocalPlayerWatcher");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LocalPlayerWatcher>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Debug.Log("LOCAL_READY");
        }

        void Update()
        {
            var net = Mirror.NetworkClient.localPlayer;
            if (net == null)
            {
#if AWLAMI_PLAYER_HEALTH_PRESENT
                _player = null;
#endif
                _lastHealth = -1;
                _hasPos = false;
                return;
            }

#if AWLAMI_PLAYER_HEALTH_PRESENT
            if (_phOwner != net.gameObject)
            {
                _phOwner = net.gameObject;
                _phCached = net.GetComponent<PlayerHealth>();
            }
            var ph = _phCached;
            if (ph == null) return;
            if (_player != ph)
            {
                _player = ph;
                _lastHealth = ph.Health;
                _lastAlive = ph.IsAlive;
                Debug.Log($"LOCAL_READY player={net.netId} hp={ph.Health}/{ph.MaxHealth}");
                return;
            }

            // الصحة
            int hp = ph.Health;
            if (_lastHealth >= 0 && hp != _lastHealth)
            {
                float delta = _lastHealth - hp;
                if (delta > 0f)
                {
                    Damaged?.Invoke(delta, _lastHealth, hp);
                    Debug.Log($"LOCAL_DAMAGE amount={delta:F0} hp={hp}/{ph.MaxHealth}");
                }
            }
            _lastHealth = hp;

            // الموت
            if (_lastAlive && !ph.IsAlive)
            {
                Died?.Invoke();
                Debug.Log("LOCAL_DEATH");
            }
            _lastAlive = ph.IsAlive;
#endif // AWLAMI_PLAYER_HEALTH_PRESENT

            // السلاح — من اللاعب نفسه، مش من مكوّن الصحة
            var w = net.GetComponentInChildren<WeaponBase>(true);
            string wname = (w != null && w.gameObject.activeInHierarchy) ? w.gameObject.name : "";
            if (wname != _lastWeapon)
            {
                bool first = _lastWeapon.Length == 0;
                _lastWeapon = wname;
                if (!first && wname.Length > 0)
                {
                    WeaponChanged?.Invoke(wname);
                    Debug.Log($"LOCAL_WEAPON name={wname}");
                }
            }

            // المسافة
            var pos = net.transform.position;
            if (!_hasPos) { _lastPos = pos; _hasPos = true; }
            else
            {
                _distanceBuffer += Vector3.Distance(_lastPos, pos);
                _lastPos = pos;
                if (_distanceBuffer >= 1f)
                {
                    int m = Mathf.FloorToInt(_distanceBuffer);
                    _distanceBuffer -= m;
                    DistanceStep?.Invoke(m);
                }
            }
        }
    }
}
