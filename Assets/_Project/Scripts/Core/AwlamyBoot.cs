// PATH: Assets/_Project/Scripts/Core/AwlamyBoot.cs
// 2027-01-02: نقطة إقلاع واحدة. الملفات اللي كانت موجودة ومحدش بينداها بقت بتتنادى من هنا.
// القاعدة: أي ملف جديد مايتحسبش مقفول غير لما يبقى له مستدعي — وده مكان المستدعي لو مفيش مكان تاني.

using System.Collections;
using Awlamy.Net;
using Awlamy.Player;
using Awlamy.BattleRoyale.DeathBox;
using Mirror;
using UnityEngine;

namespace Awlamy.Core
{
    public sealed class AwlamyBoot : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (FindObjectOfType<AwlamyBoot>() != null) return;
            var go = new GameObject("AwlamyBoot");
            go.AddComponent<AwlamyBoot>();
            DontDestroyOnLoad(go);
        }

        void Awake()
        {
            // ١. التحليلات — الجلسة بتبدأ مرة واحدة عند الإقلاع
            AnalyticsService.SessionStart();
            Debug.Log("BOOT analytics session_start build=" + Application.version);

            // ٢. فحص التحديث — بيتنادى مرة واحدة، ولما الاتصال يبقى جاهز
            StartCoroutine(UpdateGateRoutine());

            // ٤. صندوق الموت — لازم instance على السيرفر، ومحدش كان بيعمله
            StartCoroutine(DeathBoxRoutine());
        }

        void Start()
        {
            // ٣. ضبط الحركة — الحركة بتتقاس على اللي في المشهد، فلازم بعد ما المشهد يجهز
            MovementTuning.ApplyToAll();
            Debug.Log("BOOT movement_tuning applied=1");
        }

        IEnumerator DeathBoxRoutine()
        {
            // الصندوق بيشتغل على السيرفر بس. بنستنى الـserver يبدأ.
            float waited = 0f;
            while (waited < 60f)
            {
                if (NetworkServer.active) break;
                waited += 1f;
                yield return new WaitForSeconds(1f);
            }

            if (!NetworkServer.active) { Debug.Log("BOOT deathbox SKIP :: مفيش سيرفر"); yield break; }
            if (DeathBoxSpawner.Instance != null) { Debug.Log("BOOT deathbox already=1"); yield break; }

            var go = new GameObject("DeathBoxSpawner");
            go.AddComponent<NetworkIdentity>();
            go.AddComponent<DeathBoxSpawner>();
            NetworkServer.Spawn(go);
            Debug.Log("BOOT deathbox spawned=1");
        }

        IEnumerator UpdateGateRoutine()
        {
            // بنستنى الـprovider يظهر في المشهد (بيتعمل في سين اللعب)
            float waited = 0f;
            NakamaLobbyProvider provider = null;
            while (waited < 30f)
            {
                provider = FindObjectOfType<NakamaLobbyProvider>();
                if (provider != null && provider.Client != null && provider.Session != null) break;
                waited += 1f;
                yield return new WaitForSeconds(1f);
            }

            if (provider == null || provider.Client == null || provider.Session == null)
            {
                Debug.Log("BOOT update_gate SKIP :: مفيش اتصال بعد ٣٠ ثانية");
                yield break;
            }

            var gate = GetComponent<AppUpdateGate>();
            if (gate == null) gate = gameObject.AddComponent<AppUpdateGate>();
            gate.Check(provider);
            Debug.Log("BOOT update_gate check=1");
        }
    }
}
