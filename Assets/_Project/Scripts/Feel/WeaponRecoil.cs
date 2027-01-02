// WeaponRecoil.cs — ارتداد السلاح: زاوية رأسية وأفقية عشوائية + زمن رجوع + sway.
// بيتنادى من أي سلاح عند الإطلاق. سطور التحقق: RECOIL_READY · RECOIL_KICK

using UnityEngine;

namespace Awlamy.Feel
{
    public sealed class WeaponRecoil : MonoBehaviour
    {
        public static WeaponRecoil Instance { get; private set; }

        [Header("المدى")]
        [SerializeField] float _verticalMin = 0.6f, _verticalMax = 1.6f;
        [SerializeField] float _horizontalMin = -0.5f, _horizontalMax = 0.5f;

        [Header("الرجوع")]
        [SerializeField] float _recoverySeconds = 0.28f;
        [SerializeField] float _swayAmount = 0.35f;
        [SerializeField] float _swaySpeed = 1.6f;

        float _pitch, _yaw;          // الإزاحة الحالية
        float _pitchVel, _yawVel;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("WeaponRecoil");
            Instance = go.AddComponent<WeaponRecoil>();
            DontDestroyOnLoad(go);          // R89.2 — من غيرها بيتعمل في أول مشهد وبيضيع في اللي بعده
            Debug.Log("RECOIL_READY");
        }

        public void Kick(float scale = 1f)
        {
            // ٢ يناير — الكيك درجة لكل طلقة، مش سرعة لكل فريم
            _pitch += Random.Range(_verticalMin, _verticalMax) * scale;
            _yaw += Random.Range(_horizontalMin, _horizontalMax) * scale;
            Debug.Log($"RECOIL_KICK pitch={_pitch:F2} yaw={_yaw:F2}");
        }

        /// <summary>الإزاحة الحالية اللي الكاميرا بتضيفها على دورانها.</summary>
        public Vector2 CurrentOffset()
        {
            float sway = Mathf.Sin(Time.time * _swaySpeed) * _swayAmount * 0.05f;
            return new Vector2(_pitch, _yaw + sway);
        }

        void Update()
        {
            // ٢ يناير — k = 1 − exp(−dt/τ): نفس الرجوع على ٣٠ و٦٠ و١٢٠ فريم
            float k = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, _recoverySeconds));
            _pitch = Mathf.Lerp(_pitch, 0f, k);
            _yaw = Mathf.Lerp(_yaw, 0f, k);
            _pitchVel = 0f; _yawVel = 0f;
        }
    }
}
