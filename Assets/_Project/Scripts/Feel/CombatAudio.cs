// CombatAudio.cs — أصوات القتال مولّدة بالكود (مفيش أصول صوت مطلوبة).
// إطلاق · رصاصة بتعدي جنب الودن (whizz) · خطوة.
// سطور التحقق: COMBATAUDIO_READY · COMBATAUDIO tag=…

using UnityEngine;

namespace Awlamy.Feel
{
    public sealed class CombatAudio : MonoBehaviour
    {
        public static CombatAudio Instance { get; private set; }

        AudioSource _src;
        AudioClip _shot, _whizz, _step;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("CombatAudio");
            Instance = go.AddComponent<CombatAudio>();
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false;
            _src.spatialBlend = 0f;
            _shot = Build("shot", 0.16f, 44100, (t, i) =>
            {
                float env = Mathf.Exp(-t * 28f);
                float noise = Mathf.PerlinNoise(i * 0.05f, 0f) * 2f - 1f;
                return noise * env * 0.9f + Mathf.Sin(2f * Mathf.PI * 90f * t) * env * 0.4f;
            });
            _whizz = Build("whizz", 0.22f, 44100, (t, i) =>
            {
                float f = Mathf.Lerp(2600f, 700f, t / 0.22f);
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.22f));
                return Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.35f;
            });
            _step = Build("step", 0.09f, 22050, (t, i) =>
            {
                float env = Mathf.Exp(-t * 40f);
                return (Mathf.PerlinNoise(i * 0.2f, 1f) * 2f - 1f) * env * 0.5f;
            });
            Debug.Log("COMBATAUDIO_READY shot=" + (_shot != null) + " whizz=" + (_whizz != null) + " step=" + (_step != null));
        }

        static AudioClip Build(string name, float seconds, int rate, System.Func<float, int, float> f)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * rate));
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)rate, i), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        AudioClip _shotReal;
        bool _shotLooked;

        /// <summary>المقطع الحقيقي لو موجود في Resources/Audio/Weapons، وإلا المولّد.</summary>
        AudioClip ShotClip()
        {
            if (!_shotLooked)
            {
                _shotLooked = true;
                _shotReal = Awlamy.Audio.AudioLibrary.First("Weapons", "shot_rifle_01", "shot_rifle_02", "shot_pistol_01");
            }
            return _shotReal != null ? _shotReal : _shot;
        }

        public void Shot() { var c = ShotClip(); if (_src && c) { _src.PlayOneShot(c, 0.7f); Log(_shotReal != null ? "shot_real" : "shot"); } }
        public void Whizz() { if (_src && _whizz) { _src.PlayOneShot(_whizz, 0.5f); Log("whizz"); } }
        public void Step() { if (_src && _step) { _src.PlayOneShot(_step, 0.35f); } }

        void Log(string tag) => Debug.Log("COMBATAUDIO tag=" + tag);
    }
}
