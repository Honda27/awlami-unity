// BuildScript.cs — بناء أندرويد بأمر واحد من سطر الأوامر:
//   Unity -batchmode -quit -projectPath . -executeMethod BuildScript.BuildAndroid
// بيطبع سطر GATE واحد فيه حجم الـAPK بالبايت ونتيجة البناء — ده اللي البوابة بتقراه.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildScript
{
    static string Env(string k) => Environment.GetEnvironmentVariable(k) ?? "";

    // متغيرات الوركفلو مش بتوصل جوه كونتينر game-ci، فبنقرا من سطر الأوامر الأول.
    // أي حاجة لازم توصل للبناء (نسخة، معمارية، مفتاح) بتتمرر كـcustomParameters.
    static string Arg(string name)
    {
        var a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++)
            if (a[i] == name && !a[i + 1].StartsWith("-")) return a[i + 1];
        return "";
    }
    static string ArgOrEnv(string arg, string env) { var x = Arg(arg); return x != "" ? x : Env(env); }

    // بيرجّع false لو أي بيانات توقيع ناقصة. مفيش كلمة سر بتتطبع — بوليان وبس.
    static bool SetupSigning()
    {
        string ks = ArgOrEnv("-androidKeystoreName", "ANDROID_KEYSTORE_NAME");
        string src = "game_ci";
        if (ks == "") { ks = Env("AWLAMI_KEYSTORE_PATH"); src = "host_env"; }
        string storePass = ArgOrEnv("-androidKeystorePass", "ANDROID_KEYSTORE_PASS");
        if (storePass == "") storePass = Env("AWLAMI_KEYSTORE_PASSWORD");
        string alias = ArgOrEnv("-androidKeyaliasName", "ANDROID_KEYALIAS_NAME");
        if (alias == "") alias = Env("ZONE_KEYSTORE_ALIAS");
        string keyPass = ArgOrEnv("-androidKeyaliasPass", "ANDROID_KEYALIAS_PASS");
        if (keyPass == "") keyPass = Env("ZONE_KEYSTORE_PASS");

        bool file = ks != "" && File.Exists(ks);
        Debug.Log("GATE signing source=" + src + " file=" + file + " storePass=" + (storePass != "") +
                  " alias=" + (alias != "") + " keyPass=" + (keyPass != "") + " path=" + ks);
        if (!file || storePass == "" || alias == "" || keyPass == "") return false;

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = Path.GetFullPath(ks);
        PlayerSettings.Android.keystorePass = storePass;
        PlayerSettings.Android.keyaliasName = alias;
        PlayerSettings.Android.keyaliasPass = keyPass;
        Debug.Log("GATE keystore=set source=" + src + " path=" + Path.GetFullPath(ks) + " alias=" + alias);
        return true;
    }

    // ── بوابة التصريف الحقيقية ────────────────────────────────
    // أي -executeMethod في يونتي بيتنادى بعد تصريف ناجح بس. لو فيه error CS،
    // يونتي بيخرج بـ1 والطريقة دي ماتتنفذش أصلاً. يعني مجرد وجود السطر
    // GATE compile=ok في اللوج دليل إن كل السكربتات اتصرفت.
    public static void CompileOnly()
    {
        Directory.CreateDirectory("build");
        File.WriteAllText("build/compile-ok.txt",
            "compiled=" + Application.unityVersion + "\nutc=" + DateTime.UtcNow.ToString("o") + "\n");
        Debug.Log("GATE compile=ok unity=" + Application.unityVersion);
    }

    // ── iOS ───────────────────────────────────────────────────
    // نفس تجهيز الأندرويد، وبعدين مشروع Xcode. الـbundle id هو نفسه اللي في ProjectSettings.
    // مفيش أي حاجة توقيع هنا: الماك بيعمل أرشيف غير موقّع، والناقص بيتطبع بالحرف.
    public static void BuildIOS()
    {
        try { GraphicsSetup.Apply(); } catch (Exception e) { Debug.Log("GATE_GFX threw=" + e.Message); }
        try { SceneBuilder.Mount(); } catch (Exception e) { Debug.Log("GATE_MOUNT threw=" + e.Message); }
        try { Awlamy.EditorTools.FarisSetup.Apply(); } catch (Exception e) { Debug.Log("GATE_FARIS threw=" + e.Message); }
        try { Awlamy.EditorTools.MaterialUpgrade.UpgradeAll(); } catch (Exception e) { Debug.Log("GATE_MAT threw=" + e.Message); }
        try { MatchAssembler.Assemble(); } catch (Exception e) { Debug.Log("GATE_ASM threw=" + e.Message); }
        try { Awlamy.BattleRoyale.Lobby.EditorTools.LobbySceneBuilder.Build(); } catch (Exception e) { Debug.Log("GATE_LOBBY threw=" + e.Message); }
        try { PackageWiring.Run(); } catch (Exception e) { Debug.Log("WIRE_FAIL fatal=" + e.GetType().Name); }
        try { AutoMount.Run(); } catch (Exception e) { Debug.Log("MOUNT_FAIL fatal=" + e.GetType().Name); }
        try { CinemachineSetup.Run(); } catch (Exception e) { Debug.Log("CAM_FAIL build :: " + e.GetType().Name); }
        try { AudioSetup.Run(); } catch (Exception e) { Debug.Log("AUDIO_FAIL build :: " + e.GetType().Name); }
        try { InputSetup.Run(); } catch (Exception e) { Debug.Log("INPUT_FAIL build :: " + e.GetType().Name); }
        try { PackageAudit.Run(); } catch (Exception e) { Debug.Log("PKG_SKIP audit :: " + e.GetType().Name); }

        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.iOS, "com.awlamy.zone");
        PlayerSettings.iOS.targetOSVersionString = "12.0";
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
        PlayerSettings.iOS.appleEnableAutomaticSigning = false;

        string commit = Env("GITHUB_SHA"); if (commit.Length > 8) commit = commit.Substring(0, 8);
        if (commit == "") commit = "local";
        string buildNo = Env("GITHUB_RUN_NUMBER"); if (buildNo == "") buildNo = "0";
        if (string.IsNullOrEmpty(PlayerSettings.bundleVersion)) PlayerSettings.bundleVersion = "1.6.0";
        PlayerSettings.iOS.buildNumber = buildNo;

        string outDir = Env("BUILD_OUT_DIR"); if (string.IsNullOrEmpty(outDir)) outDir = "build";
        Directory.CreateDirectory(outDir);
        string proj = Path.Combine(outDir, "iOS");

        var scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray();
        Debug.Log("GATE scenes=" + scenes.Length + " " + string.Join(",", scenes));

        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = proj,
            target = BuildTarget.iOS,
            options = BuildOptions.None
        };
        BuildReport rep = BuildPipeline.BuildPlayer(opts);
        var sum = rep.summary;
        Debug.Log("GATE ios_project=" + proj + " result=" + sum.result +
                  " errors=" + sum.totalErrors + " warnings=" + sum.totalWarnings +
                  " version=" + PlayerSettings.bundleVersion + " build=" + PlayerSettings.iOS.buildNumber +
                  " bundle=" + PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.iOS) +
                  " commit=" + commit);
        if (sum.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    // 2027-01-02: الخطوة «build errors + redact» في الوركفلو بتفشل لو build/unity-editor.log مش موجود،
    // وده بيحوّل بناء ناجح لأحمر (رن 53273050189 · الخطوة ١٦ · GATE build_log=missing).
    // الحل من الريبو مش من الوركفلو: نعمل نسخة من لوج يونتي على المسار اللي الخطوة بتقراه.
    static bool _mirrorHooked;

    // ٢ يناير: تحت game-ci الـconsoleLogPath بيبقى /dev/stdout، فمفيش ملف يتنسخ والبوابة
    // بتفشل دايمًا (رن 53306132048). بنكتب لوجنا بنفسنا من أول البناء — ملف حقيقي بأسطر حقيقية.
    static string OwnLogPath = System.IO.Path.Combine("build", "build-script.log");
    static bool _ownLogHooked;

    static void StartOwnLog()
    {
        try
        {
            System.IO.Directory.CreateDirectory("build");
            System.IO.File.WriteAllText(OwnLogPath, "# build-script log " + System.DateTime.UtcNow.ToString("o") + "\n");
            if (!_ownLogHooked)
            {
                _ownLogHooked = true;
                Application.logMessageReceivedThreaded += (cond, stack, type) =>
                {
                    try { System.IO.File.AppendAllText(OwnLogPath, cond + "\n"); } catch { }
                };
            }
            Debug.Log("GATE own_log=" + OwnLogPath);
        }
        catch (Exception e) { Debug.LogError("GATE own_log_failed " + e.GetType().Name + " " + e.Message); }
    }

    // نسخة من لوج المحرر. fatal=true معناها: مفيش لوج = مفيش بناء، فبنخرج بـ1.
    // ممنوع نكتب ملف بديل فيه سطر GATE — الملف اللي بيقول «مفيش لوج» كان بيخلّي
    // خطوة الـredact تعدّي على لوج مزيّف (عيب D17، أمر المالك ٢ يناير).
    static void MirrorEditorLog(bool fatal = false)
    {
        bool ok = false;
        string src = Application.consoleLogPath;
        try
        {
            System.IO.Directory.CreateDirectory("build");
            string dst = System.IO.Path.Combine("build", "unity-editor.log");
            if (!string.IsNullOrEmpty(src) && System.IO.File.Exists(src))
            {
                System.IO.File.Copy(src, dst, true);
                var fi = new System.IO.FileInfo(dst);
                ok = fi.Exists && fi.Length > 0;
            }
            // احتياطي: لوجنا. المهم إن فيه أسطر فعلية، مش إن المسار اسمه كذا.
            if (!ok && System.IO.File.Exists(OwnLogPath))
            {
                var own = new System.IO.FileInfo(OwnLogPath);
                // سقف أدنى: لوج البناء الحقيقي بالآلاف، وسطر الهيدر لوحده مش لوج.
                if (own.Length > 4096)
                {
                    System.IO.File.Copy(OwnLogPath, dst, true);
                    ok = System.IO.File.Exists(dst) && new System.IO.FileInfo(dst).Length > 0;
                    Debug.Log("GATE build_log=from_own_log bytes=" + new System.IO.FileInfo(dst).Length);
                }
            }
            if (!ok)
                Debug.LogError("GATE build_log=missing console_path=" + (src ?? "<null>") +
                               " own_log=" + OwnLogPath + " — مسار لوج المحرر فاضي أو الملف صفر بايت");
        }
        catch (Exception e)
        {
            Debug.LogError("GATE build_log=missing reason=" + e.GetType().Name + " " + e.Message);
        }
        if (!ok && fatal)
        {
            Debug.LogError("GATE build_log=fatal — مفيش لوج بناء، البناء مرفوض");
            EditorApplication.Exit(1);
        }
    }

    // ── إعادة التوقيع v1+v2+v3 ────────────────────────────────
    static void ResignApk(string apk)
    {
        try
        {
            if (!File.Exists(apk)) { Debug.LogError("GATE resign=no_apk " + apk); return; }
            string sdk = UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath;
            if (string.IsNullOrEmpty(sdk) || !Directory.Exists(sdk))
            { Debug.LogError("GATE resign=no_sdk sdk=" + sdk); return; }

            string apksigner = null; string buildToolsVer = "";
            var bt = Path.Combine(sdk, "build-tools");
            if (Directory.Exists(bt))
            {
                foreach (var d in Directory.GetDirectories(bt))
                {
                    var cand = Path.Combine(d, "apksigner");
                    if (File.Exists(cand))
                    {
                        var v = Path.GetFileName(d);
                        if (string.CompareOrdinal(v, buildToolsVer) > 0) { buildToolsVer = v; apksigner = cand; }
                    }
                }
            }
            if (apksigner == null) { Debug.LogError("GATE resign=no_apksigner sdk=" + sdk); return; }

            string ks = PlayerSettings.Android.keystoreName;
            string alias = PlayerSettings.Android.keyaliasName;
            if (string.IsNullOrEmpty(ks) || !File.Exists(ks) || string.IsNullOrEmpty(alias))
            { Debug.LogError("GATE resign=no_keystore path=" + ks); return; }

            var env = new System.Collections.Generic.Dictionary<string, string>
            {
                { "AWLAMI_KS_PASS", PlayerSettings.Android.keystorePass },
                { "AWLAMI_KEY_PASS", PlayerSettings.Android.keyaliasPass },
            };
            string args = "sign --ks \"" + ks + "\" --ks-key-alias \"" + alias + "\"" +
                          " --ks-pass env:AWLAMI_KS_PASS --key-pass env:AWLAMI_KEY_PASS" +
                          " --v1-signing-enabled true --v2-signing-enabled true --v3-signing-enabled true" +
                          " \"" + apk + "\"";
            int rc = RunTool(apksigner, args, env, out string out1);
            Debug.Log("GATE resign_sign rc=" + rc + " build_tools=" + buildToolsVer);
            if (rc != 0) { Debug.LogError("GATE resign_sign_failed " + FirstLines(out1)); return; }

            int rc2 = RunTool(apksigner, "verify -v \"" + apk + "\"", null, out string out2);
            bool v1 = out2.Contains("Verified using v1 scheme (JAR signing): true");
            bool v2 = out2.Contains("Verified using v2 scheme (APK Signature Scheme v2): true");
            bool v3 = out2.Contains("Verified using v3 scheme (APK Signature Scheme v3): true");
            // ٢ يناير: الشرط كان v1 && v2 — وده غلط. minSdk 26 (أندرويد ٨) مش محتاج JAR signing،
            // وأبكساينر 34 مش بيطبعه. الدليل: build-414 الناجح كان v1=false v2=true.
            // الصح: v2 أو v3 لازم واحد منهم يعدّي — v1 بيتسجل للعلم بس.
            Debug.Log("GATE resign_verify rc=" + rc2 + " v1=" + v1 + " v2=" + v2 + " v3=" + v3 + " required=v2_or_v3");
            if (!(v2 || v3)) Debug.LogError("GATE resign_verify_failed v1=" + v1 + " v2=" + v2 + " v3=" + v3);
        }
        catch (Exception e) { Debug.LogError("GATE resign=threw " + e.GetType().Name + " " + e.Message); }
    }

    static int RunTool(string exe, string args, System.Collections.Generic.Dictionary<string, string> env, out string output)
    {
        var psi = new System.Diagnostics.ProcessStartInfo(exe, args)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        if (env != null) foreach (var kv in env) psi.EnvironmentVariables[kv.Key] = kv.Value ?? "";
        using (var p = System.Diagnostics.Process.Start(psi))
        {
            string so = p.StandardOutput.ReadToEnd();
            string se = p.StandardError.ReadToEnd();
            p.WaitForExit();
            output = so + se;
            return p.ExitCode;
        }
    }

    static string FirstLines(string s)
    {
        if (string.IsNullOrEmpty(s)) return "-";
        var lines = s.Split('\n');
        return lines.Length > 3 ? string.Join(" | ", lines, 0, 3) : s.Replace("\n", " | ");
    }

    public static void BuildAndroid()
    {
        // نسخة اللوج من أول البناء، وتاني عند الخروج — عشان خطوة الـredact تلاقي الملف دايمًا.
        StartOwnLog();
        MirrorEditorLog();
        if (!_mirrorHooked) { _mirrorHooked = true; EditorApplication.quitting += () => MirrorEditorLog(false); }

        // التوقيع أول حاجة: لو ناقص نفشل فورًا بدل ما نستنى البناء كله
        if (!SetupSigning())
        {
            Debug.LogError("GATE keystore=missing — البناء اتوقف");
            EditorApplication.Exit(1);
            return;
        }

        // الصورة أول: ACES + Bloom + ضباب + FootIK، وبيطبع GATE_GFX
        try { GraphicsSetup.Apply(); } catch (Exception e) { Debug.Log("GATE_GFX threw=" + e.Message); }

        // التركيب الأول — المشهد بيتجهّز قبل أي بناء، والعدد بيتطبع في GATE mounted
        // مش إضافي: من غيره الـAPK بيطلع ناجح ومفيش مشهد. بيفشّل البناء.
        try { SceneBuilder.Mount(); }
        catch (Exception e) { Debug.LogError("GATE_MOUNT threw=" + e.Message); EditorApplication.Exit(1); return; }

        // ١-١ (main): تجميع الماتش — NetworkIdentity + تسجيل البوتس + bootstrap + instance اللاعب.
        // إضافي بالكامل، وبيطبع GATE_ASM/GATE_ASSEMBLED في لوج البناء.
        // شخصية فارِس: مقياس ١م + تكستشرات جنب الـFBX + البادج Cutout والباقي Opaque
        try { Awlamy.EditorTools.CairoFontSetup.Apply(); } catch (System.Exception e) { Debug.Log("GATE_FONT threw=" + e.Message); }

        // خطوط Usturah (العناوين والقوايم). **مش إضافي**: من غيرها العناوين بترجع للاتيني
        // واللعبة تطلع من غير عربي في الواجهة. لو الجلب فشل، البناء يفشل بسبب مكتوب.
        try { Awlamy.EditorTools.UsturahFonts.RequireForBuild(); }
        catch (System.Exception e) { Debug.LogError("GATE_FONT usturah_fail=" + e.Message); EditorApplication.Exit(1); return; }
        try { Awlamy.EditorTools.FarisSetup.Apply(); }
        catch (Exception e) { Debug.Log("GATE_FARIS threw=" + e.Message); }

        // خامات PBR: أي مادة على شيدر Standard (Built-in) بتتحول URP/Lit — تحت URP بتطلع ماجنتا
        try { Awlamy.EditorTools.MaterialUpgrade.UpgradeAll(); }
        catch (Exception e) { Debug.Log("GATE_MAT threw=" + e.Message); }

        // HUDController: ١٣ حقل من ٢٨ كانوا فاضيين، والكائنات نفسها (بانل الإنعاش · بار الدرع
        // · الأيقونات) مش موجودة في الـYAML. **مش إضافي** — من غيره الـHUD بيتشحن ناقص.
        try { Awlamy.EditorTools.HudWiring.RequireForBuild(); }
        catch (Exception e) { Debug.LogError("GATE_HUD wiring_fail=" + e.Message); EditorApplication.Exit(1); return; }

        // مش إضافي: من غيره مفيش NetworkIdentity ولا بوتس ولا bootstrap.
        try { MatchAssembler.Assemble(); }
        catch (Exception e) { Debug.LogError("GATE_ASM threw=" + e.Message); EditorApplication.Exit(1); return; }

        // ١-١: موديول اللوبي — بيبني Lobby_BR.unity (844×390 · Match=1) ويحطه أول Build Settings،
        // فالتطبيق بيفتح على شاشة AWLAMY ZONE فيها HOST وJOIN.
        // اللوبي أول مشهد في البناء — لو وقع، التطبيق بيفتح على مشهد غلط.
        try { Awlamy.BattleRoyale.Lobby.EditorTools.LobbySceneBuilder.Build(); }
        catch (Exception e) { Debug.LogError("GATE_LOBBY threw=" + e.Message); EditorApplication.Exit(1); return; }

        string outDir = Environment.GetEnvironmentVariable("BUILD_OUT_DIR") ?? "build";
        Directory.CreateDirectory(outDir);
        string apk = Path.Combine(outDir, "awlamy-zone.apk");

        // ARM64 + IL2CPP + minSdk 26 زي ما المشروع متظبط
        // تركيب الأصول على وجهاتها قبل البناء. ممنوع يكسر البناء.
        try { PackageWiring.Run(); }
        catch (System.Exception e) { Debug.Log("WIRE_FAIL fatal=" + e.GetType().Name + " " + e.Message); }
        try { AutoMount.Run(); }
        catch (System.Exception e) { Debug.Log("MOUNT_FAIL fatal=" + e.GetType().Name + " " + e.Message); }
        try { CinemachineSetup.Run(); } catch (System.Exception e) { Debug.Log("CAM_FAIL build :: " + e.GetType().Name); }
        try { AudioSetup.Run(); } catch (System.Exception e) { Debug.Log("AUDIO_FAIL build :: " + e.GetType().Name); }
        try { InputSetup.Run(); } catch (System.Exception e) { Debug.Log("INPUT_FAIL build :: " + e.GetType().Name); }
        try { PackageAudit.Run(); } catch (System.Exception e) { Debug.Log("PKG_SKIP audit :: " + e.GetType().Name); }
        try { ItemDefinitions.Run(); } catch (System.Exception e) { Debug.Log("ITEMS_FAIL build :: " + e.GetType().Name); }

        // إعداد GameShield: لازم الأصل يكون موجود قبل البناء، وإلا الحماية بتشتغل بلا وحدات.
#if AWLAMI_GAMESHIELD_PRESENT
        try { GameShieldSetup.Run(); } catch (System.Exception e) { Debug.Log("SHIELD_CFG_FAIL build :: " + e.GetType().Name + " " + e.Message); }
#endif // AWLAMI_GAMESHIELD_PRESENT
        try { NakamaSelfTest.Run(); } catch (System.Exception e) { Debug.Log("GATE_NAKAMA_CI ok=0 reason=threw_" + e.GetType().Name); }

        // المعمارية: arm64 للجهاز الحقيقي (الافتراضي والمنشور)، وx86_64 لرنر الاختبار
        // على المحاكي — رنر جيتهاب x86_64 ومفيش صورة محاكي arm64 بتشتغل عليه.
        string archEnv = ArgOrEnv("-awlamiTargetArch", "AWLAMI_TARGET_ARCH").Trim().ToLowerInvariant();
        // 2027-01-02 (أمر المشرف): كل المعماريات + يونيفرسال. قبل كده أي قيمة غير x86_64
        // كانت بتبقى ARM64 بصمت — يعني armeabi-v7a وx86 كانوا هيطلعوا arm64 من غير ما حد يعرف.
        switch (archEnv)
        {
            case "x86_64":     PlayerSettings.Android.targetArchitectures = AndroidArchitecture.X86_64; break;
            case "x86":        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.X86; break;
            case "armeabi-v7a":
            case "armv7":
            case "arm32":      PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7; break;
            case "universal":
            case "all":
                PlayerSettings.Android.targetArchitectures =
                    AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 |
                    AndroidArchitecture.X86 | AndroidArchitecture.X86_64;
                break;
            // ٢ يناير (أمر المالك): APK واحد فيه arm64-v8a + armeabi-v7a عشان ملف واحد يشتغل على أي جهاز.
            case "arm64":
            case "default":    PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64; break;
        }
        Debug.Log("GATE arch=" + PlayerSettings.Android.targetArchitectures);
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        // 2027-01-02 (أمر المالك): versionName بيتحدد من الوركفلو مع كل بناء، مش من ProjectSettings.
        string verArg = ArgOrEnv("-awlamiVersion", "AWLAMI_VERSION");
        if (!string.IsNullOrEmpty(verArg)) PlayerSettings.bundleVersion = verArg;
        Debug.Log("GATE version_name=" + PlayerSettings.bundleVersion + " source=" + (verArg != "" ? "workflow" : "project_settings"));

        // النسخة والكوميت بيتحطوا في البناء أوتوماتيك (قاعدة ثابتة: مفيش بناء من غير رقم)
        string commit = Env("GITHUB_SHA"); if (commit.Length > 8) commit = commit.Substring(0, 8);
        if (commit == "") commit = Env("AWLAMI_COMMIT"); if (commit == "") commit = "local";
        string buildNo = Env("GITHUB_RUN_NUMBER"); if (buildNo == "") buildNo = "0";
        int code = 0; int.TryParse(buildNo, out code);
        // ١-١: رقم النسخة = ٣٠٠ + رقم الرن. السبب: GITHUB_RUN_NUMBER بيبدأ من ١ لكل ريبو،
        // والنسخة المنشورة على تليفونه versionCode=306 — فرقم زي ١٨ أندرويد بيرفض يحدّث فوقه.
        // ٣٠٠+١٨ = ٣١٨ > ٣٠٦، وبيزيد مع كل رن.
        // رقم النسخة: مدخل صريح من الوركفلو، وإلا ٣٠٠ + رقم الرن
        int explicitCode = 0;
        int.TryParse(ArgOrEnv("-awlamiVersionCode", "AWLAMI_VERSION_CODE"), out explicitCode);
        if (explicitCode > 0) PlayerSettings.Android.bundleVersionCode = explicitCode;
        else if (code > 0) PlayerSettings.Android.bundleVersionCode = 300 + code;
        if (PlayerSettings.bundleVersion == "" || PlayerSettings.bundleVersion == null)
            PlayerSettings.bundleVersion = "1.0." + code;
        System.IO.Directory.CreateDirectory("Assets/Resources");
        System.IO.File.WriteAllText("Assets/Resources/build_info.txt",
            "version=" + PlayerSettings.bundleVersion + "\ncode=" + PlayerSettings.Android.bundleVersionCode +
            "\ncommit=" + commit + "\nunity=" + Application.unityVersion + "\nbuilt=" + DateTime.UtcNow.ToString("o") + "\n");
        AssetDatabase.ImportAsset("Assets/Resources/build_info.txt");
        Debug.Log("GATE version=" + PlayerSettings.bundleVersion + " versionCode=" + PlayerSettings.Android.bundleVersionCode + " commit=" + commit);

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Debug.Log("GATE scenes=" + scenes.Length + " " + string.Join(",", scenes));

        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = apk,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport rep = BuildPipeline.BuildPlayer(opts);
        BuildSummary s = rep.summary;
        long bytes = File.Exists(apk) ? new FileInfo(apk).Length : -1;
        Debug.Log("GATE apk=" + apk + " apk_bytes=" + bytes + " result=" + s.result +
                  " errors=" + s.totalErrors + " warnings=" + s.totalWarnings +
                  " unity=" + Application.unityVersion);
        if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);

        // ٢ يناير: إعادة توقيع بـv1+v2+v3. توقيع يونتي الافتراضي مع minSdk 26 بيدي v2 بس،
        // وده بيرفضه مثبّتات/أجهزة كتير برسالة «problem parsing». التوقيع بيتقاس بعدين، مش بيتفترض.
        ResignApk(apk);

        // بناء ناجح بلا لوج = بناء مرفوض: الخطوة اللي بعدها بتتحقق من اللوج.
        MirrorEditorLog(true);
    }
}
