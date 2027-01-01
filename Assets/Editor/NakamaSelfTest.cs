// NakamaSelfTest.cs — اتصال حقيقي بالسيرفر وقت البناء، وسطر إثبات في اللوج.
// بيستخدم نفس SDK ونفس الأصل اللي اللعبة بتستخدمه. ممنوع يكسر البناء: أي فشل بيتسجل ومش بيوقف.
//
// سطور التحقق: GATE_NAKAMA_CI ok=1 · GATE_NAKAMA_CI ok=0

using System;
using System.Threading.Tasks;
using Nakama;
using Awlamy.Net;
using UnityEditor;
using UnityEngine;

public static class NakamaSelfTest
{
    [MenuItem("Awlamy/فحص اتصال ناكاما")]
    public static void RunFromMenu() { Run(); }

    public static void Run()
    {
        try
        {
            var cfg = AssetDatabase.LoadAssetAtPath<NakamaConfig>("Assets/_Project/Resources/NakamaConfig.asset");
            if (cfg == null) { Debug.Log("GATE_NAKAMA_CI ok=0 reason=config_missing"); return; }

            var key = cfg.ResolveServerKey();
            if (string.IsNullOrEmpty(key)) { Debug.Log("GATE_NAKAMA_CI ok=0 reason=server_key_missing"); return; }

            Debug.Log($"GATE_NAKAMA_CI try scheme={cfg.scheme} host={cfg.host} port={cfg.port}");

            var task = Task.Run(async () =>
            {
                var client = new Client(cfg.scheme, cfg.host, cfg.port, key);
                var deviceId = "awlamy-ci-" + Environment.MachineName.ToLowerInvariant();
                var session = await client.AuthenticateDeviceAsync(deviceId, create: true);
                var socket = client.NewSocket();
                await socket.ConnectAsync(session, true);
                bool connected = socket.IsConnected;
                await socket.CloseAsync();
                return Tuple.Create(session.UserId, connected);
            });

            if (!task.Wait(TimeSpan.FromSeconds(45)))
            {
                Debug.Log("GATE_NAKAMA_CI ok=0 reason=timeout_45s");
                return;
            }
            var r = task.Result;
            Debug.Log($"GATE_NAKAMA_CI ok=1 user={r.Item1} socket={r.Item2} host={cfg.host} port={cfg.port}");
        }
        catch (Exception e)
        {
            var inner = e is AggregateException ae && ae.InnerException != null ? ae.InnerException : e;
            Debug.Log($"GATE_NAKAMA_CI ok=0 reason={inner.GetType().Name} msg={inner.Message}");
        }
    }
}
