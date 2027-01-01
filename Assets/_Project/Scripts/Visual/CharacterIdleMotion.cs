using UnityEngine;

namespace Awlamy.Visual
{
    /// <summary>
    /// حركة idle حقيقية للشخصية من غير أي كليب أنيميشن: تنفّس + ميل بسيط + رجة رأس،
    /// كلها على الموديل جوه اللاعب مش على الـroot (عشان الـnetwork transform ما يتأثرش).
    /// الأرقام كلها في الـInspector، ومفيش أي حالة داخلية محفوظة — فالنسخة اللي بتتشغل
    /// على السيرفر والعميل بتطلع نفس الحركة في نفس الثانية.
    /// </summary>
    public sealed class CharacterIdleMotion : MonoBehaviour
    {
        [SerializeField] Transform _model;
        [SerializeField] float _breatheHz = 0.28f;
        [SerializeField] float _breatheScale = 0.012f;
        [SerializeField] float _swayDegrees = 1.6f;
        [SerializeField] float _swayHz = 0.11f;
        [SerializeField] float _headTurnDegrees = 3.5f;
        [SerializeField] float _headTurnHz = 0.07f;

        Vector3 _baseScale;
        Quaternion _baseLocalRot;
        Transform _head;
        Quaternion _headBaseRot;
        float _t;

        void Awake()
        {
            if (_model == null) _model = transform;
            _baseScale = _model.localScale;
            _baseLocalRot = _model.localRotation;
            _head = FindHead(_model);
            if (_head != null) _headBaseRot = _head.localRotation;
        }

        void Update()
        {
            _t += Time.deltaTime;

            float breathe = 1f + Mathf.Sin(_t * _breatheHz * Mathf.PI * 2f) * _breatheScale;
            _model.localScale = new Vector3(_baseScale.x, _baseScale.y * breathe, _baseScale.z);

            float sway = Mathf.Sin(_t * _swayHz * Mathf.PI * 2f) * _swayDegrees;
            _model.localRotation = _baseLocalRot * Quaternion.Euler(0f, 0f, sway);

            if (_head != null)
            {
                float turn = Mathf.Sin(_t * _headTurnHz * Mathf.PI * 2f) * _headTurnDegrees;
                _head.localRotation = _headBaseRot * Quaternion.Euler(0f, turn, 0f);
            }
        }

        static Transform FindHead(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name.IndexOf("head", System.StringComparison.OrdinalIgnoreCase) >= 0) return t;
            return null;
        }
    }
}
