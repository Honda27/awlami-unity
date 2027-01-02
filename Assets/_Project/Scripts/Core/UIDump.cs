#if DEVELOPMENT_BUILD || UNITY_EDITOR
using UnityEngine; using UnityEngine.UI; using UnityEngine.SceneManagement; using TMPro;

public sealed class UIDump : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { var go = new GameObject("UIDump"); DontDestroyOnLoad(go); go.AddComponent<UIDump>(); }
    void Start() { Invoke(nameof(Dump), 20f); }
    static string P(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

    void Dump()
    {
        Debug.Log($"UIDUMP begin scenes={SceneManager.sceneCount} canvases={Resources.FindObjectsOfTypeAll<Canvas>().Length}");
        for (int i = 0; i < SceneManager.sceneCount; i++) Debug.Log($"UIDUMP scene {i} {SceneManager.GetSceneAt(i).name}");
        foreach (var c in Resources.FindObjectsOfTypeAll<Canvas>())
        {
            if (!c.gameObject.scene.IsValid()) continue;
            Debug.Log($"UIDUMP canvas name={c.name} enabled={c.enabled} activeInHierarchy={c.gameObject.activeInHierarchy} " +
                      $"mode={c.renderMode} order={c.sortingOrder} scale={c.scaleFactor:F3} els={c.GetComponentsInChildren<RectTransform>(false).Length}");
            if (!c.isActiveAndEnabled) continue;
            foreach (var rt in c.GetComponentsInChildren<RectTransform>(false))
            {
                var wc = new Vector3[4]; rt.GetWorldCorners(wc);
                string img = "none", col = "-", txt = "-";
                var im = rt.GetComponent<Image>();
                if (im != null) { img = im.sprite != null ? im.sprite.name : "none"; col = $"{im.color.r:F2},{im.color.g:F2},{im.color.b:F2},{im.color.a:F2}"; }
                var tx = rt.GetComponent<TMP_Text>();
                if (tx != null) txt = $"{tx.text.Replace("\n"," ")} fs={tx.fontSize}";
                Debug.Log($"UIDUMP el canvas={c.name} path={P(rt)} active={rt.gameObject.activeSelf} " +
                          $"aMin={rt.anchorMin} aMax={rt.anchorMax} piv={rt.pivot} pos={rt.anchoredPosition} size={rt.sizeDelta} " +
                          $"eul={rt.localEulerAngles} ls={rt.lossyScale} wc0={wc[0]} wc2={wc[2]} img={img} col={col} txt={txt}");
            }
        }
        Debug.Log("UIDUMP end");
    }
}
#endif
