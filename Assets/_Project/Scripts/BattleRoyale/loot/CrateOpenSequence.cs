// CrateOpenSequence.cs — تسلسل فتح الصندوق في ٤ ثواني بكاميرا ثابتة.
// ملف جديد، بيتحط على بريفاب الصندوق نفسه. مفيش نسخة موازية ومفيش حذف.
//
// المراحل (٤ ثواني):
//   ١) 0.0–1.0  تخطيط سلكي: نسخة سلكية من جسم الصندوق بتظهر فوقه
//   ٢) 1.0–2.0  التجميع: الأجزاء بتيجي من برّه لمكانها
//   ٣) 2.0–3.0  قفل الجسم: القشرة بتقفل والسلكي بيختفي
//   ٤) 3.0–4.0  السلاح في الإيد: البريفاب بيتنقل لإيد اللاعب
//
// الكاميرا: المكوّن مابيلمسهاش. بيسجّل مكانها أول ما يبدأ، ولو اتحركت أكتر من 1 سم بيطبع
// camera_moved=1 في اللوج — يعني التسلسل ما اتحفظش.
//
// كل مرحلة بتطبع سطر CRATE_OPEN — ده الدليل على الجهاز.

using System.Collections;
using UnityEngine;

namespace Awlamy.BattleRoyale.Loot
{
    public sealed class CrateOpenSequence : MonoBehaviour
    {
        [Header("التوقيت")]
        [SerializeField] float _duration = 4f;

        [Header("الأجزاء")]
        [Tooltip("الأجزاء اللي بتتجمع في المرحلة ٢. فاضية = كل الأبناء.")]
        [SerializeField] Transform[] _parts;
        [Tooltip("القشرة اللي بتقفل في المرحلة ٣. فاضية = الجسم نفسه.")]
        [SerializeField] Transform _shell;

        [Header("السلاح")]
        [Tooltip("الشكل اللي بيتنقل لإيد اللاعب في المرحلة ٤.")]
        [SerializeField] Transform _weaponVisual;
        [Tooltip("نقطة الإيد. فاضية = مفيش نقل، والمرحلة ٤ بتنتهي لوحدها.")]
        [SerializeField] Transform _handTarget;

        [Header("السلكي")]
        [Tooltip("ماتيريال سلكي اختياري. فاضي = تلوين انبعاث بدلًا منه.")]
        [SerializeField] Material _wireMaterial;

        public event System.Action Opened;

        public bool IsPlaying { get; private set; }
        public int Phase { get; private set; }

        Renderer[] _renderers;
        Material[][] _originalMats;
        Vector3[] _partHome;
        Vector3 _cameraHome;
        bool _cameraChecked;

        void Awake()
        {
            if (_parts == null || _parts.Length == 0)
            {
                var list = new System.Collections.Generic.List<Transform>();
                foreach (Transform child in transform) list.Add(child);
                _parts = list.ToArray();
            }
            if (_shell == null) _shell = transform;
            _renderers = GetComponentsInChildren<Renderer>(true);
            // المواد الأصلية بتتحفظ مرة واحدة عشان السلكي يقدر يترجّع بعد المرحلة ٣
            _originalMats = new Material[_renderers.Length][];
            for (int i = 0; i < _renderers.Length; i++)
                _originalMats[i] = _renderers[i] != null ? _renderers[i].sharedMaterials : null;

            _partHome = new Vector3[_parts.Length];
            for (int i = 0; i < _parts.Length; i++)
                _partHome[i] = _parts[i] != null ? _parts[i].localPosition : Vector3.zero;
        }

        [ContextMenu("Open")]
        public void Open()
        {
            if (IsPlaying) return;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            IsPlaying = true;
            var cam = Camera.main;
            _cameraHome = cam != null ? cam.transform.position : Vector3.zero;
            _cameraChecked = false;

            float step = Mathf.Max(0.1f, _duration / 4f);

            Phase = 1;
            Log(1, 0f);
            SetWire(true);
            float t = 0f;
            while (t < step) { t += Time.deltaTime; yield return null; }
            Log(1, t);

            Phase = 2;
            var from = new Vector3[_parts.Length];
            for (int i = 0; i < _parts.Length; i++)
                from[i] = _partHome[i] + (transform.forward * -0.6f) + (Vector3.up * 0.4f);
            t = 0f;
            while (t < step)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / step));
                for (int i = 0; i < _parts.Length; i++)
                    if (_parts[i] != null) _parts[i].localPosition = Vector3.Lerp(from[i], _partHome[i], k);
                yield return null;
            }
            Log(2, t);

            Phase = 3;
            Vector3 homeScale = _shell.localScale;
            t = 0f;
            while (t < step)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / step);
                _shell.localScale = Vector3.Lerp(homeScale * 1.15f, homeScale, k);
                yield return null;
            }
            _shell.localScale = homeScale;
            SetWire(false);
            Log(3, t);

            Phase = 4;
            if (_weaponVisual != null && _handTarget != null)
            {
                _weaponVisual.SetParent(_handTarget, false);
                _weaponVisual.localPosition = Vector3.zero;
                _weaponVisual.localRotation = Quaternion.identity;
            }
            t = 0f;
            while (t < step) { t += Time.deltaTime; yield return null; }
            Log(4, t);

            CheckCamera();
            IsPlaying = false;
            Phase = 0;
            Debug.Log($"CRATE_OPEN done total_ms={(int)(_duration * 1000f)} camera_moved={(_cameraChecked ? 0 : 1)}");
            Opened?.Invoke();
        }

        void CheckCamera()
        {
            var cam = Camera.main;
            if (cam == null) { _cameraChecked = true; return; }
            _cameraChecked = Vector3.Distance(cam.transform.position, _cameraHome) <= 0.01f;
            if (!_cameraChecked)
                Debug.LogWarning($"CRATE_OPEN camera_moved=1 delta_m={Vector3.Distance(cam.transform.position, _cameraHome):F3}");
        }

        void SetWire(bool on)
        {
            if (_wireMaterial == null) return;
            for (int ri = 0; ri < _renderers.Length; ri++)
            {
                var r = _renderers[ri];
                if (r == null) continue;
                if (on)
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = _wireMaterial;
                    r.sharedMaterials = mats;
                }
                else if (_originalMats[ri] != null)
                {
                    r.sharedMaterials = _originalMats[ri];
                }
            }
        }

        void Log(int phase, float t)
        {
            Debug.Log($"CRATE_OPEN phase={phase} t_ms={(int)(t * 1000f)} cam_x={_cameraHome.x:F2}");
        }
    }
}
