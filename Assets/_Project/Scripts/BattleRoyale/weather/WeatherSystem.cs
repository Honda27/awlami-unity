// WeatherSystem.cs — ٤ حالات طقس + دورة وقت (شروق ← ظهر ← غروب ← ليل) داخل الماتش.
// ملف جديد. مابيلمسش أي ملف مشvoجود وبيشتغل بالرندر الافتراضي (URP).
//
// الحالات: Clear · Dust · Rain · Storm
// كل حالة بتقعد _stateSeconds، والانتقال بينهم بـ_lerpSeconds.
// نفس البذرة (seed) بتدي نفس الطقس — عشان كل اللاعبين يشوفوا نفس الحاجة.
//
// بيمسك: شمس (Directional Light) · ضباب (RenderSettings.fog) · إضاءة محيطة ·
//        بارتيكل مطر اختياري · عاصفة = ضباب أتقل + رياح أعلى.
//
// سطور التحقق: WEATHER_READY · WEATHER_STATE · WEATHER_APPLY

using UnityEngine;

namespace Awlamy.BattleRoyale.Weather
{
    public sealed class WeatherSystem : MonoBehaviour
    {
        public enum Kind { Clear = 0, Dust = 1, Rain = 2, Storm = 3 }

        [Header("الإيقاع")]
        [SerializeField] float _stateSeconds = 180f;
        [SerializeField] float _lerpSeconds = 20f;

        [Header("الشمس والوقت")]
        [Tooltip("الدورة الكاملة لليوم بالثواني — 0 = مقفول")]
        [SerializeField] float _dayLengthSeconds = 0f;
        [SerializeField] Light _sun;
        [SerializeField] float _sunStartAngle = 35f;

        [Header("الضباب")]
        [SerializeField] float _fogClear = 0.004f;
        [SerializeField] float _fogDust = 0.018f;
        [SerializeField] float _fogRain = 0.012f;
        [SerializeField] float _fogStorm = 0.028f;
        [SerializeField] Color _fogClearColor = new Color(0.62f, 0.72f, 0.82f);
        [SerializeField] Color _fogDustColor = new Color(0.72f, 0.62f, 0.44f);
        [SerializeField] Color _fogRainColor = new Color(0.52f, 0.57f, 0.62f);
        [SerializeField] Color _fogStormColor = new Color(0.34f, 0.37f, 0.42f);

        [Header("الضوء")]
        [SerializeField] float _sunClear = 1.15f;
        [SerializeField] float _sunDust = 0.95f;
        [SerializeField] float _sunRain = 0.65f;
        [SerializeField] float _sunStorm = 0.40f;

        [Header("بارتيكل المطر")]
        [SerializeField] ParticleSystem _rain;
        [SerializeField] ParticleSystem _dust;

        [Header("الصوت")]
        [Tooltip("مجموعة أصوات الطقس. لو فاضية بتتحمّل من Resources/WeatherAudio")]
        [SerializeField] WeatherAudioSet _audioSet;

        AudioSource _ambience;
        AudioSource _thunder;
        float _thunderTimer;

        public Kind Current { get; private set; } = Kind.Clear;
        public float TimeOfDay { get; private set; }   // 0..1

        float _stateTimer;
        float _blend = 1f;
        Kind _from = Kind.Clear;
        int _seed;

        void Awake()
        {
            if (_sun == null)
            {
                foreach (var l in FindObjectsOfType<Light>())
                    if (l.type == LightType.Directional) { _sun = l; break; }
            }
            if (_audioSet == null) _audioSet = Resources.Load<WeatherAudioSet>("WeatherAudio");
            EnsureAudio();
            Debug.Log($"WEATHER_READY sun={(_sun != null)} rain={(_rain != null)} dust={(_dust != null)} audio={(_audioSet != null)}");
        }

        /// <summary>تتنادى أول الماتش بنفس البذرة عند كل اللاعبين.</summary>
        public void Begin(int seed)
        {
            _seed = seed;
            var rng = new System.Random(seed);
            Current = (Kind)rng.Next(0, 4);
            _from = Current;
            _stateTimer = 0f;
            _blend = 1f;
            Apply(Current, 1f);
            Debug.Log($"WEATHER_STATE state={Current.ToString().ToLowerInvariant()} seed={seed} next_in={_stateSeconds}");
        }

        void Update()
        {
            // دورة الوقت
            if (_dayLengthSeconds > 0f && _sun != null)
            {
                TimeOfDay = Mathf.Repeat(TimeOfDay + Time.deltaTime / _dayLengthSeconds, 1f);
                var e = _sun.transform.eulerAngles;
                e.x = Mathf.Lerp(-20f, 200f, TimeOfDay);
                _sun.transform.eulerAngles = e;
            }

            // تبديل الحالة
            _stateTimer += Time.deltaTime;
            if (_stateTimer >= _stateSeconds + _lerpSeconds)
            {
                _stateTimer = 0f;
                _from = Current;
                Current = NextKind(_from);
                _blend = 0f;
                Debug.Log($"WEATHER_STATE state={Current.ToString().ToLowerInvariant()} from={_from.ToString().ToLowerInvariant()} next_in={_stateSeconds}");
            }

            if (_blend < 1f)
            {
                _blend = Mathf.Clamp01(_blend + Time.deltaTime / Mathf.Max(0.1f, _lerpSeconds));
                Apply(Current, _blend);
            }

            TickThunder(Time.deltaTime);
        }

        Kind NextKind(Kind k)
        {
            var rng = new System.Random(_seed + Mathf.RoundToInt(_stateTimer) + (int)k);
            int next;
            do { next = rng.Next(0, 4); } while (next == (int)k);
            return (Kind)next;
        }

        void Apply(Kind kind, float blend)
        {
            float fog = FogFor(kind);
            Color fogColor = ColorFor(kind);
            float sun = SunFor(kind);

            if (blend < 1f)
            {
                fog = Mathf.Lerp(FogFor(_from), fog, blend);
                fogColor = Color.Lerp(ColorFor(_from), fogColor, blend);
                sun = Mathf.Lerp(SunFor(_from), sun, blend);
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = fog;
            RenderSettings.fogColor = fogColor;

            if (_sun != null) _sun.intensity = sun;

            if (_rain != null)
            {
                bool on = kind == Kind.Rain || kind == Kind.Storm;
                if (on && !_rain.isPlaying) _rain.Play();
                if (!on && _rain.isPlaying) _rain.Stop();
                var main = _rain.main;
                main.startSpeed = kind == Kind.Storm ? 26f : 16f;
            }

            if (_dust != null)
            {
                bool on = kind == Kind.Dust || kind == Kind.Storm;
                if (on && !_dust.isPlaying) _dust.Play();
                if (!on && _dust.isPlaying) _dust.Stop();
            }

            ApplyAudio(kind);
        }

        // ---------- الصوت ----------

        void EnsureAudio()
        {
            if (_ambience == null)
            {
                var go = new GameObject("WeatherAmbience");
                go.transform.SetParent(transform, false);
                _ambience = go.AddComponent<AudioSource>();
                _ambience.playOnAwake = false;
                _ambience.loop = true;
                _ambience.spatialBlend = 0f;      // 2D — الجو مش نقطة في المكان
                _ambience.volume = _audioSet != null ? _audioSet.ambienceVolume : 0.55f;
            }
            if (_thunder == null)
            {
                var go = new GameObject("WeatherThunder");
                go.transform.SetParent(transform, false);
                _thunder = go.AddComponent<AudioSource>();
                _thunder.playOnAwake = false;
                _thunder.loop = false;
                _thunder.spatialBlend = 0f;
                _thunder.volume = _audioSet != null ? _audioSet.thunderVolume : 0.75f;
            }
        }

        AudioClip ClipFor(Kind k)
        {
            if (_audioSet == null) return null;
            switch (k)
            {
                case Kind.Rain:  return _audioSet.rainLight != null ? _audioSet.rainLight : _audioSet.rainHeavy;
                case Kind.Storm: return _audioSet.rainHeavy != null ? _audioSet.rainHeavy : _audioSet.rainLight;
                case Kind.Dust:  return _audioSet.wind != null ? _audioSet.wind : _audioSet.windWhoosh;
                default:         return null;   // صافي = سكوت
            }
        }

        void ApplyAudio(Kind kind)
        {
            if (_audioSet == null || _ambience == null) return;
            var clip = ClipFor(kind);
            if (clip == null)
            {
                if (_ambience.isPlaying) _ambience.Stop();
                return;
            }
            if (_ambience.clip != clip)
            {
                _ambience.clip = clip;
                _ambience.loop = true;
                _ambience.Play();
                Debug.Log($"WEATHER_AUDIO state={kind.ToString().ToLowerInvariant()} clip={clip.name}");
            }
            else if (!_ambience.isPlaying) _ambience.Play();
            _ambience.volume = _audioSet.ambienceVolume;
        }

        void TickThunder(float dt)
        {
            if (_audioSet == null || _thunder == null) return;
            if (Current != Kind.Storm) { _thunderTimer = 0f; return; }
            _thunderTimer -= dt;
            if (_thunderTimer > 0f) return;
            var clip = _audioSet.thunder02Storm != null ? _audioSet.thunder02Storm : _audioSet.thunder01;
            if (clip != null)
            {
                _thunder.PlayOneShot(clip, _audioSet.thunderVolume);
                Debug.Log($"WEATHER_AUDIO thunder={clip.name}");
            }
            _thunderTimer = UnityEngine.Random.Range(14f, 26f);
        }

        float FogFor(Kind k)
        {
            switch (k)
            {
                case Kind.Dust: return _fogDust;
                case Kind.Rain: return _fogRain;
                case Kind.Storm: return _fogStorm;
                default: return _fogClear;
            }
        }

        Color ColorFor(Kind k)
        {
            switch (k)
            {
                case Kind.Dust: return _fogDustColor;
                case Kind.Rain: return _fogRainColor;
                case Kind.Storm: return _fogStormColor;
                default: return _fogClearColor;
            }
        }

        float SunFor(Kind k)
        {
            switch (k)
            {
                case Kind.Dust: return _sunDust;
                case Kind.Rain: return _sunRain;
                case Kind.Storm: return _sunStorm;
                default: return _sunClear;
            }
        }

        public string Summary()
        {
            var s = $"state={Current.ToString().ToLowerInvariant()} fog={RenderSettings.fogDensity:F3} sun={(_sun != null ? _sun.intensity : -1f):F2} tod={TimeOfDay:F2}";
            Debug.Log($"WEATHER_APPLY {s}");
            return s;
        }
    }
}
