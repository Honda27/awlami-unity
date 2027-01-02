// PATH: Assets/_Project/Scripts/Net/DataService.cs
// بيحقق: IDataService — الحفظ السحابي اللي كان واجهة فاضية.
//
// نسخة ٢ بعد مراجعة ٢ يناير — الإصلاحات:
//   • permission_write = 0: مفيش كتابة من العميل خالص. (عيب حاجز ٢)
//   • الكلاينت بيقرا ok من رد الـRPC والرفض بيتحسب فشل. (عيب حاجز ١)
//   • matchId بيتبعت مع كل تقرير. (عيب ٧)
//   • LoadPlayerData بترجّع البيانات فعلًا بدل ما تفكها وترميها. (عيب ٨)
//   • SavePlayerData بقى بينادي awlamy_profile_save — الاسم بس، ومفيش أي رقم نتيجة من العميل.
//
// سطور التحقق: DATA_READY · DATA_SAVE · DATA_LOAD · DATA_SCORE · DATA_SCORE_REJECTED · DATA_FAIL

using System;
using System.Collections;
using Awlamy.Net;
using Nakama;
using UnityEngine;
using System.Linq;

/// <summary>حفظ اللاعب على ناكاما. العميل بيقرا، والكتابة كلها على السيرفر.</summary>
public class DataService : IDataService
{
    const string Collection = "player";
    const string Key = "profile";
    const string RpcScore = "awlamy_score_report";
    const string RpcSave = "awlamy_profile_save";

    readonly NakamaLobbyProvider _provider;

    /// <summary>آخر ملف اتقرا من السحابة. null يعني مفيش حفظ سابق.</summary>
    public PlayerData Current { get; private set; }

    public DataService(NakamaLobbyProvider provider)
    {
        _provider = provider;
        Debug.Log("DATA_READY provider=" + (provider != null ? "1" : "0"));
    }

    // ── حفظ الاسم — على السيرفر ────────────────────────────────────
    public void SavePlayerData(PlayerData data, Action onSuccess, Action onFail)
    {
        if (!Ready(onFail)) return;
        if (data == null) { Debug.Log("DATA_FAIL save :: بيانات فاضية"); onFail?.Invoke(); return; }
        _provider.StartCoroutine(SaveRoutine(data, onSuccess, onFail));
    }

    IEnumerator SaveRoutine(PlayerData data, Action onSuccess, Action onFail)
    {
        // الاسم بس اللي بيتحكم فيه اللاعب. الأرقام بتتحسب على السيرفر ومش بتتمرر من هنا.
        var payload = JsonUtility.ToJson(new SaveRequest { playerName = data.PlayerName });

        var task = _provider.Client.RpcAsync(_provider.Session, RpcSave, payload);
        while (!task.IsCompleted) yield return null;

        if (task.IsFaulted)
        {
            string msg = task.Exception?.GetBaseException().Message ?? "";
            if (msg.Contains("404") || msg.Contains("not found"))
                Debug.Log("DATA_FAIL save :: " + RpcSave + " مش معرّف على السيرفر");
            else
                Debug.Log("DATA_FAIL save :: " + msg);
            onFail?.Invoke();
            yield break;
        }

        var reply = Parse(task.Result.Payload);
        if (reply == null || !reply.ok)
        {
            Debug.Log($"DATA_SAVE_REJECTED err={(reply != null ? reply.err : "رد مش مقروء")}");
            onFail?.Invoke();
            yield break;
        }

        if (Current != null) Current.PlayerName = data.PlayerName;
        Debug.Log($"DATA_SAVE ok=1 name_len={(data.PlayerName != null ? data.PlayerName.Length : 0)}");
        onSuccess?.Invoke();
    }

    // ── تحميل ──────────────────────────────────────────────────────
    public void LoadPlayerData(string playerId, Action<PlayerData> onSuccess, Action onFail)
    {
        if (!Ready(onFail)) return;
        _provider.StartCoroutine(LoadRoutine(playerId, onSuccess, onFail));
    }

    IEnumerator LoadRoutine(string playerId, Action<PlayerData> onSuccess, Action onFail)
    {
        var id = new StorageObjectId { Collection = Collection, Key = Key, UserId = _provider.Session.UserId };

        var task = _provider.Client.ReadStorageObjectsAsync(_provider.Session, new[] { id });
        while (!task.IsCompleted) yield return null;

        if (task.IsFaulted)
        {
            Debug.Log("DATA_FAIL load :: " + task.Exception?.GetBaseException().Message);
            onFail?.Invoke();
            yield break;
        }

        var objects = task.Result?.Objects?.ToList();
        if (objects == null || objects.Count == 0)
        {
            // مفيش حفظ سابق — مش خطأ. اللاعب الجديد بيبدأ من صفر.
            Current = null;
            Debug.Log("DATA_LOAD ok=1 found=0 player=" + playerId);
            onSuccess?.Invoke(null);
            yield break;
        }

        PlayerData parsed = null;
        try { parsed = JsonUtility.FromJson<PlayerData>(objects[0].Value); } catch { }
        if (parsed == null) { Debug.Log("DATA_FAIL load :: رد مش مقروء"); onFail?.Invoke(); yield break; }

        Current = parsed;
        Debug.Log($"DATA_LOAD ok=1 found=1 player={playerId} matches={parsed.MatchesPlayed} score={parsed.TotalScore}");
        onSuccess?.Invoke(parsed);
    }

    // ── نتيجة الماتش — على السيرفر ─────────────────────────────────
    public void UpdateScoreAfterMatch(string playerId, string matchId, int kills, int deaths, int score, bool won,
                                      int place, int minutes,
                                      Action onSuccess, Action onFail)
    {
        if (!Ready(onFail)) return;
        if (string.IsNullOrEmpty(matchId))
            Debug.Log("DATA_SCORE_WARN :: مفيش رقم ماتش — حماية التكرار بقت نافذة ٣٠ ثانية بس");

        _provider.StartCoroutine(ScoreRoutine(playerId, matchId, kills, deaths, score, won, place, minutes, onSuccess, onFail));
    }

    IEnumerator ScoreRoutine(string playerId, string matchId, int kills, int deaths, int score, bool won,
                             int place, int minutes,
                             Action onSuccess, Action onFail)
    {
        var payload = JsonUtility.ToJson(new ScoreRequest
        {
            playerId = playerId, matchId = matchId,
            kills = kills, deaths = deaths, score = score, won = won,
            place = place, minutes = minutes
        });

        var task = _provider.Client.RpcAsync(_provider.Session, RpcScore, payload);
        while (!task.IsCompleted) yield return null;

        if (task.IsFaulted)
        {
            string msg = task.Exception?.GetBaseException().Message ?? "";
            if (msg.Contains("404") || msg.Contains("not found"))
                Debug.Log("DATA_SCORE_RPC_MISSING rpc=" + RpcScore + " :: السيرفر لازم يعرّفه");
            else
                Debug.Log("DATA_FAIL score :: " + msg);
            onFail?.Invoke();
            yield break;
        }

        var reply = Parse(task.Result.Payload);

        // الرفض بييجي بحالة 200 — لازم يتقرا ok، مش بس IsFaulted.
        if (reply == null || !reply.ok)
        {
            Debug.Log($"DATA_SCORE_REJECTED err={(reply != null ? reply.err : "رد مش مقروء")}");
            onFail?.Invoke();
            yield break;
        }

        if (Current != null)
        {
            Current.TotalScore = reply.score;
            Current.TotalKills = reply.kills;
            Current.TotalDeaths = reply.deaths;
            Current.MatchesPlayed = reply.matches;
        }

        Debug.Log($"DATA_SCORE ok=1 player={playerId} match={matchId} kills={kills} score={reply.score} total={reply.score}");
        onSuccess?.Invoke();
    }

    static ScoreReply Parse(string payload)
    {
        try { return JsonUtility.FromJson<ScoreReply>(payload); } catch { return null; }
    }

    bool Ready(Action onFail)
    {
        if (_provider == null || _provider.Client == null || _provider.Session == null)
        {
            Debug.Log("DATA_FAIL :: مفيش اتصال بناكاما");
            onFail?.Invoke();
            return false;
        }
        return true;
    }

    [Serializable] class SaveRequest { public string playerName; }
    [Serializable]
    class ScoreRequest
    {
        public string playerId; public string matchId;
        public int kills; public int deaths; public int score; public bool won;
        public int place; public int minutes;   // 2027-01-02: السيرفر بيرفض التقرير من غيرهم
    }
    [Serializable]
    class ScoreReply
    {
        public bool ok; public string err;
        public int score; public int kills; public int deaths; public int matches; public bool won;
    }
}
