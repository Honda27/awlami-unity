// PATH: Assets/_Project/Scripts/Net/LeaderboardService.cs
// بيحقق: «ترتيب» — كان ILeaderboardService واجهة بس، صفر تنفيذ.
//
// نسخة ٢ بعد مراجعة ٢ يناير:
//   • UpdateEntry اتشالت — كانت بتضاعف النقاط (عيب ٦). الدخول للوحة من awlamy_score_report بس.
//   • Rank بقى من السيرفر (r.Rank) بدل عدّاد بالإيد (عيب ٩) — العدّاد كان بيغلط مع الترقيم.
//
// سطور التحقق: LB_READY · LB_TOP · LB_FAIL

using System;
using System.Collections;
using System.Collections.Generic;
using Awlamy.Net;
using Nakama;
using UnityEngine;
using Awlamy.Core;

/// <summary>لوحة الترتيب على ناكاما — قراءة بس. الكتابة بتحصل من مسار تقرير الماتش.</summary>
public class LeaderboardService : ILeaderboardService
{
    const string LeaderboardId = "awlamy_global";

    readonly NakamaLobbyProvider _provider;

    public LeaderboardService(NakamaLobbyProvider provider)
    {
        _provider = provider;
        Debug.Log($"LB_READY provider={(_provider != null ? 1 : 0)} board={LeaderboardId}");
    }

    public void GetTopPlayers(int count, Action<List<LeaderboardEntry>> onSuccess, Action onFail)
    {
        if (!Ready(onFail)) return;
        if (count <= 0) count = 20;
        _provider.StartCoroutine(TopRoutine(count, onSuccess, onFail));
    }

    IEnumerator TopRoutine(int count, Action<List<LeaderboardEntry>> onSuccess, Action onFail)
    {
        var task = _provider.Client.ListLeaderboardRecordsAsync(_provider.Session, LeaderboardId, null, count);
        while (!task.IsCompleted) yield return null;

        if (task.IsFaulted)
        {
            string msg = task.Exception?.GetBaseException().Message ?? "";
            if (msg.Contains("404") || msg.Contains("not found"))
                Debug.Log($"LB_FAIL top :: اللوحة {LeaderboardId} مش متعرّفة على السيرفر بعد");
            else
                Debug.Log("LB_FAIL top :: " + msg);
            onFail?.Invoke();
            yield break;
        }

        var list = new List<LeaderboardEntry>();
        var records = task.Result?.Records;
        if (records != null)
        {
            int fallback = 1;
            foreach (var r in records)
            {
                // الترتيب من السيرفر. العدّاد المحلي احتياطي بس لو السيرفر رجّع صفر.
                long rank; bool rankOk = long.TryParse(r.Rank, out rank);
<<<<<<< HEAD
                if (!rankOk) { rank = -1; Mark.Line("GATE lb_bad_rank=" + (r.Rank ?? "null")); }
=======
                if (!rankOk) { rank = -1; Mark.I("GATE lb_bad_rank=" + (r.Rank ?? "null")); }
>>>>>>> feat/ui-rule-landscape
                int score; int.TryParse(r.Score, out score);
                list.Add(new LeaderboardEntry
                {
                    PlayerId = r.OwnerId,
                    PlayerName = string.IsNullOrEmpty(r.Username) ? "لاعب" : r.Username,
                    Score = score,
                    TotalKills = ReadKills(r.Metadata),
                    Rank = rank > 0 ? (int)rank : (rankOk ? fallback : -1),
                });
                fallback++;
            }
        }

        Debug.Log($"LB_TOP rows={list.Count} board={LeaderboardId}");
        onSuccess?.Invoke(list);
    }

    static int ReadKills(string metadata)
    {
        if (string.IsNullOrEmpty(metadata)) return 0;
        try
        {
            var m = JsonUtility.FromJson<EntryMeta>(metadata);
            return m != null ? m.kills : 0;
        }
        catch { return 0; }
    }

    bool Ready(Action onFail)
    {
        if (_provider == null || _provider.Client == null || _provider.Session == null)
        {
            Debug.Log("LB_FAIL :: مفيش اتصال بناكاما");
            onFail?.Invoke();
            return false;
        }
        return true;
    }

    [Serializable] class EntryMeta { public int kills; }
}
