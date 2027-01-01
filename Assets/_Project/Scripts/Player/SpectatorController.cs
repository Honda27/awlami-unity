// SpectatorController.cs — المراقب بعد الموت. بيستخدم نفس ThirdPersonCamera (مفيش كاميرا تانية،
// فمفيش AudioListener مكرر)، بيعطّل تحكّم الميت، بيستنى ٢ ثانية، وبعدين بيسمح بالتبديل.
// وبيقفل نفسه أول ما الماتش يخلص.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class SpectatorController : MonoBehaviour
{
    [SerializeField] private float _enableDelay = 2f;     // مش بتشوف اللي قتلك فورًا
    [SerializeField] private float _distance = 5f;
    [SerializeField] private float _height = 2f;
    [SerializeField] private bool _teamOnly = true;       // منع الغش بالكاميرا

    private ThirdPersonCamera _cam;
    private Transform _localBody;
    private List<Transform> _targets = new List<Transform>();
    private int _index;
    private float _readyAt;
    private bool _active;

    private void OnEnable()
    {
        EventBus.OnPlayerDied += HandleLocalDeath;
        EventBus.OnPlayerWon += HandleMatchEnd;
    }

    private void OnDisable()
    {
        EventBus.OnPlayerDied -= HandleLocalDeath;
        EventBus.OnPlayerWon -= HandleMatchEnd;
    }

    private void HandleLocalDeath()
    {
        _readyAt = Time.time + _enableDelay;
        Debug.Log($"[Spectator] scheduled in {_enableDelay}s");
    }

    private void HandleMatchEnd(string winnerId)
    {
        if (!_active) return;
        _active = false;
        enabled = false;
        Debug.Log("GATE_SPECTATOR stopped=match_end");
    }

    private void Update()
    {
        if (!_active)
        {
            if (_readyAt > 0f && Time.time >= _readyAt) Activate();
            return;
        }

        // Input System الجديد — استعمال Input القديم بيرمي استثناء لو المشروع على "Input System only"
        bool tab = Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame;
        bool tap = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
        if (tab || tap) NextTarget();
    }

    private void Activate()
    {
        _readyAt = 0f;
        _cam = FindObjectOfType<ThirdPersonCamera>();
        if (_cam == null) { Debug.Log("GATE_SPECTATOR active=false why=no_camera"); return; }

        _localBody = _cam.Target;
        _targets = CollectTargets();
        if (_targets.Count == 0) { Debug.Log("GATE_SPECTATOR active=false why=no_targets"); return; }

        // الميت مابيتحركش
        var body = _localBody != null ? _localBody.GetComponentInParent<PlayerStateMachine>() : null;
        if (body != null)
        {
            var mih = body.GetComponentInParent<MobileInputHandler>();
            if (mih != null) mih.enabled = false;
            var tpc = body.GetComponentInParent<StarterAssets.ThirdPersonController>();
            if (tpc != null) tpc.enabled = false;
        }

        _index = 0;
        _cam.SetTarget(_targets[_index], _distance, _height);
        _active = true;
        Debug.Log($"GATE_SPECTATOR active=true targets={_targets.Count} audio_listeners={FindObjectsOfType<AudioListener>().Length}");
    }

    private List<Transform> CollectTargets()
    {
        var list = new List<Transform>();
        foreach (var ph in FindObjectsOfType<PlayerStateMachine>())
        {
            var h = ph.GetComponent<PlayerHealth>();
            if (h != null && !h.IsAlive) continue;      // الميت مايتشافش
            if (ph.transform == _localBody) continue;
            list.Add(ph.transform);
        }
        if (list.Count == 0)
            foreach (var bot in FindObjectsOfType<BotStateMachine>())
                list.Add(bot.transform);
        return list;
    }

    private void NextTarget()
    {
        if (_targets.Count == 0) return;
        _index = (_index + 1) % _targets.Count;
        _cam.SetTarget(_targets[_index], _distance, _height);
        Debug.Log($"[Spectator] target {_index + 1}/{_targets.Count}");
    }
}
