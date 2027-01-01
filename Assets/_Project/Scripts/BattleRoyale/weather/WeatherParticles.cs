// WeatherParticles.cs — مطر وغبار مبنيين من الكود. مفيش أصول ولا رسّام.
// ملف جديد. مابيلمسش أي ملف موجود.
//
// بيبني بارتيكل سيستمين وقت التشغيل:
//   Rain: شرايط طويلة بتنزل، بتتحرك مع الكاميرا (فمفيش «حدود مطر»)
//   Dust: حبيبات صغيرة بطيئة، بتحوم حوالين اللاعب
//
// وبيقرأ حالة WeatherSystem كل فريم ويشغّل/يقفل على أساسها.
//
// سطور التحقق: WXFX_READY · WXFX_STATE rain=… dust=…

using UnityEngine;

namespace Awlamy.BattleRoyale.Weather
{
    public sealed class WeatherParticles : MonoBehaviour
    {
        [Header("التبعية")]
        [SerializeField] WeatherSystem _weather;
        [SerializeField] Transform _follow;

        [Header("المطر")]
        [SerializeField] float _rainArea = 26f;
        [SerializeField] float _rainHeight = 14f;
        [SerializeField] float _rainRate = 900f;
        [SerializeField] float _rainSpeed = 18f;

        [Header("الغبار")]
        [SerializeField] float _dustArea = 22f;
        [SerializeField] float _dustRate = 60f;

        [Header("تكستشرات وماتيريال")]
        [Tooltip("تكستشرات المطر — أول واحدة بتستخدم، والباقي بدائل")]
        [SerializeField] Texture2D[] _rainTextures;
        [Tooltip("تكستشرات الغبار — أول واحدة بتستخدم، والباقي بدائل")]
        [SerializeField] Texture2D[] _dustTextures;
        [SerializeField] Material _rainMaterial;
        [SerializeField] Material _dustMaterial;

        ParticleSystem _rain;
        ParticleSystem _dust;
        Texture2D _streak;
        Texture2D _dot;

        void Awake()
        {
            _streak = Pick(_rainTextures);
            if (_streak == null) { _streak = MakeStreakTexture(); Debug.Log("WXFX_TEX rain=procedural"); }
            else Debug.Log("WXFX_TEX rain=" + _streak.name);
            _dot = Pick(_dustTextures);
            if (_dot == null) { _dot = MakeDotTexture(); Debug.Log("WXFX_TEX dust=procedural"); }
            else Debug.Log("WXFX_TEX dust=" + _dot.name);
            _rain = BuildRain();
            _dust = BuildDust();
            if (_weather == null) _weather = FindObjectOfType<WeatherSystem>();
            if (_follow == null && Camera.main != null) _follow = Camera.main.transform;
            Debug.Log($"WXFX_READY rain={(_rain != null)} dust={(_dust != null)} weather={(_weather != null)}");
        }

        void Update()
        {
            if (_follow != null)
            {
                transform.position = _follow.position;
            }
            if (_weather == null) return;

            var k = _weather.Current;
            bool rainOn = k == WeatherSystem.Kind.Rain || k == WeatherSystem.Kind.Storm;
            bool dustOn = k == WeatherSystem.Kind.Dust || k == WeatherSystem.Kind.Storm;

            SetOn(_rain, rainOn);
            SetOn(_dust, dustOn);

            if (rainOn)
            {
                var main = _rain.main;
                main.startSpeed = k == WeatherSystem.Kind.Storm ? _rainSpeed * 1.5f : _rainSpeed;
            }
        }

        static void SetOn(ParticleSystem ps, bool on)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.enabled = on;
            if (on && !ps.isPlaying) ps.Play();
            if (!on && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        ParticleSystem BuildRain()
        {
            var go = new GameObject("RainFX");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = 1.1f;
            main.startSpeed = _rainSpeed;
            main.startSize = 0.06f;
            main.maxParticles = 4000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.2f;
            main.startColor = new Color(0.75f, 0.82f, 0.92f, 0.55f);

            var emission = ps.emission;
            emission.rateOverTime = _rainRate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(_rainArea, 0.1f, _rainArea);
            shape.position = new Vector3(0f, _rainHeight, 0f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = false;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 6f;
            renderer.material = _rainMaterial != null ? _rainMaterial : MakeMaterial(_streak, "RainMat");
            if (_rainMaterial != null && _streak != null) _rainMaterial.mainTexture = _streak;

            var col = ps.collision;
            col.enabled = false;

            ps.Play();
            return ps;
        }

        ParticleSystem BuildDust()
        {
            var go = new GameObject("DustFX");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = 0.6f;
            main.startSize = 0.35f;
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.02f;
            main.startColor = new Color(0.82f, 0.72f, 0.52f, 0.22f);

            var emission = ps.emission;
            emission.rateOverTime = _dustRate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(_dustArea, 4f, _dustArea);
            shape.position = new Vector3(0f, 1.5f, 0f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.4f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = _dustMaterial != null ? _dustMaterial : MakeMaterial(_dot, "DustMat");
            if (_dustMaterial != null && _dot != null) _dustMaterial.mainTexture = _dot;

            ps.Play();
            return ps;
        }

        static Texture2D Pick(Texture2D[] arr)
        {
            if (arr == null) return null;
            foreach (var t in arr) if (t != null) return t;
            return null;
        }

        static Material MakeMaterial(Texture2D tex, string name)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            var mat = new Material(shader) { name = name };
            mat.mainTexture = tex;
            return mat;
        }

        static Texture2D MakeStreakTexture()
        {
            var t = new Texture2D(4, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                float a = 1f - Mathf.Abs(y - 16f) / 16f;
                a = Mathf.Clamp01(a * 1.6f);
                for (int x = 0; x < 4; x++)
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            return t;
        }

        static Texture2D MakeDotTexture()
        {
            int s = 32;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var c = new Vector2(s * 0.5f, s * 0.5f);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c) / (s * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            t.Apply();
            return t;
        }

        public string Summary()
        {
            var s = $"rain={(_rain != null && _rain.emission.enabled)} dust={(_dust != null && _dust.emission.enabled)}";
            Debug.Log($"WXFX_STATE {s}");
            return s;
        }
    }
}
