// PATH: Assets/_Project/Scripts/Core/AnalyticsService.cs
// بيحقق: «التحليلات» — الحزمة كانت موجودة (com.unity.services.analytics 6.3.0) وصفر كود بينادي عليها.
//
// نفس نمط AdsController: التعريف AWLAMI_ANALYTICS هو اللي بيفعّل الاستدعاء الحقيقي.
// لو مش مفعّل، الكود بيترجم عادي ويسجل ANALYTICS_SKIP — مفيش أي اعتماد على الحزمة وقت الترجمة.
//
// اللي بيتبعت — أربعة أحداث بس، وكلهم مجهولين:
//   session_start  { build }
//   match_started  { mode }
//   match_ended    { kills, deaths, seconds, placement, won }
//   screen         { name }
// مفيش اسم لاعب، مفيش بريد، مفيش معرّف حساب، مفيش موقع.
//
// والسياسة بتقول نفس الكلام — الاتنين بيتسلّموا مع بعض، وممنوع يتناقضوا.
//
// سطور التحقق: ANALYTICS_READY · ANALYTICS_SKIP · ANALYTICS_EVENT · ANALYTICS_OFF · ANALYTICS_FAIL

using System;
using System.IO;
using UnityEngine;

#if AWLAMI_ANALYTICS
using Unity.Services.Analytics;
using Unity.Services.Core;
#endif

namespace Awlamy.Core
{
    /// <summary>أحداث لعب مجهولة. بتتقفل من الإعدادات، واللعبة بتكمل عادي.</summary>
    public static class AnalyticsService
    {
        const string FileName = "analytics-enabled.json";

        static bool _loaded;
        static bool _enabled = true;   // مبدئيًا شغال — والسياسة بتقولها صريح
        static bool _ready;

#if AWLAMI_ANALYTICS
        static bool Init()
        {
            if (_ready) return true;
            try
            {
                UnityServices.InitializeAsync();
                AnalyticsService.Instance.StartDataCollection();
                _ready = true;
                Debug.Log("ANALYTICS_READY sdk=6.3.0");
                return true;
            }
            catch (Exception e) { Debug.Log("ANALYTICS_FAIL init :: " + e.GetType().Name + " " + e.Message); return false; }
        }
#endif

        static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                string path = Path.Combine(Application.persistentDataPath, FileName);
                if (!File.Exists(path)) return;
                var rec = JsonUtility.FromJson<Flag>(File.ReadAllText(path));
                if (rec != null) _enabled = rec.enabled;
            }
            catch (Exception e) { Debug.Log("ANALYTICS_FAIL load :: " + e.GetType().Name); }
        }

        public static bool Enabled
        {
            get { Load(); return _enabled; }
        }

        /// <summary>من الإعدادات. القرار بيتحفظ وبيتطبق من الحدث اللي بعده.</summary>
        public static void SetEnabled(bool on)
        {
            Load();
            _enabled = on;
            try
            {
                var rec = new Flag { enabled = on, at = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") };
                File.WriteAllText(Path.Combine(Application.persistentDataPath, FileName), JsonUtility.ToJson(rec));
            }
            catch (Exception e) { Debug.Log("ANALYTICS_FAIL save :: " + e.GetType().Name); }

            Debug.Log(on ? "ANALYTICS_READY enabled=1" : "ANALYTICS_OFF");
        }

        // ── الأحداث ─────────────────────────────────────────────────
        public static void SessionStart()
        {
            Send("session_start", e => e["build"] = Application.version);
        }

        public static void MatchStarted(string mode)
        {
            Send("match_started", e => e["mode"] = mode ?? "solo");
        }

        public static void MatchEnded(int kills, int deaths, float seconds, int placement, bool won)
        {
            Send("match_ended", e =>
            {
                e["kills"] = kills;
                e["deaths"] = deaths;
                e["seconds"] = (long)Mathf.Max(0f, seconds);
                e["placement"] = placement;
                e["won"] = won;
            });
        }

        public static void Screen(string name)
        {
            Send("screen", e => e["name"] = name ?? "unknown");
        }

        static void Send(string name, Action<EventBuilder> fill)
        {
            Load();
            if (!_enabled) { Debug.Log("ANALYTICS_OFF event=" + name); return; }

#if AWLAMI_ANALYTICS
            if (!Init()) return;
            try
            {
                var b = new EventBuilder(name);
                fill?.Invoke(b);
                AnalyticsService.Instance.RecordEvent(b);
                Debug.Log("ANALYTICS_EVENT name=" + name);
            }
            catch (Exception e) { Debug.Log("ANALYTICS_FAIL send " + name + " :: " + e.GetType().Name); }
#else
            Debug.Log("ANALYTICS_SKIP name=" + name + " :: التعريف AWLAMI_ANALYTICS مش مفعّل");
#endif
        }

        /// <summary>مغلّف بسيط عشان الكود يفضل مقروء من غير ما نمسك أنواع الحزمة في كل مكان.</summary>
        public class EventBuilder
        {
            readonly string _name;
            public EventBuilder(string name) { _name = name; }
            public string Name { get { return _name; } }

            readonly System.Collections.Generic.Dictionary<string, object> _values
                = new System.Collections.Generic.Dictionary<string, object>();

            public object this[string key]
            {
                set { _values[key] = value; }
            }

            public System.Collections.Generic.Dictionary<string, object> Values { get { return _values; } }
        }

        [Serializable] class Flag { public bool enabled; public string at; }
    }
}
