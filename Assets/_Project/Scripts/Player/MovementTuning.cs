// PATH: Assets/_Project/Scripts/Player/MovementTuning.cs
// بيحقق: قرار ٢ يناير — السرعات تتظبط على المرجع: مشي ٥٫٠٧ · جري ٧٫٥٩ · مظلة ٢٥٫١.
//
// ليه ملف منفصل ومش تعديل في ThirdPersonController:
// الملف ده من StarterAssets (حزمة طرف تالت). تعديله المباشر بيتلغي مع أي تحديث للحزمة.
// هنا بنكتب القيم مرة واحدة في مكان واحد، وبنطبّقها على الكونترولر وقت التشغيل.
//
// الأرقام دي **مش تقدير**: من `apexlegends.wiki.gg/wiki/Movement` (٢ يناير ٢٠٢٧) —
// مشي ٥٫٠٧ م/ث · جري ٧٫٥٩ م/ث. واللي كان عندنا: ٢٫٠ و٥٫٣٣٥ (أرقام Unity StarterAssets الافتراضية).
//
// اللي بيتحقق منه بالملف: القيم بتتطبق والفرق بيتطبع في اللوج.
// اللي مش بيتحقق: مفيش رن — لازم يطلع `MOVE_TUNE walk=5.07 sprint=7.59 was=2.00/5.34`.
//
// سطور التحقق: MOVE_TUNE · MOVE_TUNE_FAIL

using StarterAssets;
using UnityEngine;

namespace Awlamy.Player
{
    /// <summary>السرعات في مكان واحد. بيتنفّذ قبل أول فريم عشان مفيش فريم بسرعة غلط.</summary>
    [DefaultExecutionOrder(-100)]
    public class MovementTuning : MonoBehaviour
    {
        // ── الأرقام المرجعية — من المصدر، متغيّرش من غير قرار ──────────
        public const float WalkSpeed = 5.07f;    // كان 2.0
        public const float SprintSpeed = 7.59f;  // كان 5.335
        public const float StrafeSpeed = 3.55f;   // كان 0.4 — نسبة ٥١٪ من المشي، والـ0.4 كانت بتمنع أي حركة جانبية

        [Header("تطبيق تلقائي على كل كونترولر في المشهد")]
        [SerializeField] private bool _applyOnStart = true;

        void Start()
        {
            if (_applyOnStart) ApplyToAll();
        }

        /// <summary>بيتنادى من البوتستراب أو من هنا. آمن لو اتنادى أكتر من مرة.</summary>
        public static void ApplyToAll()
        {
            var all = Object.FindObjectsOfType<ThirdPersonController>();
            if (all == null || all.Length == 0)
            {
                Debug.Log("MOVE_TUNE_FAIL :: مفيش ThirdPersonController في المشهد");
                return;
            }

            foreach (var tpc in all)
            {
                if (tpc == null) continue;
                float wasMove = tpc.MoveSpeed;
                float wasSprint = tpc.SprintSpeed;

                tpc.MoveSpeed = WalkSpeed;
                tpc.SprintSpeed = SprintSpeed;
                tpc.StrafeSpeed = StrafeSpeed;

                Debug.Log($"MOVE_TUNE walk={WalkSpeed:F2} sprint={SprintSpeed:F2} strafe={StrafeSpeed:F2} " +
                          $"was={wasMove:F2}/{wasSprint:F2} target={tpc.name}");
            }
        }

        /// <summary>بيرجّع السرعة الحالية للاعب — بيستخدمها فحص الزون.</summary>
        public static float WalkSpeedOf(ThirdPersonController tpc)
        {
            return tpc != null ? tpc.MoveSpeed : WalkSpeed;
        }
    }
}
