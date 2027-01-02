// PATH: Assets/_Project/Scripts/World/SandStorm.cs
//
// الرمل المتحرك. **جديد** — المشروع مكانش فيه أي رمل أصلاً.
//
// التصميم: نظام جزيئات واحد بيتبع اللاعب، وبيشتغل بس لما يكون واقف في منطقة رمل
// (SurfaceField.IsSand). مش ٦٤ emitter على الخريطة — واحد بيتحرك.
//
// مبنى من الكود بالكامل: مفيش prefab ومفيش صورة ومفيش شغل فني.
//
// سطور التحقق: SAND_READY · SAND_ON · SAND_OFF

using UnityEngine;

namespace Awlamy.World
{
    public class SandStorm : MonoBehaviour
    {
        [Header("الجزيئات")]
        [SerializeField] private int _maxParticles = 400;
        [SerializeField] private float _rateOverSand = 90f;      // جزيء/ث وانت في الرمل
        [SerializeField] private float _lifetime = 2.2f;
        [SerializeField] private float _size = 0.16f;

        [Header("الحركة")]
        [SerializeField] private float _windSpeed = 6.5f;        // م/ث
        [SerializeField] private Vector3 _windDir = new Vector3(1f, 0.15f, 0.35f);
        [SerializeField] private float _followHeight = 1.6f;
        [SerializeField] private float _spawnRadius = 22f;

        [Header("التحقق")]
        [SerializeField] private float _recheckSeconds = 0.4f;

        private ParticleSystem _ps;
        private ParticleSystem.EmissionModule _emission;
        private Transform _target;
        private float _nextCheck;
        private bool _on;

        private static bool _booted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (_booted) return;      // مرة واحدة — مش محتاجين بحث في المشهد
            _booted = true;
            var go = new GameObject("SandStorm");
            go.AddComponent<SandStorm>();
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            BuildParticles();
            BuildRenderer();

            Awlamy.Core.Mark.Line($"SAND_READY max={_maxParticles} rate={_rateOverSand} wind={_windSpeed}m/s radius={_spawnRadius}m");
        }

        // ── الجزيئات والحركة ────────────────────────────────────────────
        void BuildParticles()
        {
            var main = _ps.main;
            main.loop = true;
            main.startLifetime = _lifetime;
            main.startSpeed = 0f;                     // الحركة من velocityOverLifetime
            main.startSize = _size;
            main.startColor = new Color(0.86f, 0.76f, 0.52f, 0.55f);
            main.maxParticles = _maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.02f;

            var emission = _ps.emission;
            emission.rateOverTime = 0f;               // بيتشغّل بس فوق الرمل
            _emission = emission;

            var shape = _ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = _spawnRadius;
            shape.radiusThickness = 1f;

            var vel = _ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            Vector3 w = _windDir.normalized * _windSpeed;
            vel.x = w.x;
            vel.y = w.y;
            vel.z = w.z;

            var size = _ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1f));

            var col = _ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.25f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
        }

        // ── الرسم ──────────────────────────────────────────────────────
        void BuildRenderer()
        {
            var renderer = _ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = new Material(Shader.Find("Sprites/Default")) { name = "SandMat" };
            // سطر SAND_READY واحد بس — موجود في Awake (الدمج كان جاب نسختين)
        }

        void Update()
        {
            if (Time.time < _nextCheck) { Follow(); return; }
            _nextCheck = Time.time + _recheckSeconds;

            FindTarget();
            if (_target == null) { SetOn(false); return; }

            // الرمل بيشتغل بس فوق أرض رمل فعلية
            SetOn(SurfaceField.IsSand(_target.position.x, _target.position.z));
            Follow();
        }

        void Follow()
        {
            if (_target == null) return;
            var p = _target.position;
            transform.position = new Vector3(p.x, p.y + _followHeight, p.z);
        }

        void SetOn(bool on)
        {
            if (on == _on) return;
            _on = on;

            _emission.rateOverTime = on ? _rateOverSand : 0f;

            Awlamy.Core.Mark.Line(on ? "SAND_ON" : "SAND_OFF");
        }

        void FindTarget()
        {
            if (_target != null) return;

            foreach (var psm in FindObjectsOfType<PlayerStateMachine>())
            {
                if (psm != null && psm.isLocalPlayer) { _target = psm.transform; return; }
            }
        }

        public bool IsOn { get { return _on; } }
    }
}
