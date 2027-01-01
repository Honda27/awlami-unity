// MatchBootstrap.cs — بيبدأ الماتش على جهاز واحد (host) من غير لوبي، عشان الماتش يبقى قابل للعب
// من غير ما نستنى سيرفر. إضافي بالكامل: لو فيه لوبي شغال وHost متعمل بالفعل، بيسكت.
//
// الترتيب: Host → استنى اللاعب يتعمل Spawn → BotManager.SpawnBots(seed, players)
// وBotManager هو اللي بينادي MatchManager.StartCountdown(totalAlive).
using System.Collections;
using Mirror;
using UnityEngine;

public class MatchBootstrap : MonoBehaviour
{
    [Header("Solo / Host")]
    [SerializeField] private bool _autoHost = true;
    [SerializeField] private int _seed = 12345;          // نفس البذرة الثابتة بتاعة أي قياس
    [SerializeField] private int _totalSlots = 30;       // مطابق لـBotManager._totalSlots
    [SerializeField] private float _startDelay = 1.0f;

    private bool _started;

    private void Start()
    {
        if (!_autoHost || _started) return;
        _started = true;
        StartCoroutine(BootRoutine());
    }

    private IEnumerator BootRoutine()
    {
        var nm = FindObjectOfType<NetworkManager>();
        if (nm == null) { Debug.Log("GATE_MATCH host=no_network_manager"); yield break; }

        if (!NetworkServer.active && !NetworkClient.active)
        {
            nm.StartHost();
            Debug.Log("GATE_MATCH host=started mode=" + nm.mode);
        }
        else Debug.Log("GATE_MATCH host=already_active server=" + NetworkServer.active + " client=" + NetworkClient.active);

        // استنى لحد ما اللاعب المحلي يتعمل له Spawn (Mirror بيعمله بعد StartHost)
        float t = 0f;
        while (NetworkClient.localPlayer == null && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
        Debug.Log("GATE_MATCH local_player=" + (NetworkClient.localPlayer != null ? "spawned" : "missing") + " wait=" + t.ToString("F2"));

        yield return new WaitForSeconds(_startDelay);

        if (!NetworkServer.active) { Debug.Log("GATE_MATCH bots=skipped_not_server"); yield break; }

        int players = Mathf.Max(1, NetworkServer.connections.Count);
        if (BotManager.Instance != null)
        {
            BotManager.Instance.SpawnBots(_seed, players);
            Debug.Log("GATE_MATCH bots=spawn_requested seed=" + _seed + " players=" + players + " slots=" + _totalSlots);
        }
        else Debug.Log("GATE_MATCH bots=no_bot_manager");
    }
}
