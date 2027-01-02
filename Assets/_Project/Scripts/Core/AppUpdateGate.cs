// PATH: Assets/_Project/Scripts/Core/AppUpdateGate.cs
// بيحقق: «التحديث الداخلي» — البند اللي كان صفر ملف.
//
// من غير Play Core (مش في manifest ومش عايزين حزمة جديدة): بنقارن نسخة اللعبة برقم على ناكاما،
// ولو النسخة اللي على النت أحدث بنقوله يحدّث وبنفتح صفحة المتجر. الإجبار اختياري من نفس الرقم.
//
// نسخة ٢ بعد مراجعة ٢ يناير: الرابط من Application.identifier (كان معرّف غلط)،
// و«v1.2.3» بقت تتقري 1.2.3 بدل 0.0.0.
//
// اللي بيتحقق منه بالملف: المقارنة والفتح والسجل.
// اللي مش بيتحقق: مفيش رن ومفيش رقم على السيرفر لسه — لحد ما يتحط، البوابة بتقول UPDATE_SKIP ومش بتوقف اللعبة.
//
// سطور التحقق: UPDATE_READY · UPDATE_OK · UPDATE_NEEDED · UPDATE_SKIP · UPDATE_OPEN · UPDATE_FAIL

using System;
using System.Collections;
using Nakama;
using Awlamy.Net;
using UnityEngine;
using System.Linq;

namespace Awlamy.Core
{
    /// <summary>بوابة نسخة: بتقارن نسختنا برقم على السيرفر، وبتفتح المتجر لو فيه أحدث.</summary>
    public class AppUpdateGate : MonoBehaviour
    {
        const string Collection = "config";
        const string Key = "app_version";
        /// <summary>معرّف الحزمة من المشروع نفسه، مش مكتوب بالإيد.
        /// كان com.honda.awlamy والحقيقي com.awlamy.zone — زرار «حدّث» كان بيفتح صفحة مش موجودة.</summary>
        static string StoreUrl => "market://details?id=" + Application.identifier;

        public static bool UpdateRequired { get; private set; }
        public static string RemoteVersion { get; private set; }
        public static event Action<string, bool> Checked;   // (نسخة، إجباري)

        NakamaLobbyProvider _provider;

        public void Check(NakamaLobbyProvider provider)
        {
            _provider = provider;
            if (_provider == null || _provider.Client == null || _provider.Session == null)
            {
                Debug.Log("UPDATE_SKIP :: مفيش اتصال — النسخة المحلية " + Application.version);
                return;
            }
            StartCoroutine(CheckRoutine());
        }

        IEnumerator CheckRoutine()
        {
            var id = new StorageObjectId { Collection = Collection, Key = Key, UserId = null };
            var task = _provider.Client.ReadStorageObjectsAsync(_provider.Session, new[] { id });
            while (!task.IsCompleted) yield return null;

            if (task.IsFaulted)
            {
                Debug.Log("UPDATE_FAIL read :: " + task.Exception?.GetBaseException().Message);
                yield break;
            }

            var objs = task.Result?.Objects?.ToList();
            if (objs == null || objs.Count == 0)
            {
                Debug.Log("UPDATE_SKIP :: مفيش رقم نسخة على السيرفر — المحلي " + Application.version);
                yield break;
            }

            VersionInfo info = null;
            try { info = JsonUtility.FromJson<VersionInfo>(objs[0].Value); } catch { }
            if (info == null || string.IsNullOrEmpty(info.version))
            {
                Debug.Log("UPDATE_FAIL parse :: رد مش مقروء");
                yield break;
            }

            RemoteVersion = info.version;
            bool newer = Compare(info.version, Application.version) > 0;
            UpdateRequired = newer && info.force;

            Debug.Log($"UPDATE_READY local={Application.version} remote={info.version} newer={(newer ? 1 : 0)} force={(info.force ? 1 : 0)}");

            if (newer) Debug.Log($"UPDATE_NEEDED from={Application.version} to={info.version} force={(info.force ? 1 : 0)}");
            else Debug.Log("UPDATE_OK local=" + Application.version);

            Checked?.Invoke(info.version, UpdateRequired);
        }

        /// <summary>بيفتح صفحة التطبيق في المتجر.</summary>
        public static void OpenStore()
        {
            try
            {
                Application.OpenURL(StoreUrl);
                Debug.Log("UPDATE_OPEN id=" + Application.identifier);
            }
            catch (Exception e) { Debug.Log("UPDATE_FAIL open :: " + e.GetType().Name); }
        }

        /// <summary>مقارنة نسخ رقمية "1.2.3". بترجع 1 لو a أحدث، -1 لو أقدم، 0 لو نفسها.</summary>
        public static int Compare(string a, string b)
        {
            if (a == b) return 0;
            var pa = (a ?? "").Split('.');
            var pb = (b ?? "").Split('.');
            int n = Mathf.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int x = ParsePart(pa, i);
                int y = ParsePart(pb, i);
                if (x != y) return x > y ? 1 : -1;
            }
            return 0;
        }

        static int ParsePart(string[] parts, int i)
        {
            if (i >= parts.Length) return 0;
            int v;
            // أي لاحقة (-beta) بتتقص: 1.2.3-beta تتحسب 1.2.3
            // وبادئة v بتتشال: v1.2.3 كانت بتتحسب 0.0.0 فتسكّت بوابة التحديث.
            string s = parts[i].TrimStart('v', 'V');
            int dash = s.IndexOfAny(new[] { '-', '+', ' ' });
            if (dash >= 0) s = s.Substring(0, dash);
            return int.TryParse(s, out v) ? v : 0;
        }

        [Serializable]
        class VersionInfo
        {
            public string version;
            public bool force;
            public string notes;
        }
    }
}
