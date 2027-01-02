using UnityEngine;
using StarterAssets;

public class CanvasInputWatcher : MonoBehaviour
{
    StarterAssetsInputs _cachedInputs;   // 2027-01-02: GetComponent كل فريم

    private UICanvasControllerInput _canvasInput;

    void Awake()
    {
        _canvasInput = GetComponent<UICanvasControllerInput>();
    }

    void Update()
    {
        if (_canvasInput.starterAssetsInputs != null) return;

        var player = GameObject.FindWithTag("Player");
        if (player == null) return;

        var inputs = _cachedInputs;
        if (inputs == null) { _cachedInputs = player.GetComponent<StarterAssetsInputs>(); inputs = _cachedInputs; }
        if (inputs != null)
        {
            _canvasInput.starterAssetsInputs = inputs;
            enabled = false; // stop checking once found
        }
    }
}