// AuthService.cs — تنفيذ IAuthService على ناكاما. كان العقد موجود من غير أي تنفيذ،
// فمفيش PlayerId ولا جلسة ولا تسجيل. PlayFab/EOS ما اتكتبش عليهم.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Awlamy.Net;
using Nakama;
using UnityEngine;

public class AuthService : IAuthService
{
    public static AuthService Instance { get; private set; }

    private IClient _client;
    private ISession _session;
    private NakamaConfig _config;

    public bool IsLoggedIn => _session != null && !_session.IsExpired;
    public string PlayerId => _session != null ? _session.UserId : string.Empty;
    public string PlayerName => _session != null ? _session.Username : string.Empty;
    public ISession Session => _session;

    public AuthService(NakamaConfig config = null)
    {
        _config = config != null ? config : Resources.Load<NakamaConfig>("NakamaConfig");
        if (_config != null)
        {
            var key = _config.ResolveServerKey();
            if (string.IsNullOrEmpty(key))
                Debug.LogError("[Auth] مفتاح ناكاما مش موجود (لا في الأصل ولا في AWLAMY_NAKAMA_KEY ولا nakama.key) — الاتصال ما اتعملش");
            else
                _client = new Client(_config.scheme, _config.host, _config.port, key);
        }
        Instance = this;
    }

    private static void Retry(Func<Task<ISession>> call, Action<ISession> onSession, Action<string> onFail)
    {
        // محاولتين إضافيتين بتأخير ١ ث و٢ ث
        _ = Run(call, onSession, onFail);
    }

    private static async Task Run(Func<Task<ISession>> call, Action<ISession> onSession, Action<string> onFail)
    {
        for (int attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var s = await call();
                onSession?.Invoke(s);
                return;
            }
            catch (Exception e)
            {
                if (attempt == 2) { onFail?.Invoke(e.Message); return; }
                await Task.Delay(1000 * (attempt + 1));
            }
        }
    }

    public void Login(string email, string password, Action onSuccess, Action<string> onFail)
    {
        if (_client == null) { onFail?.Invoke("NakamaConfig مش موجود"); return; }
        Retry(() => _client.AuthenticateEmailAsync(email, password, null, false),
              s => { _session = s; ApplyToGame(); onSuccess?.Invoke(); },
              onFail);
    }

    public void Register(string username, string email, string password, Action onSuccess, Action<string> onFail)
    {
        if (_client == null) { onFail?.Invoke("NakamaConfig مش موجود"); return; }
        Retry(() => _client.AuthenticateEmailAsync(email, password, username, true),
              s => { _session = s; ApplyToGame(); onSuccess?.Invoke(); },
              onFail);
    }

    /// <summary>دخول بالجهاز — نفس المسار اللي NakamaLobbyProvider بيستخدمه، من غير كلمة سر.</summary>
    public void LoginDevice(string deviceId, Action onSuccess, Action<string> onFail)
    {
        if (_client == null) { onFail?.Invoke("NakamaConfig مش موجود"); return; }
        Retry(() => _client.AuthenticateDeviceAsync(deviceId, null, true),
              s => { _session = s; ApplyToGame(); onSuccess?.Invoke(); },
              onFail);
    }

    public void Logout()
    {
        _session = null;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.LocalPlayerId = string.Empty;
            GameManager.Instance.LocalPlayerName = string.Empty;
        }
        Debug.Log("[Auth] logged out");
    }

    private void ApplyToGame()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.LocalPlayerId = PlayerId;
        GameManager.Instance.LocalPlayerName = string.IsNullOrEmpty(PlayerName) ? "Player" : PlayerName;
        Debug.Log($"GATE_ID source=nakama id={PlayerId} name={GameManager.Instance.LocalPlayerName} expires={_session?.ExpireTime}");
    }
}
