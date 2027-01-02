// PATH: Assets/_Project/Scripts/Player/StanceController.cs
//
// السكن والانزلاق والتسلق. الأرقام من STANCES-01 (apexlegends.wiki.gg/wiki/Movement، ٢ يناير ٢٠٢٧).
//
// الأرقام:
//   جري           ٧٫٥٩     جري بالسلاح   ٦٫٦٠  (-١٣٪)
//   مشي           ٥٫٠٧     مشي بالسلاح   ٤٫٤١  (-١٣٪)
//   سكن           ٢٫٣٤
//   regen         ٣٫٠٤     (-٤٠٪ وبيمنع الجري)
//   انزلاق        ~١ ثانية على أرض مستوية
//   تسلق          ~٦ متر
//   انبطاح        مفيش — مش في المرجع
//
// تلات قرارات تصميم من المرجع، وكلها في الكود:
//   ١. السكن trigger مش toggle — ولو بتجري بيدخلك انزلاق.
//   ٢. التسلق ٦ متر = أقل من دورين.
//   ٣. مفيش انبطاح. الزحف بس وأنت بتنزف (موجود في DownedState).
//
// سطور التحقق: STANCE_STAND · STANCE_CROUCH · STANCE_SLIDE · STANCE_SLIDE_END
//             · STANCE_CLIMB · STANCE_MANTLE · STANCE_LAND · STANCE_SPEED

using StarterAssets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Awlamy.Player
{
    public class StanceController : MonoBehaviour
    {
        // ── الأرقام — من المرجع ────────────────────────────────────
        public const float WalkSpeed = 5.07f;
        public const float SprintSpeed = 7.59f;
        public const float CrouchSpeed = 2.34f;
        public const float ArmedMultiplier = 0.87f;     // -١٣٪
        public const float RegenMultiplier = 0.60f;     // -٤٠٪
        public const float SlideSeconds = 1.0f;
        public const float ClimbMaxMeters = 6f;
        public const float ClimbSpeedMps = 3.0f;
        public const float ClimbLateralMps = 1.6f;
        public const float LandingShockSeconds = 0.35f;

        public enum Stance { Standing = 0, Crouching = 1, Sliding = 2, Climbing = 3 }

        [Header("المراجع")]
        [SerializeField] private ThirdPersonController _tpc;
        [SerializeField] private CharacterController _cc;

        [Header("الانزلاق")]
        [Tooltip("مضاعف السرعة أول الانزلاق — أعلى من الجري")]
        [SerializeField] private float _slideBoost = 1.15f;
        [SerializeField] private float _slideMinSpeed = CrouchSpeed;

        [Header("التسلق")]
        [SerializeField] private float _climbProbeDistance = 0.7f;
        [SerializeField] private LayerMask _climbMask = ~0;

        [Header("الارتفاع")]
        [SerializeField] private float _standHeight = 1.8f;
        [SerializeField] private float _crouchHeight = 1.2f;

        public Stance Current { get; private set; } = Stance.Standing;
        public float SpeedNow { get; private set; }

        private bool _crouchHeld;
        private bool _weaponOut;
        private bool _regenInUse;
        private bool _sprinting;

        private float _slideTimer;
        private float _slideSpeed;
        private Vector3 _slideDir;

        private float _climbLeft;
        private float _climbCooldown;

        private float _landTimer;
        private bool _wasGrounded = true;
        private float _fallPeakSpeed;

        void Awake()
        {
            if (_tpc == null) _tpc = GetComponent<ThirdPersonController>();
            if (_cc == null) _cc = GetComponent<CharacterController>();
            if (_cc != null) _standHeight = _cc.height;
        }

        void Start()
        {
            Debug.Log($"STANCE_READY crouch={CrouchSpeed} walk={WalkSpeed} sprint={SprintSpeed} climb={ClimbMaxMeters}m slide={SlideSeconds}s");
        }

        // ── مدخلات من برّه (زر موبايل) ────────────────────────────
        public void SetCrouchHeld(bool held) => _crouchHeld = held;
        public void SetWeaponOut(bool armed) => _weaponOut = armed;
        public void SetRegenInUse(bool usingIt) => _regenInUse = usingIt;

        void Update()
        {
            ReadInput();
            TickSlide();
            TickClimb();
            TickLanding();
            ApplySpeeds();
        }

        void ReadInput()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool c = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
                if (c != _crouchHeld)
                {
                    _crouchHeld = c;
                    if (c) OnCrouchPressed();
                }

                // التسلق: مسك Space وأنت في الهوا وملزوق في حيطة
                if (kb.spaceKey.wasPressedThisFrame) TryStartClimb();
            }

            if (_tpc != null) _sprinting = _tpc.SprintSpeed > WalkSpeed;
        }

        // ── السكن والانزلاق ──────────────────────────────────────
        void OnCrouchPressed()
        {
            if (Current == Stance.Climbing) return;

            // ١. السكن trigger: لو بتجري بيدخلك انزلاق، مش سكن
            if (Current == Stance.Standing && IsSprinting())
            {
                StartSlide();
                return;
            }

            Current = Stance.Crouching;
            SetHeight(_crouchHeight);
            Debug.Log($"STANCE_CROUCH speed={CrouchSpeed} armed={_weaponOut}");
        }

        bool IsSprinting()
        {
            if (_cc == null) return false;
            var v = new Vector3(_cc.velocity.x, 0f, _cc.velocity.z);
            return v.magnitude > WalkSpeed * 0.9f;
        }

        void StartSlide()
        {
            Current = Stance.Sliding;
            _slideTimer = SlideSeconds;
            _slideDir = _cc != null && new Vector3(_cc.velocity.x, 0, _cc.velocity.z).sqrMagnitude > 0.01f
                ? new Vector3(_cc.velocity.x, 0, _cc.velocity.z).normalized
                : transform.forward;

            float entry = _cc != null ? new Vector3(_cc.velocity.x, 0, _cc.velocity.z).magnitude : SprintSpeed;
            _slideSpeed = Mathf.Max(entry, SprintSpeed) * _slideBoost;

            SetHeight(_crouchHeight);
            Debug.Log($"STANCE_SLIDE start entry={entry:F2} speed={_slideSpeed:F2} seconds={SlideSeconds}");
        }

        void TickSlide()
        {
            if (Current != Stance.Sliding) return;

            _slideTimer -= Time.deltaTime;

            // ~١ ثانية قبل ما التباطؤ يبدأ، بعدها بينزل لمشي السكن
            if (_slideTimer <= 0f)
            {
                Current = _crouchHeld ? Stance.Crouching : Stance.Standing;
                if (Current == Stance.Standing) SetHeight(_standHeight);
                Debug.Log($"STANCE_SLIDE_END next={Current} speed={SpeedNow:F2}");
                return;
            }

            // الميل بيطوّل الانزلاق — من المرجع، والمنحدر الحاد بيبقى تسارع
            if (_cc != null && _cc.isGrounded)
            {
                var normal = Vector3.up;
                if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 1.2f))
                    normal = hit.normal;

                float slope = Vector3.Angle(Vector3.up, normal);
                if (slope > 8f) _slideTimer += Time.deltaTime * 0.5f;   // منحدر = بيتطول
                if (slope > 35f) _slideSpeed += 6f * Time.deltaTime;     // حاد = تسارع
            }

            _slideSpeed = Mathf.MoveTowards(_slideSpeed, _slideMinSpeed, 4f * Time.deltaTime);
        }

        // ── التسلق ───────────────────────────────────────────────
        void TryStartClimb()
        {
            if (Current == Stance.Climbing) return;
            if (_climbCooldown > 0f) return;
            if (_cc == null) return;

            Vector3 origin = transform.position + Vector3.up * (_cc.height * 0.5f);
            if (!Physics.Raycast(origin, transform.forward, out var hit, _climbProbeDistance, _climbMask))
            {
                Debug.Log("STANCE_CLIMB reject=no_wall");
                return;
            }

            // الحيط لازم يكون رأسي فعلاً — ٧٥° وطالع
            float slope = Vector3.Angle(Vector3.up, hit.normal);
            if (slope < 75f) { Debug.Log($"STANCE_CLIMB reject=slope angle={slope:F0}"); return; }

            Current = Stance.Climbing;
            _climbLeft = ClimbMaxMeters;
            Debug.Log($"STANCE_CLIMB start max={ClimbMaxMeters}m surface={hit.collider.name}");
        }

        void TickClimb()
        {
            // 2027-01-02: أثناء التسلق TPC بيقفل حركته وجاذبيته، والكاميرا بتفضل شغالة.
            // من غير ده الجاذبية بتتنافس مع صعود التسلق في نفس الفريم.
            if (_tpc != null) _tpc.ExternalMovementControl = (Current == Stance.Climbing);

            if (Current != Stance.Climbing)
            {
                if (_climbCooldown > 0f) _climbCooldown -= Time.deltaTime;
                return;
            }

            if (_cc == null) { Current = Stance.Standing; return; }

            // مسكنا الحيطة؟
            Vector3 origin = transform.position + Vector3.up * (_cc.height * 0.5f);
            if (!Physics.Raycast(origin, transform.forward, out var hit, _climbProbeDistance * 1.4f, _climbMask))
            {
                EndClimb("lost_wall");
                return;
            }

            if (Vector3.Angle(Vector3.up, hit.normal) < 70f) { EndClimb("slope_end"); return; }
            if (_climbLeft <= 0f) { TryMantle(); return; }

            float up = ClimbSpeedMps * Time.deltaTime;
            _climbLeft -= up;

            // حركة جانبية من غير ما تسيب الحيط
            var kb = Keyboard.current;
            float lateral = 0f;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) lateral -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) lateral += 1f;
            }

            Vector3 move = Vector3.up * up
                         + transform.right * (lateral * ClimbLateralMps * Time.deltaTime)
                         - hit.normal * 0.01f;   // يفضل ملزوق

            _cc.Move(move);
        }

        void TryMantle()
        {
            // ١٠. لو لقيت حافة بتطلع عليها — لو مفيش، بترجع تنزل
            Vector3 chest = transform.position + Vector3.up * (_cc.height * 0.6f);
            if (!Physics.Raycast(chest, transform.forward, out var wall, 1.0f, _climbMask))
            {
                EndClimb("no_edge");
                return;
            }

            Vector3 ledge = wall.point + Vector3.up * 0.1f + transform.forward * 0.6f;
            if (Physics.Raycast(ledge + Vector3.up * 1.5f, Vector3.down, out var top, 2.0f, _climbMask))
            {
                _cc.enabled = false;
                transform.position = top.point + Vector3.up * 0.1f;
                _cc.enabled = true;
                Current = Stance.Standing;
                SetHeight(_standHeight);
                Debug.Log($"STANCE_MANTLE at={top.point.y:F1} from={transform.position.y:F1}");
                return;
            }

            EndClimb("no_ledge");
        }

        void EndClimb(string why)
        {
            Current = _crouchHeld ? Stance.Crouching : Stance.Standing;
            _climbCooldown = 0.35f;
            Debug.Log($"STANCE_CLIMB end reason={why} left={_climbLeft:F1}m");
        }

        // ── الهبوط ───────────────────────────────────────────────
        void TickLanding()
        {
            if (_cc == null) return;

            bool grounded = _cc.isGrounded;

            if (!grounded)
            {
                var v = _cc.velocity;
                _fallPeakSpeed = Mathf.Max(_fallPeakSpeed, -v.y);
            }
            else if (!_wasGrounded)
            {
                // ١٤. مفيش ضرر سقوط — بس landing shock بيبطّأ لحظة
                _landTimer = LandingShockSeconds;
                Debug.Log($"STANCE_LAND fall={_fallPeakSpeed:F1}m/s shock={LandingShockSeconds}s damage=0");
                _fallPeakSpeed = 0f;
            }

            _wasGrounded = grounded;
            if (_landTimer > 0f) _landTimer -= Time.deltaTime;
        }

        // ── السرعة ───────────────────────────────────────────────
        void ApplySpeeds()
        {
            if (_tpc == null) return;

            float baseWalk = WalkSpeed;
            float baseSprint = SprintSpeed;

            // ١٢. شيل السلاح = -١٣٪
            if (_weaponOut)
            {
                baseWalk *= ArmedMultiplier;
                baseSprint *= ArmedMultiplier;
            }

            // ١٣. regen = -٤٠٪ وبيمنع الجري
            if (_regenInUse)
            {
                baseWalk = WalkSpeed * RegenMultiplier;   // ٣٫٠٤
                baseSprint = baseWalk;                    // مفيش جري
            }

            switch (Current)
            {
                case Stance.Sliding:
                    baseWalk = _slideSpeed;
                    baseSprint = _slideSpeed;
                    break;

                case Stance.Crouching:
                    baseWalk = CrouchSpeed;
                    baseSprint = CrouchSpeed;             // السكن بيمنع الجري
                    break;

                case Stance.Climbing:
                    baseWalk = 0f;                        // بيتحرك من TickClimb
                    baseSprint = 0f;
                    break;
            }

            // الهبوط بيبطّأ لحظة
            if (_landTimer > 0f)
            {
                baseWalk *= 0.6f;
                baseSprint *= 0.6f;
            }

            _tpc.MoveSpeed = baseWalk;
            _tpc.SprintSpeed = baseSprint;
            SpeedNow = baseWalk;
        }

        void SetHeight(float h)
        {
            if (_cc == null) return;
            _cc.height = h;
            _cc.center = new Vector3(0f, h * 0.5f, 0f);
        }

        /// <summary>لما تمسك السلاح أو تسيبه — من WeaponSwitcher أو HUD.</summary>
        public void NotifyWeaponOut(bool armed) => _weaponOut = armed;

        /// <summary>لما تبدأ/تخلص شفاء — من HealingController.</summary>
        public void NotifyRegenInUse(bool usingIt) => _regenInUse = usingIt;
    }
}
