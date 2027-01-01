// AuthService.cs — تنفيذ IAuthService على ناكاما. كان العقد موجود من غير أي تنفيذ،
// فمفيش PlayerId ولا جلسة ولا تسجيل. PlayFab/EOS ما اتكتبش عليهم.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Awlamy.Net;
using Nakama;
using UnityEngine;

#if AWLAMI_FIREBASE
using Firebase.Auth;
using Google;
#endif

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

    // ── دخول جوجل ────────────────────────────────────────────
    // ناكاما بتقبل توكن جوجل (AuthenticateGoogleAsync). اللي ناقص هو مصدر التوكن:
    // مفيش أي مزوّد Google Sign-In في المشروع، فبيتسجل AUTH_SKIP بسبب واضح.
    // WebClientId من google-services.json بتاع المشروع (client_type 3) — معرّف عميل عام، مش سر
    public const string GoogleWebClientId = "884028507726-395hh9lrbnv347btvl42i33hb5h2bhl4.apps.googleusercontent.com";

    public async Task<bool> SignInWithGoogleAsync()
    {
#if AWLAMI_FIREBASE
        try
        {
            GoogleSignIn.Configuration = new GoogleSignInConfiguration
            {
                WebClientId = GoogleWebClientId,
                RequestIdToken = true,
                RequestEmail = true,
            };

            var gUser = await GoogleSignIn.DefaultInstance.SignIn();
            if (gUser == null || string.IsNullOrEmpty(gUser.IdToken))
            {
                Debug.Log("AUTH_FAIL google :: مفيش IdToken من Google Sign-In");
                return false;
            }
            Debug.Log("AUTH_OK google_signin email=" + gUser.Email + " token_len=" + gUser.IdToken.Length);

            try
            {
                var cred = GoogleAuthProvider.GetCredential(gUser.IdToken, null);
                var res = await FirebaseAuth.DefaultInstance.SignInWithCredentialAsync(cred);
                Debug.Log("AUTH_OK firebase uid=" + (res != null && res.User != null ? res.User.UserId : "?"));
            }
            catch (Exception e) { Debug.Log("AUTH_FAIL firebase :: " + e.GetType().Name + " " + e.Message); }

            return await SignInWithGoogleTokenAsync(gUser.IdToken);
        }
        catch (Exception e) { Debug.Log("AUTH_FAIL google :: " + e.GetType().Name + " " + e.Message); return false; }
#else
        var idToken = GoogleTokenProvider.GetIdToken();
        if (string.IsNullOrEmpty(idToken))
        {
            Debug.Log("AUTH_SKIP google :: مفيش مزوّد توكن جوجل في المشروع (Google Sign-In / Firebase Auth)");
            return false;
        }
        return await SignInWithGoogleTokenAsync(idToken);
#endif
    }

    public async Task<bool> SignInWithGoogleTokenAsync(string idToken)
    {
        if (_client == null) { Debug.LogError("AUTH_FAIL google :: مفيش client — NakamaConfig ناقص"); return false; }
        if (string.IsNullOrEmpty(idToken)) { Debug.Log("AUTH_FAIL google :: توكن فاضي"); return false; }
        try
        {
            var m = _client.GetType().GetMethod("AuthenticateGoogleAsync");
            if (m == null) { Debug.Log("AUTH_SKIP google :: AuthenticateGoogleAsync مش موجود في SDK ناكاما"); return false; }

            var ps = m.GetParameters();
            var args = new object[ps.Length];
            args[0] = idToken;
            for (int i = 1; i < ps.Length; i++)
                args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue
                        : (ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null);

            var task = m.Invoke(_client, args) as Task<ISession>;
            if (task == null) { Debug.Log("AUTH_FAIL google :: النتيجة مش Task<ISession>"); return false; }

            var s = await task;
            _session = s;
            Debug.Log("AUTH_OK google user=" + s.UserId + " name=" + s.Username);
            return true;
        }
        catch (Exception e) { Debug.Log("AUTH_FAIL google :: " + e.GetType().Name + " " + e.Message); return false; }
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

/// <summary>
/// بيجيب Google ID token من أي مزوّد موجود في المشروع، من غير أي اعتماد وقت الترجمة.
/// الترتيب: Google Sign-In الرسمي → Firebase Auth. لو مفيش، بيرجّع null بسبب في اللوج.
/// </summary>
public static class GoogleTokenProvider
{
    public static string GetIdToken()
    {
        var t = FindType("Google.GoogleSignIn");
        if (t != null)
        {
            try
            {
                var def = t.GetProperty("DefaultInstance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                var inst = def?.GetValue(null);
                var user = inst?.GetType().GetProperty("CurrentUser")?.GetValue(inst);
                var auth = user?.GetType().GetProperty("Authentication")?.GetValue(user);
                var tok = auth?.GetType().GetProperty("IdToken")?.GetValue(auth) as string;
                if (!string.IsNullOrEmpty(tok)) { Debug.Log("AUTH_OK google_provider=GoogleSignIn"); return tok; }
            }
            catch (Exception e) { Debug.Log("AUTH_FAIL google_signin :: " + e.GetType().Name); }
        }

        var fb = FindType("Firebase.Auth.FirebaseAuth");
        if (fb != null)
        {
            try
            {
                var inst = fb.GetProperty("DefaultInstance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null);
                var user = inst?.GetType().GetProperty("CurrentUser")?.GetValue(inst);
                if (user != null)
                {
                    var taskObj = user.GetType().GetMethod("TokenAsync", new[] { typeof(bool) })?.Invoke(user, new object[] { false }) as Task<object>;
                    if (taskObj != null) Debug.Log("AUTH_WAIT firebase_token_async :: توكن Firebase بيتجاب لازماً بالـawait");
                }
                Debug.Log("AUTH_SKIP firebase :: SDK موجود بس سحب التوكن محتاج مسار async");
            }
            catch (Exception e) { Debug.Log("AUTH_FAIL firebase :: " + e.GetType().Name); }
        }

        return null;
    }

    static Type FindType(string full)
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = null;
            try { t = a.GetType(full); } catch { }
            if (t != null) return t;
        }
        return null;
    }
}
