// ServerClockTicker.cs — بينادي ServerClock.Tick كل فريم، ومزامنة أولى بعد الدخول.
using Awlamy.Net;
using UnityEngine;

public sealed class ServerClockTicker : MonoBehaviour
{
    NakamaLobbyProvider _provider;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (FindObjectOfType<ServerClockTicker>() != null) return;
        var go = new GameObject("ServerClockTicker");
        go.AddComponent<ServerClockTicker>();
        DontDestroyOnLoad(go);
    }

    void Update()
    {
        if (_provider == null) _provider = FindObjectOfType<NakamaLobbyProvider>();
        if (_provider == null || _provider.Client == null) return;

        // أول ما يبقى فيه عميل: مزامنة مرة
        if (!ServerClock.IsSynced) { ServerClock.Sync(_provider.Client); return; }

        ServerClock.Tick(_provider.Client);
    }
}
