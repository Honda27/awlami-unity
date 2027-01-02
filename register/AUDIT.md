# سجل تدقيق اللعبة — awlami-unity

> **مكان الملف:** `register/AUDIT.md` في الريبو. سجل الباني في `register/DEFECT-REGISTER.md` بيفضل زي ما هو؛
> ده سجل **مستقل** بيتكتب من وكيل التدقيق، وكل بند فيه مربوط بأمر بينفّذ. الملفين بيتقارنوا كل دورة.

**المُدقّق:** وكيل تدقيق مستقل (مش الباني). **المرجع:** `Honda27/awlami-unity` @ `ac571346` (2027-01-01 22:17:20 +0200).
**القاعدة:** مفيش بند يتقفل غير بدليل أمر بينفّذ. مفيش رقم من غير الأمر اللي أنتجه.

---

## ٠) الحكم الكلي (دورة ١)

| السؤال | الجواب | الدليل |
|---|---|---|
| بيترجم؟ | **أحيانًا** — نجح ٥ مرات في `unity-compile-check` (آخرها 07:49 اليوم) وفشل بعدها | `GET /repos/Honda27/awlami-unity/actions/runs` |
| بيتبني APK؟ | **ولا مرة** | `unity-build-android`: **٠ نجاح** · ٣٢ فشل · ١٧ إلغاء (١٢٢ رن إجمالي) |
| بيشتغل؟ | **مفيش دليل واحد إنه اشتغل** | مفيش أي خطوة جهاز/محاكي في أي وركفلو |
| شكله إيه؟ | **محدش شافه** | مفيش سكرين شوت ولا فريم من أي رن |

---

## ١) البناء والتشغيل

| # | العيب | المكان | الدليل (الأمر) | الحالة |
|---|---|---|---|---|
| D1 | **الريبو ده عمره ما طلّع APK.** `unity-build-android`: ٠ نجاح / ٣٢ فشل / ١٧ إلغاء | `.github/workflows/unity-build.yml` | `GET /repos/Honda27/awlami-unity/actions/runs?per_page=100` (١٢٢ رن) | **مفتوح** |
| D2 | آخر كوميت `39aed15` فشل بناؤه (20:05:57Z → 20:16:35Z) | run `53192424107` | نفس الأمر | **مفتوح** — رن جديد لـ`ac57134` شغال |
| D3 | **مفيش تشغيل ولا فريم في أي وركفلو.** صفر ذكر لـ`emulator\|adb\|screencap\|logcat` | كل ملفات `.github/workflows/*.yml` | `grep -niE 'emulator\|adb \|screencap\|logcat' .github/workflows/*.yml` → ٥ نتايج كلها `git lfs install` | **مفتوح — الحاجز الأساسي** |
| D4 | **اللعبة اللي بتتباع مش من الريبو ده.** APK في المتجر من `awlami-zone` (Godot 4.4) | `Honda27/awlami-zone` release `vc306-d86c718-arm64` | `out.apk` ٧٣٤٬٤٣٥٬٩٢٢ بايت · sha256 `5bb5d4b4…` · نُشر 2026-12-31T23:16Z | **مفتوح — محتاج قرار** |
| D5 | بوابة الجهاز موجودة في الريبو التاني ومش موجودة هنا (نموذج جاهز للنقل) | `awlami-zone/.github/workflows/device.yml` | `reactivecircus/android-emulator-runner@v2` + `tools/device_gate.sh` (تركيب + لمس + سكرين شوت + فحص كراش/شاشة سودة/فريمات) | **مفتوح** |
| D6 | النسخة في المشروع `0.1.0` / code `1` بينما الباني بيكتب `1.6.0` / `300+رن` | `ProjectSettings/ProjectSettings.asset` vs `Assets/Editor/BuildScript.cs:145-167` | `grep -E 'bundleVersion\|AndroidBundleVersionCode' ProjectSettings/ProjectSettings.asset` | **مفتوح** |
| D7 | بوابة `gates.yml` بتسمح بفشل `u_quality.py` و`u_size.py` (ALLOWED) فمش بتوقف الدمج | `.github/workflows/gates.yml` | `grep -n 'ALLOWED=' .github/workflows/gates.yml` | **اتقفل جزئيًا (٢ يناير):** البوابتين بقوا PASS · الاستثناء بقى ملف `gate/allowed.txt` بتاريخ انتهاء وسبب (`ALLOWED`/`ALLOWED_EXPIRED`/`ALLOWED_STALE`) · سطر الـYAML باقي مخبوز لكنه غير فعّال — تغييره محتاج صلاحية workflow |

## ١-ب) قواعد مقيسة (٢ يناير ٢٠٢٧)

| القاعدة | الدليل | إزاي بتنفّذ |
|---|---|---|
| **الموبايل هنا بيتحكم بـ`targetFrameRate`، والـvsync مقفول عن قصد.** أي فحص لجودة العرض لازم يقرا **الكود**، مش `QualitySettings.asset` — الكود بيغيّر القيمة عند أول مشهد | `Assets/_Project/Scripts/Core/DeviceTier.cs:21-22` (`QualitySettings.vSyncCount = 0` · `targetFrameRate = 30/60`) · `Assets/_Project/Scripts/World/EnvironmentRig.cs:192` | `gate/u_quality.py` بقى يقيس `vSyncCount = 0` ووجود `targetFrameRate` من الملفين دول. الـasset بيتقاس فيه الظلال والكاسكيدز والـmsaa بس |
| **بوابة بتشترط نص العيب بالحرف = بوابة بتفشل على الإصلاح.** كل بوابة تتأكد من المعنى (رقم، سلوك، اتجاهين) مش من شكل السطر | `u_numbers.py:162-166` كانت بتشترط عرض المقبض ٢٤ بالظبط، فمقبض 396×24 (سليم) كان بيتقري صفر · `u_size` كان بيطبع 0.0% ويخبّي السبب · `u_quality` كان شرط الـvsync مقلوب | كل بوابة بتطبع الشرط اللي فشل بالاسم، و`--selftest` بيزرع العيب ويتوقع FAIL |

---

**حدّ لازم يتقال:** محاكي أندرويد x86_64 (اللي `awlami-zone` بيستخدمه) مش متاح لمشروع يونتي — يونتي مش بيطلّع x86_64. البديل: صورة **arm64** على المحاكي (بطيئة جدًا) أو جهاز حقيقي.

---

## ٢) الملفات (كل ملف في الريبو)

`python3 audit.py inventory` على شجرة git الكاملة (`GET /git/trees/main?recursive=1` → ٩٬٨٢٥ ملف، مش مُقتطَعة).

| المنطقة | ملفات | ميجا | ملفات C# |
|---|---|---|---|
| vendor (Photon/Mirror/TMP/StarterAssets/Vendor) | ٣٬٩٦٩ | ٢٣٨٫١ | ٦٩٩ |
| retired (`Vendor~/` — يونتي بيتجاهلها) | ٣٬٨٨٢ | ٢٠٫٠ | ٦٧٢ |
| **game** (`_Project` + `Awlamy` + `Game` + `Scripts`) | **٩٣٦** | **٣٨٫١** | **٢٤٣** |
| sdk (Firebase/PlayFab/Plugins/GoogleSignIn) | ٤٥٢ | ٢٤١٫٦ | ١٢٠ |
| archive (`Archive/`) | ٣٤٤ | ٠٫١ | ١ |
| game-tooling (`Assets/Editor`) | ٧١ | ٠٫٢ | ٢١ |
| باقي (بوابات/CI/توثيق/سيرفر) | ٤٨ | ٠٫٥ | ٠ |
| **الإجمالي** | **٩٬٨٢٥** | **٥٤٢٫٩** | **١٬٧٥٧** |

| # | العيب | الدليل | الحالة |
|---|---|---|---|
| D8 | **٩٩٤ ملف مش بيتحمّلوا من clone عادي** (LFS): ٣٢٠ png · ١٧٨ jpg · ٦٩ fbx · ١٣ wav. مفيش مشهد ولا بريفاب فيهم (يعني التحليل مش متأثر) | مقارنة شجرة git بالقرص: `os.path.exists` لكل blob | **مفتوح** |
| D9 | الـCI بيكمّل بعد فشل LFS (`failed_continue` ×٤) فبينجح بأصول بايتر | `grep -c failed_continue .github/workflows/*.yml` | **مفتوح** |
| D10 | **٢٦٤ ملف C# للعبة كلهم في `Assembly-CSharp`** — مفيش asmdef للعبة (٤٥ asmdef كلهم لمكتبات) | `python3 audit.py inventory` (عمود assembly) | **مفتوح** — ده سبب فشل اليوم: أسماء مكررة `VehicleBehaviour` و`Reshyl.Inventory` |

---

## ٣) التوصيل (موجود بس مش موصول)

`python3 audit.py wiring` — لكل ملف C# في اللعبة: هل له مرجع سيريالايزد (مشهد/بريفاب/أصل) أو ذكر في ملف C# تاني.

**٥٣ ملف بلا مستدعي خارجي:** ٩ أدوات محرر (مش عيب) + **٤٤ سكربت وقت تشغيل** — يعني الميزة مش موجودة في اللعبة.

| # | العيب | المكان | الحالة |
|---|---|---|---|
| D11 | ٤٤ سكربت runtime مش موصولين ولا واحد فيهم | القائمة الكاملة في `wiring-ac57134.txt` — أهمهم: `UI/ResultsScreen.cs` · `Zone/ZonePredictor.cs` · `Security/AntiCheat.cs` · `Managers/UIManager.cs` · `Net/NakamaBoot.cs` · `Net/QueueClient.cs` · `Net/ReconnectClient.cs` · `Player/SpectatorController.cs` · `BattleRoyale/missions/MissionScreen.cs` · `social/FriendsPanel.cs` · `support/SupportScreen.cs` · `progression/ProgressHud.cs` · `drop/DropPhases.cs` · `choices/PlayerChoices.cs` · `housing/RoomBuilder.cs` · `Combat/BotHealth.cs` · `Core/ServiceLocator.cs` · `Security/AwlamyShield.cs` · `UI/AwlamyCombatHud.cs` · `UI/CharSelectScreen.cs` | **مفتوح** |
| D12 | أدوات محرر بلا مستدعي (٩): `CertFingerprintGate` · `AdMobManifest` · `AndroidVibratePermission` · `TextureRules` · `EnableGPUInstancing` · `BakeTransformIntoMesh` · `SpawnPointBaker` · `VehicleSetupMenu` · `BuildScript` (الأخير بيتنادى من الـCI، سليم) | نفس الأمر | **مفتوح — أولوية منخفضة** |

---

## ٤) المشاهد

`python3 audit.py scenes` — قياس محلي على الملفات نفسها (مش على API).

| المشهد | بايت | GameObject | مكوّنات سكربت | سكربت ناقص |
|---|---|---|---|---|
| Arena_01 | ٦٬٦٢٩٬٥٤٥ | ٨٧ | ٨٩ | ٠ |
| MainMenu | ٢٣٢٬٥٨٠ | ٦٦ | ١٠٠ | ٠ |
| UserNameScreen | ٩٢٬٦١٤ | ٢٦ | ٣٧ | ٠ |
| Lobby | ٦٧٬٢٣٨ | ٢١ | ٢٩ | ٠ |
| Arena_Test | ٥٥٬٥٨٩ | ١٥ | ٤ | ٠ |
| Boot | ١٣٬٠٣٣ | ٣ | ٧ | ٠ |
| **Results** | ٣٬٤٧٨ | **٠** | **٠** | ٠ |

| # | العيب | المكان | الدليل | الحالة |
|---|---|---|---|---|
| D13 | **مشهد النتائج فاضي تمامًا** ومفعّل في البناء، و`ResultsManager` بيعمل `LoadScene("Results")` بعده كل ماتش → اللاعب بيطلع على شاشة فاضية | `Assets/_Project/Scenes/Results.unity` · `Scripts/Managers/ResultsManager.cs:91` | `GameObjects=0` (٣٬٤٧٨ بايت، ٤ بلوكات إعدادات بس) + `grep -n LoadScene ResultsManager.cs` | **مفتوح** |
| D14 | `ResultsScreen.cs` (اللي بيبني الشاشة بالكود) مش مربوط بأي أوبجكت ولا بينادى من أي كود | `Scripts/UI/ResultsScreen.cs` | `audit.py wiring` → orphan | **مفتوح** |
| D15 | «Arena_01 مش مقروء» في السجل القديم — **اتقفل بالقياس**: الملف مقروء محليًا، ٨٧ GameObject، صفر سكربت ناقص | — | `audit.py scenes` | **مقفول بالدليل** |

---

## ٥) المراجع المكسورة

`python3 audit.py guids`

| # | العيب | الدليل | الحالة |
|---|---|---|---|
| D16 | ٦٤ GUID مش موجود في أي `.meta` وبيتستخدم ٤٧١ مرة في مشاهد/بريفابز/أصول اللعبة — أغلبها مكوّنات باكدج (TMP/uGUI/InputSystem) لكن **مش متحقَّق منها واحدة واحدة** | `audit.py guids` | **مفتوح — محتاج خريطة GUID من الباكدجات** |
| D17 | ٣٣٦ مرجع `m_Script` في مشاهد/بريفابز اللعبة، صفر منهم `fileID: 0` (يعني مفيش سكربت مقطوع بالنص) | نفس الأمر | **مقفول بالدليل** |

---

## ٦) الحاجز: المنظر والتشغيل

مفيش جهاز أندرويد في بيئة التدقيق (الـcloud browser متصفح كروم سطح مكتب، مش أندرويد). وعشان كده:

- **المنظر:** مستحيل أقول أي حاجة عن الشكل. أي وصف للشكل من غير فريم حقيقي = كذب. مفيش ولا فريم في الريبو.
- **التشغيل:** مستحيل أشغّل APK. اللي أقدر أثبته: صفر بناء ناجح، وآخر APK في المتجر من ريبو تاني (Godot).

**الحل المقترح (نفس اللي شغال في `awlami-zone`):** جوب `device` في `unity-build.yml` بيبني نسخة اختبار، يركّبها على محاكي، يفتحها، وياخد `adb exec-out screencap` + `logcat`، ويرفعهم artifact. القيد: يونتي مالوش x86_64 → محاكي **arm64** (بطيء) أو جهاز حقيقي.

---

## ملحق: أوامر إعادة القياس

```bash
git clone --filter=blob:none --no-checkout https://github.com/Honda27/awlami-unity.git
git -C awlami-unity sparse-checkout set Assets ProjectSettings Packages gate tools register .github
python3 audit.py inventory   # كل ملف: المنطقة، الأسيمبلي، الحجم
python3 audit.py scenes      # GameObject + m_Script لكل مشهد
python3 audit.py wiring      # موصول / يتيم لكل سكربت لعبة
python3 audit.py guids       # GUID مش محلول
```
