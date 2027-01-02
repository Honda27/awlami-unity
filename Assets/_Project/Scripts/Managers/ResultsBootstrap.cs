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

public static class ResultsBootstrap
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
        if (n.StartsWith(ArenaPrefix))
        {
            if (Object.FindObjectOfType<ResultsManager>() == null)
            {
                var go = new GameObject("ResultsManager");
                go.AddComponent<ResultsManager>();
                Debug.Log($"RESULTS_BOOT ok=1 scene={n}");
            }
            else
            {
                Debug.Log($"RESULTS_BOOT ok=1 scene={n} source=scene");
            }
        }

        // Results.unity فاضي (٣٬٤٧٨ بايت · صفر GameObject) — الشاشة بتتبني بالكود
        if (n == ResultsManager.RESULTS_SCENE)
        {
            if (Object.FindObjectOfType<ResultsScreen>() == null)
            {
                var go = new GameObject("ResultsScreen");
                go.AddComponent<ResultsScreen>();
                Debug.Log($"RESULTS_SCREEN_BOOT ok=1 scene={n} has_result={ResultsManager.HasResult}");
            }
        }
    }
}
