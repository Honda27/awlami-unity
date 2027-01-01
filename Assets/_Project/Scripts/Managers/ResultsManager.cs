// ResultsManager.cs — بيقرر إمتى الماتش خلص، ويجمع النتيجة من ScoreManager + MatchStatsTracker،
// ويبعت شاشة النتائج، وبينادي MatchStatsReporter مرة واحدة. كان ناقص بالكامل.
using System.Collections.Generic;
using UnityEngine;

public class ResultsManager : SceneSingleton<ResultsManager>
{
    [SerializeField] private float _minMatchSeconds = 5f;   // مايحسبش «خلص» في أول ثانية
    private bool _shown;

    private void Update()
    {
        if (_shown) return;
        var mm = MatchManager.Instance;
        if (mm == null || !mm.IsMatchActive) return;
        if (mm.MatchStartTime + _minMatchSeconds > Time.time) return;
        if (mm.PlayersAlive > 1) return;
        Finish();
    }

    public void Finish()
    {
        if (_shown) return;
        _shown = true;

        var tracker = MatchStatsTracker.Instance;
        var rows = tracker != null ? tracker.Snapshot() : new List<PlayerMatchStats>();
        tracker?.StopTracking();

        var sm = ScoreManager.Instance;
        List<PlayerMatchData> table = sm != null ? sm.GetSortedScores() : new List<PlayerMatchData>();

        var reporter = FindObjectOfType<MatchStatsReporter>(true);
        if (reporter != null) reporter.ReportAtEndOfMatch();
        else Debug.Log("GATE_STATS sent=0 why=no_reporter");

        int placement = 0;
        if (rows.Count > 0) placement = rows[0].Placement;
        string title = placement == 1 ? "فوز" : "انتهى الماتش";

        var screen = FindObjectOfType<ResultsScreen>(true);
        if (screen != null)
        {
            screen.Show(title, table, rows);
            Debug.Log("GATE_RESULTS shown=true placement=" + placement + " table=" + table.Count + " stats=" + rows.Count);
        }
        else Debug.Log("GATE_RESULTS shown=false why=no_results_screen placement=" + placement);
    }
}
