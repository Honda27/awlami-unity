// PATH: Assets/_Project/Scripts/Managers/ResultsBootstrap.cs
//
// 2027-01-02 — العيب: ResultsManager مش موجود في أي مشهد، وResultsScreen مش موجود في Results.unity.
// فحتى لو EndMatch اتندهت، Show() بتضرب على Instance = null والشاشة مابتفصحش.
//
// الملف ده بيصلّح الاتنين من الكود — من غير أي تعديل YAML على مشاهد ٦ ميجا.
//
// سطور التحقق: RESULTS_BOOT · RESULTS_SCREEN_BOOT

using UnityEngine;
using UnityEngine.SceneManagement;

<<<<<<< HEAD
// 2027-01-02 (بناء): static class مينفعش يتحط كمكوّن في Results.unity — بقى MonoBehaviour
// والكود زي ما هو بالحرف. الـInit الثابت شغال عادي.
=======
// 2027-01-02 — بقى MonoBehaviour عشان يتحط كـGameObject في Results.unity
// (المدقق: الـGUID مش مربوط بأي مشهد). الـInit الثابت شغال زي ما هو.
>>>>>>> feat/ui-rule-landscape
public class ResultsBootstrap : MonoBehaviour
{
    private const string ArenaPrefix = "Arena";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string n = scene.name;

        // ResultsManager لازم يكون موجود في مشهد الماتش — هو اللي بيسمع EventBus.OnPlayerWon
        // البحث هنا إجباري: من غيره بيتعمل اتنين وSceneSingleton بيمسح واحد منهم في سكوت.
        if (n.StartsWith(ArenaPrefix))
        {
            if (Object.FindFirstObjectByType<ResultsManager>() == null)
            {
                var go = new GameObject("ResultsManager");
                go.AddComponent<ResultsManager>();
<<<<<<< HEAD
                Awlamy.Core.Mark.Line($"RESULTS_BOOT ok=1 scene={n}");
            }
            else
            {
                Awlamy.Core.Mark.Line($"RESULTS_BOOT ok=1 scene={n} source=scene");
=======
                Mark.I($"RESULTS_BOOT ok=1 scene={n}");
            }
            else
            {
                Mark.I($"RESULTS_BOOT ok=1 scene={n} source=scene");
>>>>>>> feat/ui-rule-landscape
            }
        }

        // Results.unity كان فاضي (٣٬٤٧٨ بايت · صفر GameObject) — الشاشة بتتبني بالكود
        if (n == ResultsManager.RESULTS_SCENE)
        {
            if (Object.FindFirstObjectByType<ResultsScreen>() == null)
            {
                var go = new GameObject("ResultsScreen");
                go.AddComponent<ResultsScreen>();
<<<<<<< HEAD
                Awlamy.Core.Mark.Line($"RESULTS_SCREEN_BOOT ok=1 scene={n} has_result={ResultsManager.HasResult}");
=======
                Mark.I($"RESULTS_SCREEN_BOOT ok=1 scene={n} has_result={ResultsManager.HasResult}");
>>>>>>> feat/ui-rule-landscape
            }
        }
    }
}
