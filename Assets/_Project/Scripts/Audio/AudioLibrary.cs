// PATH: Assets/_Project/Scripts/Audio/AudioLibrary.cs
// ربط الأصول الصوتية الحقيقية (٤١٥ ملف في الشجرة) بالكود.
// القاعدة: المكتبة بتدور على المقطع بالاسم في Resources/Audio/<مجلد>/<اسم>،
// ولو ملقتهوش بتقول SFX_MISS وترجع null — واللي بينادي بيقرر (بديل أو سكوت).
// مفيش تحميل في Update: كل مقطع بيتحمل مرة وبيتكاش.
using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.Audio
{
    public static class AudioLibrary
    {
        static readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        static readonly HashSet<string> _missing = new HashSet<string>();

        /// <summary>تحميل مقطع من Resources/Audio. بيرجع null ويسجل SFX_MISS لو مش موجود.</summary>
        public static AudioClip Get(string name, string folder = "")
        {
            if (string.IsNullOrEmpty(name)) return null;
            var key = string.IsNullOrEmpty(folder) ? name : folder + "/" + name;
            if (_cache.TryGetValue(key, out var hit)) return hit;
            var clip = Resources.Load<AudioClip>("Audio/" + key);
            if (clip == null)
            {
                if (_missing.Add(key)) Debug.Log("SFX_MISS key=" + key);
                return null;
            }
            _cache[key] = clip;
            Debug.Log("SFX_LOAD key=" + key + " len=" + clip.length.ToString("F2") + "s");
            return clip;
        }

        /// <summary>أول مقطع موجود من قايمة أسماء — عشان الأصوات المتعددة لنفس الحدث.</summary>
        public static AudioClip First(string folder, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                var c = Get(names[i], folder);
                if (c != null) return c;
            }
            return null;
        }

        public static void ClearCache() { _cache.Clear(); _missing.Clear(); }
    }
}
