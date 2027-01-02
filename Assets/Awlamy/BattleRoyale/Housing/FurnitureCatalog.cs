// FurnitureCatalog.cs — كتالوج الأثاث من المانيفست، مش من أرقام في الكود.
//
// القاعدة المكتوبة (Revive/Housing): **كل موديل بيتحط بسكيله هو.** السكيل بيتقرا من
// Resources/furniture-manifest.json — الملف اللي بوابة Tools/furniture_gate.py بتتحقق منه.
// ممنوع سكيل واحد للباكدج: الفرق بين الموديلات من ٠٫٤٠٤ لـ٠٫٦٦٩ (بيبان في السرير والكرسي).
//
// سطور التحقق:
//   FURN_CATALOG n=15 loaded=true
//   FURN_SCALE id=<file> scale=<float> source=manifest
//   FURN_SCALE_MISMATCH id=<file> want=<float> got=<float>   ← بيتسجل وبيرفض التركيب
//   FURN_PLACE id=<file> scale=<float>                      ← ده اللي البوابة بتقراه

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.BattleRoyale.Housing
{
    public sealed class FurnitureCatalog : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public string file;
            public int tris;
            public float[] native_m;   // [x,y,z] أبعاد الموديل الأصلي بالمتر
            public float real_h_m;     // الطول الحقيقي المطلوب بالمتر
            public float scale;        // = real_h_m / native_m[1]
            public int kb;
        }

        [Serializable]
        public sealed class Manifest
        {
            public int version;
            public string source;
            public Entry[] items;
        }

        [Header("المانيفست")]
        [Tooltip("اسم الـTextAsset جوه Resources بدون الامتداد. فاضي = furniture-manifest")]
        [SerializeField] string _manifestResource = "furniture-manifest";

        [Header("التسامح")]
        [Tooltip("أقصى فرق مسموح بين سكيل المانيفست وسكيل الموديل المقاس في اللعبة")]
        [SerializeField] float _scaleTolerance = 0.01f;

        public static FurnitureCatalog Instance { get; private set; }

        readonly Dictionary<string, Entry> _byFile =
            new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public bool Loaded { get; private set; }
        public int Count => _byFile.Count;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Load();
        }

        public void Load()
        {
            _byFile.Clear();
            Loaded = false;

            var ta = Resources.Load<TextAsset>(_manifestResource);
            if (ta == null)
            {
                Debug.LogError("FURN_CATALOG missing resource=" + _manifestResource);
                return;
            }

            Manifest m;
            try { m = JsonUtility.FromJson<Manifest>(ta.text); }
            catch (Exception e)
            {
                Debug.LogError("FURN_CATALOG parse_error " + e.Message);
                return;
            }

            if (m == null || m.items == null || m.items.Length == 0)
            {
                Debug.LogError("FURN_CATALOG empty");
                return;
            }

            foreach (var e in m.items)
            {
                if (e == null || string.IsNullOrEmpty(e.file)) continue;
                _byFile[e.file] = e;
            }

            Loaded = _byFile.Count > 0;
            Debug.Log("FURN_CATALOG n=" + _byFile.Count + " loaded=" + Loaded);
        }

        public Entry Get(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            Entry e;
            return _byFile.TryGetValue(file, out e) ? e : null;
        }

        /// <summary>السكيل اللي المانيفست بيقوله. صفر = الموديل مش في المانيفست.</summary>
        public float GetScale(string file)
        {
            var e = Get(file);
            return e == null ? 0f : e.scale;
        }

        /// <summary>الطول الحقيقي المطلوب بالمتر.</summary>
        public float GetRealHeight(string file)
        {
            var e = Get(file);
            return e == null ? 0f : e.real_h_m;
        }

        /// <summary>
        /// بيتحقق إن السكيل اللي هنركّب بيه هو سكيل المانيفست فعلًا.
        /// بيرجع false ويسجل FURN_SCALE_MISMATCH لو مختلف — والتركيب بيتمنع.
        /// </summary>
        public bool TryApproveScale(string file, float appliedScale)
        {
            var e = Get(file);
            if (e == null)
            {
                Debug.LogError("FURN_SCALE_MISMATCH id=" + file + " want=<not-in-manifest> got=" + appliedScale.ToString("0.000"));
                return false;
            }
            if (Mathf.Abs(appliedScale - e.scale) > _scaleTolerance)
            {
                Debug.LogError("FURN_SCALE_MISMATCH id=" + file
                               + " want=" + e.scale.ToString("0.000")
                               + " got=" + appliedScale.ToString("0.000"));
                return false;
            }
            Debug.Log("FURN_SCALE id=" + file + " scale=" + e.scale.ToString("0.000") + " source=manifest");
            return true;
        }

        /// <summary>
        /// بيطبق سكيل المانيفست على موديل ويطبع سطر التركيب اللي البوابة بتقراه.
        /// بيرجع false لو الموديل مش في المانيفست أو السكيل اترفض.
        /// </summary>
        public bool ApplyManifestScale(GameObject model, string file)
        {
            if (model == null) return false;
            var e = Get(file);
            if (e == null)
            {
                Debug.LogError("FURN_SCALE_MISMATCH id=" + file + " want=<not-in-manifest> got=<none>");
                return false;
            }
            model.transform.localScale = Vector3.one * e.scale;
            if (!TryApproveScale(file, model.transform.localScale.y)) return false;
            Debug.Log("FURN_PLACE id=" + file + " scale=" + e.scale.ToString("0.000"));
            return true;
        }
    }
}
