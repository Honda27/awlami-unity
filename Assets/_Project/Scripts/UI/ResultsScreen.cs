// ResultsScreen.cs — شاشة النتائج: عنوان + جدول اللاعبين + إحصاءات الماتش.
// إضافية بالكامل: بتظهر بس لما ResultsManager يناديها.
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class ResultsScreen : MonoBehaviour
{
    [SerializeField] private GameObject _root;
    [SerializeField] private TextMeshProUGUI _titleText;
    [SerializeField] private TextMeshProUGUI _statsText;
    [SerializeField] private TextMeshProUGUI _tableText;

    private void Awake()
    {
        if (_root != null) _root.SetActive(false);
    }

    public void Show(string title, List<PlayerMatchData> table, List<PlayerMatchStats> stats)
    {
        if (_root != null) _root.SetActive(true);
        if (_titleText != null) _titleText.text = title;

        if (_statsText != null && stats != null)
        {
            var sb = new StringBuilder();
            int n = 0;
            foreach (var s in stats)
            {
                if (n++ >= 10) break;
                sb.Append(s.PlayerId)
                  .Append(" · ضرر ").Append(s.DamageDealt.ToString("F0"))
                  .Append(" · قتل ").Append(s.Kills)
                  .Append(" · مركز ").Append(s.Placement > 0 ? s.Placement.ToString() : "—")
                  .Append(" · دقة ").Append((s.Accuracy * 100f).ToString("F0")).Append("%\n");
            }
            _statsText.text = sb.ToString();
        }

        if (_tableText != null && table != null)
        {
            var sb = new StringBuilder();
            int i = 1;
            foreach (var p in table)
                sb.Append(i++).Append(". ").Append(p.PlayerName)
                  .Append(" — قتل ").Append(p.Kills)
                  .Append(" · نقاط ").Append(p.Score).Append('\n');
            _tableText.text = sb.ToString();
        }
    }

    public void Hide()
    {
        if (_root != null) _root.SetActive(false);
    }
}
