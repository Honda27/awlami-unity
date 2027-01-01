// KillBridge.cs — بيحوّل حدث القتل اللي بيوصل لكل الأجهزة للمكافآت كلها.
// ملف جديد. مابيلمسش أي ملف موجود.
//
// بيسمع EliminationEvents.OnElimination / OnWinner وبيوزّع على:
//   هزّة القتل · إشعار Achievement · XP · مهمة القتل · إنجاز القتل
//   والفوز: مهمة الفوز · إنجاز الفوز
//
// سطور التحقق: KILL_BRIDGE *

using UnityEngine;

namespace Awlamy.Feel
{
    public sealed class KillBridge : MonoBehaviour
    {
        void OnEnable()
        {
            EliminationEvents.OnElimination += OnElimination;
            EliminationEvents.OnWinner += OnWinner;
            Debug.Log("KILL_BRIDGE ready");
        }

        void OnDisable()
        {
            EliminationEvents.OnElimination -= OnElimination;
            EliminationEvents.OnWinner -= OnWinner;
        }

        void OnElimination(string eliminatedId, string killerId, int placement)
        {
            if (EliminationEvents.IsLocal(killerId))
            {
                Haptics.KillBuzz();
                ToastHooks.NotifyKill();
                ProgressionHooks.KillXp();
                MissionHooks.ReportKill();
                BattleRoyale.Achievements.AchievementService.Instance?.ReportKill();
                Debug.Log("KILL_BRIDGE event=local_kill");
            }

            if (EliminationEvents.IsLocal(eliminatedId))
            {
                Debug.Log($"KILL_BRIDGE event=local_death placement={placement}");
            }
        }

        void OnWinner(string winnerId)
        {
            if (!EliminationEvents.IsLocal(winnerId)) return;
            MissionHooks.ReportWin();
            BattleRoyale.Achievements.AchievementService.Instance?.ReportWin();
            Debug.Log("KILL_BRIDGE event=local_win");
        }
    }
}
