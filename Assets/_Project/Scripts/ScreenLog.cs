using UnityEngine;

public class ScreenLog : MonoBehaviour
{
    string text = "";

    [RuntimeInitializeOnLoadMethod]
    static void Init()
    {
        var go = new GameObject("ScreenLog");
        DontDestroyOnLoad(go);
        go.AddComponent<ScreenLog>();
    }

    void OnEnable() => Application.logMessageReceived += Add;
    void OnDisable() => Application.logMessageReceived -= Add;

    void Add(string msg, string stack, LogType type)
    {
        if (type == LogType.Log && !msg.StartsWith("LOBBY_")) return;
        text = type + ": " + msg + "\n" + stack + "\n" + text;
        if (text.Length > 1500) text = text.Substring(0, 1500);
    }

    void OnGUI()
    {
        if (text == "") return;
        var s = new GUIStyle(GUI.skin.box) { fontSize = 24, wordWrap = true, alignment = TextAnchor.UpperLeft };
        GUI.Box(new Rect(20, 60, Screen.width * 0.6f, Screen.height * 0.6f), text, s);
    }
}
