// PATH: Assets/_Project/Scripts/Net/ReconnectClient.cs
// بيتحقق منه: اللاعب بيرجع لوحده بعد الانقطاع بنفس التوكن، وبيقف يحاول بعد ٩٠ ثانية.
using Mirror;
using UnityEngine;

/// <summary>
/// عميل إعادة الاتصال — بيتحط على بريفاب اللاعب.
/// بيولّد توكن مرة واحدة ويحفظه على الجهاز، وبيحاول يرجع لوحده بعد الانقطاع.
/// سطور التحقق: RECONNECT_TOKEN · RECONNECT_RETRY · RECONNECT_GIVEUP
/// </summary>
public class ReconnectClient : NetworkBehaviour
{
    private const string TokenKey = "awlamy_reconnect_token";
    private const float RetryDelay = 2f;

    private string _token;
    private float _giveUpAt = -1f;

    public override void OnStartLocalPlayer()
    {
        _token = PlayerPrefs.GetString(TokenKey, null);
        if (string.IsNullOrEmpty(_token))
        {
            _token = System.Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(TokenKey, _token);
            PlayerPrefs.Save();
        }
        Debug.Log($"RECONNECT_TOKEN token={_token}");
        CmdHello(_token);
    }

    [Command]
    private void CmdHello(string token)
    {
        if (ReconnectManager.Instance != null)
            ReconnectManager.Instance.ServerHello(token, connectionToClient, gameObject);
    }

    private void OnDisable()
    {
        if (!isLocalPlayer) return;
        _giveUpAt = Time.realtimeSinceStartup + ReconnectManager.GraceSeconds;
        Debug.Log($"RECONNECT_RETRY in={RetryDelay:F0}s grace={ReconnectManager.GraceSeconds:F0}s");
        Invoke(nameof(TryReconnect), RetryDelay);
    }

    private void TryReconnect()
    {
        if (NetworkClient.active) return;
        if (_giveUpAt > 0 && Time.realtimeSinceStartup > _giveUpAt)
        {
            Debug.Log("RECONNECT_GIVEUP reason=grace_over");
            return;
        }
        if (NetworkManager.singleton == null) { Debug.Log("RECONNECT_GIVEUP reason=no_manager"); return; }
        Debug.Log("RECONNECT_RETRY_NOW");
        NetworkManager.singleton.StartClient();
    }
}
