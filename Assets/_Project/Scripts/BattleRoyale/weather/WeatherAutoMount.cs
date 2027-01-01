// WeatherAutoMount.cs — بيركّب WeatherSystem في Arena_01 لو المشهد مش مركّبه.
// ليه: النظام كان مكتوب بس مش مركّب في أي مشهد (٠ مراجع للـGUID)، فالصوت مش بيشتغل أصلاً.
// مش بيلغي حاجة: لو المشهد فيه WeatherSystem متسجّل، بيسيب.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awlamy.BattleRoyale.Weather
{
    internal static class WeatherAutoMount
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
            OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Arena_01") return;
            if (Object.FindObjectOfType<WeatherSystem>() != null) return;
            var go = new GameObject("WeatherSystem");
            go.AddComponent<WeatherSystem>();
            Debug.Log("WEATHER_MOUNT scene=" + scene.name);
        }
    }
}
