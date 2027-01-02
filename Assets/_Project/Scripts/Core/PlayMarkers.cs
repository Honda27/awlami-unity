// PlayMarkers.cs — علامات اللعب اللي اختبار الجهاز بيقراها من logcat.
// 2027-01-02 (أمر المالك): لقطة مش سودة + عدد فريمات مش دليل إن اللعبة بتلعب.
// التلاتة دول هما الدليل: AWLAMI_BOOT_OK · AWLAMI_PLAYER_OK · AWLAMI_NET_OK/AWLAMI_NET_SKIP.
using System.Collections;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Awlamy.Core
{
    public class PlayMarkers : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Ensure();
        }

        // 2027-01-02 (أمر المالك): مستدعي صريح من نقطة الإقلاع AwlamyBoot.
        // الـattribute لوحده مش مستدعي في الكود، فبوابة «ملف من غير مستدعي» كانت بتحسبه يتيم.
        public static void Ensure()
        {
            if (FindFirstObjectByType<PlayMarkers>() != null) return;
            var go = new GameObject("PlayMarkers");
            DontDestroyOnLoad(go);
            go.AddComponent<PlayMarkers>();
        }

        // 2027-01-02 — اتقسمت ٣ دوال لأن البوابة cs_long_functions بتحسب أي دالة > ٥٠ سطر.
        IEnumerator Start()
        {
            yield return new WaitForEndOfFrame();
<<<<<<< HEAD
            Mark.Line("AWLAMI_BOOT_OK scene=" + SceneManager.GetActiveScene().name);
=======
            Mark.I("AWLAMI_BOOT_OK scene=" + SceneManager.GetActiveScene().name);
>>>>>>> feat/ui-rule-landscape
            yield return PlayerMarker();
            yield return PerfAndNet();
        }

        // اللاعب لازم يتحرك أكتر من متر — مش مجرد إنه موجود.
        IEnumerator PlayerMarker()
        {
            Vector3 start = Vector3.zero;
            bool haveStart = false;
            float t = 0f;
            while (t < 60f)
            {
                var p = NetworkClient.localPlayer;
                if (p != null)
                {
                    if (!haveStart) { start = p.transform.position; haveStart = true; }
                    else
                    {
                        float d = Vector3.Distance(start, p.transform.position);
<<<<<<< HEAD
                        if (d > 1f) { Mark.Line("AWLAMI_PLAYER_OK moved=" + d.ToString("F2")); break; }
=======
                        if (d > 1f) { Mark.I("AWLAMI_PLAYER_OK moved=" + d.ToString("F2")); break; }
>>>>>>> feat/ui-rule-landscape
                    }
                }
                t += Time.deltaTime;
                yield return null;
            }

        }

        // بوابة الأداء (٨) بتقرا السطر ده من logcat.
        IEnumerator PerfAndNet()
        {
            float perfT = 0f;
            int frames = 0;
            float fpsT = 0f;
            // 2027-01-02: فحص الشبكة كان مكتوب بعد حلقة لا نهائية، فكان مستحيل يطبع
            // AWLAMI_NET_OK أو AWLAMI_NET_SKIP. الحلقة دي بتفحصه جواها.
            float netT = 0f;
            bool netDone = false;
            while (true)
            {
                if (!netDone)
                {
                    netT += Time.unscaledDeltaTime;
<<<<<<< HEAD
                    if (NetworkClient.isConnected) { Mark.Line("AWLAMI_NET_OK"); netDone = true; }
                    else if (netT > 20f) { Mark.Line("AWLAMI_NET_SKIP offline"); netDone = true; }
=======
                    if (NetworkClient.isConnected) { Mark.I("AWLAMI_NET_OK"); netDone = true; }
                    else if (netT > 20f) { Mark.I("AWLAMI_NET_SKIP offline"); netDone = true; }
>>>>>>> feat/ui-rule-landscape
                }
                frames++;
                fpsT += Time.unscaledDeltaTime;
                perfT += Time.unscaledDeltaTime;
                if (perfT >= 5f)
                {
                    float fps = fpsT > 0f ? frames / fpsT : 0f;
                    long mem = System.GC.GetTotalMemory(false) / (1024 * 1024);
<<<<<<< HEAD
                    Mark.Line("PERF fps=" + fps.ToString("F1") + " mem=" + mem + "MB scene=" + SceneManager.GetActiveScene().name);
=======
                    Mark.I("PERF fps=" + fps.ToString("F1") + " mem=" + mem + "MB scene=" + SceneManager.GetActiveScene().name);
>>>>>>> feat/ui-rule-landscape
                    perfT = 0f; frames = 0; fpsT = 0f;
                }
                yield return null;
            }

            float n = 0f;
            while (n < 20f)
            {
<<<<<<< HEAD
                if (NetworkClient.isConnected) { Mark.Line("AWLAMI_NET_OK"); yield break; }
                n += Time.deltaTime;
                yield return null;
            }
            Mark.Line("AWLAMI_NET_SKIP offline");
=======
                if (NetworkClient.isConnected) { Mark.I("AWLAMI_NET_OK"); yield break; }
                n += Time.deltaTime;
                yield return null;
            }
            Mark.I("AWLAMI_NET_SKIP offline");
>>>>>>> feat/ui-rule-landscape
        }
    }
}
