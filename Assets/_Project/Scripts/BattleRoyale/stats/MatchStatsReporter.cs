// MatchStatsReporter.cs — بيبعت إحصاءات كل لاعب مرة واحدة عند نهاية الماتش.
// الوجهة: ناكاما (قرار المدير). PlayFab و EOS ما اتكتبش عليهم ولا سطر.
// لو مسار ناكاما مش موصول بعد، بيطبع السطور في اللوج ويسجّل GATE — مش بيسكت.
using System.Collections.Generic;
using Awlamy.Net;
using UnityEngine;

public class MatchStatsReporter : MonoBehaviour
{
    private bool _sent;

    public void ReportAtEndOfMatch()
    {
        if (_sent) return;
        _sent = true;

        var tracker = MatchStatsTracker.Instance;
        if (tracker == null) { Debug.Log("GATE_STATS sent=0 why=no_tracker"); return; }

        var rows = tracker.Snapshot();
        int sent = 0;
        foreach (var r in rows)
        {
            if (Send(r)) sent++;
        }

        Debug.Log($"GATE_STATS rows={rows.Count} sent={sent} sink=nakama");
        foreach (var r in rows) Debug.Log("[Stats] " + r.ToString());
    }

    private bool Send(PlayerMatchStats s)
    {
        if (string.IsNullOrEmpty(s.PlayerId) || s.PlayerId == "world") return false;

        // مسار ناكاما: NetRpcRelay موجود، وبيتنادى على السيرفر بس
        if (!NetBridge.IsServer) return false;

        // مفيش endpoint للإحصاءات في ناكاما لسه — بنسجّل النية بوضوح بدل ما نبعت لمكان غلط
        Debug.Log($"[StatsReporter] nakama_pending player={s.PlayerId} damage={s.DamageDealt} place={s.Placement}");
        return false;
    }
}
