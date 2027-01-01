// ArenaLoader.cs — كان ٩ أسطر بينادي OnArenaLoaded بـ?. من غير ما يحمّل أي أرينا:
// مع Mirror الـ?. معناها صفر تحميل وصفر لوج. دلوقتي بيحمّل المشهد فعلاً وبيطبع كل فرع.
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ArenaLoader : MonoBehaviour
{
    [SerializeField] private string _arenaScene = "Arena_01";
    [SerializeField] private bool _loadAdditively = false;

    private void Start()
    {
        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        if (string.IsNullOrEmpty(_arenaScene))
        {
            Debug.Log("GATE_ARENA loaded=false why=no_scene_name");
            yield break;
        }

        if (SceneManager.GetActiveScene().name == _arenaScene)
        {
            Debug.Log("GATE_ARENA loaded=true mode=already_active scene=" + _arenaScene);
            Notify();
            yield break;
        }

        if (!Application.CanStreamedLevelBeLoaded(_arenaScene))
        {
            Debug.Log("GATE_ARENA loaded=false why=not_in_build_settings scene=" + _arenaScene);
            yield break;
        }

        var op = SceneManager.LoadSceneAsync(_arenaScene, _loadAdditively ? LoadSceneMode.Additive : LoadSceneMode.Single);
        if (op == null)
        {
            Debug.Log("GATE_ARENA loaded=false why=load_returned_null scene=" + _arenaScene);
            yield break;
        }

        while (!op.isDone) yield return null;

        Debug.Log("GATE_ARENA loaded=true mode=" + (_loadAdditively ? "additive" : "single") + " scene=" + _arenaScene);
        Notify();
    }

    private void Notify()
    {
        if (PhotonNetworkManager.Instance == null)
        {
            Debug.Log("GATE_ARENA notify=skipped why=no_network_manager");
            return;
        }
        PhotonNetworkManager.Instance.OnArenaLoaded();
        Debug.Log("GATE_ARENA notify=sent");
    }
}
