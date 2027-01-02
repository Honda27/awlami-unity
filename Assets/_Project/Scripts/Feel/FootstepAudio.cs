// PATH: Assets/_Project/Scripts/Feel/FootstepAudio.cs
//
// 2027-01-02 — صوت خطوات. `BotAnimationEvents.cs:5` كانت `private void OnFootstep(AnimationEvent) { }`
// — دالة فاضية تمامًا. والمشروع فيه **١١ ملف خطوة** جاهزين في
// `Assets/StarterAssets/ThirdPersonController/Character/Sfx/Player_Footstep_01..11.wav`
// ومش مربوطين بأي حاجة.
//
// التصميم: المسافة مش الوقت. الخطوة بتتطلق كل `_stride` متر مش كل X ثانية —
// عشان الجري يبقى أسرع في الخطوات والقرفصاء أبطأ، من غير أي ربط بالأنيميشن.
//
// الصوت بيتحمّل من Resources/Audio/Footsteps — النسخ بيحصل أوتوماتيك في التركيب.
//
// سطور التحقق: FOOTSTEP_READY · FOOTSTEP_MISS

using UnityEngine;

namespace Awlamy.Feel
{
    public class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private float _stride = 1.9f;        // متر بين كل خطوتين
        [SerializeField] private float _minSpeed = 0.6f;      // أبطأ من كده = واقف
        [SerializeField] private float _volume = 0.45f;
        [SerializeField] private AudioClip[] _clips;

        private CharacterController _cc;
        private AudioSource _src;
        private Vector3 _lastPos;
        private float _accum;
        private int _next;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();   // اختياري — مش موجود على Player.prefab
            _src = GetComponent<AudioSource>();
            if (_src == null)
            {
                _src = gameObject.AddComponent<AudioSource>();
                _src.playOnAwake = false;
                _src.spatialBlend = 0.85f;        // ثلاثي الأبعاد — بتسمع مين جاي منين
                _src.rolloffMode = AudioRolloffMode.Linear;
                _src.minDistance = 2f;
                _src.maxDistance = 28f;
            }

            if (_clips == null || _clips.Length == 0) _clips = LoadClips();

            _lastPos = transform.position;

            Awlamy.Core.Mark.Line($"FOOTSTEP_READY clips={(_clips != null ? _clips.Length : 0)} stride={_stride}m");
            if (_clips == null || _clips.Length == 0)
                Awlamy.Core.Mark.Line("FOOTSTEP_MISS why=no_clips path=Resources/Audio/Footsteps");
        }

        private static AudioClip[] LoadClips()
        {
            var found = Resources.LoadAll<AudioClip>("Audio/Footsteps");
            return found != null && found.Length > 0 ? found : null;
        }

        private void Update()
        {
            if (_clips == null || _clips.Length == 0) return;

            Vector3 p = transform.position;
            Vector3 d = p - _lastPos;
            d.y = 0f;
            _lastPos = p;

            // اللاعب في المشروع ده مش على CharacterController — لو مفيش، بنمشي على السرعة بس
            if (_cc != null && !_cc.isGrounded) { _accum = 0f; return; }

            float speed = d.magnitude / Mathf.Max(0.0001f, Time.deltaTime);
            if (speed < _minSpeed) { _accum = 0f; return; }

            _accum += d.magnitude;
            if (_accum < _stride) return;

            _accum = 0f;
            _src.pitch = Random.Range(0.92f, 1.08f);
            _src.PlayOneShot(_clips[_next % _clips.Length], _volume);
            _next++;
        }

        /// <summary>للروبوتات — بتتنادى من حدث الأنيميشن من غير مكوّن على كل واحد.</summary>
        public static void PlayAt(Transform t, float volume = 0.35f)
        {
            if (t == null) return;
            var clips = Resources.LoadAll<AudioClip>("Audio/Footsteps");
            if (clips == null || clips.Length == 0) return;

            AudioSource.PlayClipAtPoint(clips[Random.Range(0, clips.Length)], t.position, volume);
        }
    }
}
