// AudioRouter.cs — بيوجّه كل AudioSource في المشهد لمجموعة SFX في الـAudioMixer الرسمي.
// الـmixer بيتعمل وقت البناء في Resources/AwlamyMixer.mixer.
// سطور التحقق: AUDIO_ROUTE_READY · AUDIO_ROUTE n=… · AUDIO_ROUTE_SKIP

using UnityEngine;
using UnityEngine.Audio;

namespace Awlamy.Feel
{
    public sealed class AudioRouter : MonoBehaviour
    {
        public static AudioRouter Instance { get; private set; }

        AudioMixerGroup _sfx;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("AudioRouter");
            Instance = go.AddComponent<AudioRouter>();
            DontDestroyOnLoad(go);
        }

        void Start()
        {
            var mixer = Resources.Load<AudioMixer>("AwlamyMixer");
            if (mixer == null) { Debug.Log("AUDIO_ROUTE_SKIP mixer_missing"); return; }

            var groups = mixer.FindMatchingGroups("SFX");
            _sfx = groups != null && groups.Length > 0 ? groups[0] : null;
            if (_sfx == null) { Debug.Log("AUDIO_ROUTE_SKIP sfx_group_missing"); return; }

            int n = 0;
            foreach (var src in FindObjectsOfType<AudioSource>(true))
            {
                if (src == null || src.outputAudioMixerGroup != null) continue;
                src.outputAudioMixerGroup = _sfx;
                n++;
            }
            Debug.Log("AUDIO_ROUTE_READY groups=" + mixer.FindMatchingGroups("").Length + " routed=" + n);
        }
    }
}
