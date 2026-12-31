// VolcanoZone.cs — منطقة الخطر الحية. مش ديكور: بتأذي، وبتكبر، وبتغيّر الخريطة.
// الأرقام بتتقرا من VolcanoGenerator على نفس الكائن عشان الحرارة تبدأ من حرف الفوهة الفعلي.
using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.World
{
    public class VolcanoZone : MonoBehaviour
    {
        [Header("الحرارة")]
        [Tooltip("نصف قطر الضرر حول الفوهة — يبدأ من حرف الفوهة")]
        public float heatRadius = 125f;
        public float heatDps = 5f;
        [Tooltip("كل قد إيه نطبّق جرعة الضرر")]
        public float tickSeconds = 1f;

        [Header("تمدّد اللافا")]
        public bool spreadOverTime = true;
        [Tooltip("الزيادة في نصف القطر كل ثانية")]
        public float spreadPerSecond = 0.35f;
        public float maxHeatRadius = 260f;

        [Header("المؤثرات")]
        public ParticleSystem smoke;
        public ParticleSystem ash;
        public Light craterLight;

        public float CurrentRadius => _radius;
        public int EntitiesInZone { get; private set; }
        public float Elapsed { get; private set; }

        private float _radius;
        private float _tick;
        private readonly Collider[] _hits = new Collider[64];

        private void Start()
        {
            var gen = GetComponent<VolcanoGenerator>();
            if (gen != null) _radius = gen.craterRadius;
            if (craterLight != null) craterLight.range = _radius;
            Debug.Log($"GATE_VOLCANO init r={_radius} dps={heatDps} spread={spreadPerSecond}");
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Elapsed += dt;

            if (spreadOverTime && _radius < maxHeatRadius)
                _radius = Mathf.Min(maxHeatRadius, _radius + spreadPerSecond * dt);

            _tick += dt;
            if (_tick < tickSeconds) return;
            _tick = 0f;
            ApplyHeat();
        }

        private void ApplyHeat()
        {
            Vector3 c = transform.position;
            int n = Physics.OverlapSphereNonAlloc(
                new Vector3(c.x, c.y + 1f, c.z), _radius, _hits, ~0, QueryTriggerInteraction.Ignore);

            int damaged = 0;
            for (int i = 0; i < n; i++)
            {
                var col = _hits[i];
                if (col == null) continue;

                var psm = col.GetComponentInParent<PlayerStateMachine>();
                if (psm != null) { psm.TakeDamage(Mathf.RoundToInt(heatDps), "LAVA"); damaged++; continue; }

                var bot = col.GetComponentInParent<BotStateMachine>();
                if (bot != null) { bot.TakeDamage(Mathf.RoundToInt(heatDps)); damaged++; }
            }

            EntitiesInZone = damaged;
            // سطر واحد كل ٥ ثواني — عشان اللوج ما يتغرقش ويبقى مقروء
            if (Mathf.FloorToInt(Elapsed) % 5 == 0)
                Debug.Log($"GATE_VOLCANO tick r={_radius:F1} in_zone={damaged} t={Elapsed:F0}");
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0f, 0.35f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
