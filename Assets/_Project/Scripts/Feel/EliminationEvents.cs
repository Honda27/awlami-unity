// EliminationEvents.cs — حدث القتل اللي بيوصل لكل الأجهزة.
// ملف جديد. مابيلمسش أي ملف موجود.
//
// ليه: PlayerHealth.OnAnyDeath بيتنادى على السيرفر بس. لكن
// EliminationManager.ApplyElimination بتتنادى من NetRpcRelay **على كل جهاز**،
// ومعاها (eliminatedId · killerId · placement). فالحدث ده هو الطريق الصح.
//
// الاستخدام: EliminationManager.ApplyElimination بتنادي EliminationEvents.Raise(...) مرة واحدة.
//
// سطور التحقق: ELIM_RAISE · ELIM_LOCAL_KILL · ELIM_LOCAL_DEATH · ELIM_WIN

using System;
using UnityEngine;

namespace Awlamy.Feel
{
    public static class EliminationEvents
    {
        /// <summary>(eliminatedId, killerId, placement) — بتتنادى على كل جهاز.</summary>
        public static event Action<string, string, int> OnElimination;

        /// <summary>(winnerId) — بتتنادى على كل جهاز.</summary>
        public static event Action<string> OnWinner;

        public static void Raise(string eliminatedId, string killerId, int placement)
        {
            Debug.Log($"ELIM_RAISE eliminated={eliminatedId} killer={killerId} placement={placement}");
            OnElimination?.Invoke(eliminatedId, killerId, placement);
        }

        public static void RaiseWinner(string winnerId)
        {
            Debug.Log($"ELIM_RAISE winner={winnerId}");
            OnWinner?.Invoke(winnerId);
        }

        /// <summary>معرّف اللاعب المحلي زي ما PlayerHealth بيبعته (netId كنص).</summary>
        public static string LocalId()
        {
            var p = Mirror.NetworkClient.localPlayer;
            return p != null ? p.netId.ToString() : "";
        }

        public static bool IsLocal(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var local = LocalId();
            return local.Length > 0 && local == id;
        }
    }
}
