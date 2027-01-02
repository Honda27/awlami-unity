// PATH: Assets/_Project/Scripts/UI/MainMenu/LeaderboardManager.cs
// لوحة الترتيب — بتقرا من **ناكاما**، مش من PlayFab.
//
// تعديل ٢ يناير (قاعدة R في DEFECT-LOG):
// النسخة القديمة كانت بتقرا من PlayFab بـ`GetLeaderboardRequest`، والكتابة على PlayFab
// (`SubmitLocalScoreToPlayFab`) **صفر مستدعي** — يعني اللوحة كانت بتقرا من مكان محدش بيكتب فيه،
// وبتفضل فاضية للأبد. دلوقتي القراءة من نفس المصدر اللي بيكتب: `awlamy_global` على ناكاما،
// عن طريق `LeaderboardService` اللي بيقرا من نفس اللوحة اللي `awlamy_score_report` بيكتب فيها.
//
// نفس الواجهة العامة: `FetchAndDisplay()` — اللي بيناديها في المشهد مش هيتغيّر.
// نفس أسماء الحقول في الصفوف: `RankText` · `PlayerNameText` · `ScoreText`.
//
// سطور التحقق: LB_UI_READY · LB_UI_ROWS · LB_UI_SELF · LB_UI_FAIL · LB_UI_EMPTY

using System.Collections.Generic;
using Awlamy.Net;
using UnityEngine;
using TMPro;

public class LeaderboardManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _content;
    [SerializeField] private GameObject _rowPrefab;

    [Header("Settings")]
    [Tooltip("عدد الصفوف اللي بتتعرض. مصدر البيانات ناكاما — الاسم هنا للعرض بس")]
    [SerializeField] private int _maxResults = 20;

    [Header("Your Rank Row")]
    [SerializeField] private GameObject _yourRankRow;
    [SerializeField] private TMP_Text _yourRankRankText;
    [SerializeField] private TMP_Text _yourRankNameText;
    [SerializeField] private TMP_Text _yourRankScoreText;

    private readonly List<GameObject> _spawnedRows = new List<GameObject>();
    private LeaderboardService _service;

    void Awake()
    {
        Debug.Log("LB_UI_READY source=nakama");
    }

    /// <summary>بيتنادى من زرار أو عند فتح الشاشة. نفس الاسم القديم.</summary>
    public void FetchAndDisplay()
    {
        ClearRows();
        if (_yourRankRow != null) _yourRankRow.SetActive(false);

        var provider = FindObjectOfType<NakamaLobbyProvider>();
        if (provider == null || provider.Client == null || provider.Session == null)
        {
            Debug.Log("LB_UI_FAIL :: مفيش اتصال بناكاما — اللوحة فاضية");
            return;
        }

        if (_service == null) _service = new LeaderboardService(provider);
        _service.GetTopPlayers(_maxResults, OnRows, OnFail);
    }

    void OnRows(List<LeaderboardEntry> rows)
    {
        if (rows == null || rows.Count == 0)
        {
            Debug.Log("LB_UI_EMPTY :: اللوحة رجعت صفر صف — مفيش نتايج مسجلة بعد");
            return;
        }

        string me = LocalUserId();

        foreach (var e in rows)
        {
            if (_rowPrefab != null && _content != null)
            {
                var row = Instantiate(_rowPrefab, _content);
                row.SetActive(true);

                var texts = row.GetComponentsInChildren<TMP_Text>(true);
                foreach (var t in texts)
                {
                    if (t.gameObject.name == "RankText") t.text = e.Rank.ToString();
                    else if (t.gameObject.name == "PlayerNameText") t.text = string.IsNullOrEmpty(e.PlayerName) ? "لاعب" : e.PlayerName;
                    else if (t.gameObject.name == "ScoreText") t.text = e.Score.ToString();
                }
                _spawnedRows.Add(row);
            }

            // صف «ترتيبك» من نفس القايمة — مش طلب شبكة تاني
            if (!string.IsNullOrEmpty(me) && e.PlayerId == me) ShowSelf(e);
        }

        Debug.Log($"LB_UI_ROWS rows={rows.Count}");
    }

    void ShowSelf(LeaderboardEntry e)
    {
        if (_yourRankRow == null) return;
        _yourRankRow.SetActive(true);
        if (_yourRankRankText != null) _yourRankRankText.text = e.Rank.ToString();
        if (_yourRankNameText != null) _yourRankNameText.text = string.IsNullOrEmpty(e.PlayerName) ? "لاعب" : e.PlayerName;
        if (_yourRankScoreText != null) _yourRankScoreText.text = e.Score.ToString();
        Debug.Log($"LB_UI_SELF rank={e.Rank} score={e.Score}");
    }

    void OnFail()
    {
        Debug.Log("LB_UI_FAIL :: قراءة اللوحة فشلت");
    }

    static string LocalUserId()
    {
        var provider = FindObjectOfType<NakamaLobbyProvider>();
        return provider != null && provider.Session != null ? provider.Session.UserId : "";
    }

    void ClearRows()
    {
        foreach (var row in _spawnedRows)
            if (row != null) Destroy(row);
        _spawnedRows.Clear();
    }
}
