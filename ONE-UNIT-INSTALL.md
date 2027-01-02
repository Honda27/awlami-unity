# وحدة واحدة — نسخة ٣ (الأخيرة)

**التاريخ:** ٢ يناير ٢٠٢٧ · ٢:١٨ ص
**الأساس:** `main` = `3c50a0d`
**المراجعة المرجعية:** `REVIEW-net-score-consent-97c7acfd.md` — «مقبول بتحفظات، ٣ عيوب حاجزة»

---

## الأربعة اللي كانت شرط القبول

| # | العيب | الإصلاح | الموضع الجديد |
|---|---|---|---|
| ١ | الكلاينت مش بيقرا `ok` — الرفض بيتسجل نجاح | بعد كل `RpcAsync` بيفك الرد ويقرا `ok`، و`ok != true` ⇒ `onFail` + لوج `DATA_SCORE_REJECTED` / `DATA_SAVE_REJECTED` | `DataService.cs` (ScoreRoutine · SaveRoutine) |
| ٢ | البروفايل `permission_write = 1` — باب مفتوح للغش | `permission_write = 0` في اللوا. **والكلاينت بقى مش بيكتب خالص** — الكتابة كلها من RPC | `awlamy_score.lua` · `DataService.cs` |
| ٣ | الإعلانات بتتهيأ قبل الموافقة | `AdsController.Init()` بتبدأ بـ`Gate("init")`، وكل `Show*` ليها `Gate(...)` قبل أي تحميل — في الفرعين (SDK وreflection) | `AdsController.cs` |
| ٤ | رابط المتجر `com.honda.awlamy` | `Application.identifier` بدل ما تكون مكتوبة بالإيد | `AppUpdateGate.cs` |

---

## الخمسة غير الحاجزة — اتصلّحوا كلهم

| # | العيب | الإصلاح |
|---|---|---|
| ٦ | `UpdateEntry` بتضاعف النقاط | **اتشالت من الواجهة والتنفيذ.** الدخول للوحة من `awlamy_score_report` بس |
| ٧ | `matchId` مش بيتبعت | بقى في توقيع `UpdateScoreAfterMatch` وفي الـpayload. ولو فاضي بيطلع `DATA_SCORE_WARN` |
| ٨ | `LoadPlayerData` بيفك ويرمي | الواجهة بقت `Action<PlayerData>`، والبيانات بترجع للمتصل، وكمان محفوظة في `Current` |
| ٩ | `Rank` مكتوب بالإيد | `r.Rank` من السيرفر، والعدّاد احتياطي لو رجّع صفر |
| ١٠ | `v1.2.3` بتتحسب `0.0.0` | `TrimStart('v','V')` قبل التحويل |

**وعيب إضافي من المراجعة (تحفظ ٤):** `CrashReporter` بقى بينضّف النص من أي بريد أو JWT أو `token=` قبل التخزين والرفع.

---

## اللي اتغيّر في الواجهات — راجعهم

| الملف | التغيير | السبب |
|---|---|---|
| `IDataService.cs` | `LoadPlayerData(..., Action<PlayerData>, ...)` · `UpdateScoreAfterMatch(..., string matchId, ...)` | عيب ٨ و٧ |
| `ILeaderboardService.cs` | `UpdateEntry` **اتشالت** | عيب ٦ |

مالهمش أي مستخدم تاني في المشروع، زي ما مسؤول البناء قال.

---

## إصلاحات المراجعة التانية (نسخة ٣)

| # | العيب | الإصلاح |
|---|---|---|
| ١ | الفاصل الزمني بيتطبق بس لما `matchId` فاضي — فعميل معدّل يبعت `matchId` جديد كل مرة ويضيف السقف كل رسالة | الفاصل **بقى دايمًا**، قبل أي إضافة. الترتيب: تكرار الماتش الأول، وبعده الفاصل الزمني |
| ٢ | الاسم بيتقص بالبايت (٢٤ بايت = ١٢ حرف عربي)، والقص ممكن يقطع نص حرف فيطلع نص تالف | `utf8_len` و`utf8_cut` — العدّ والتقطيع **بالحرف** وعلى حدود الحرف. الحد ٢٤ حرف |

**الحساب اللي كان بيسيب الباب:** ١٠٠٬٠٠٠ نقطة كسقف × رسالة كل مرة بـ`matchId` جديد = مليون في عشر رسائل. بالفاصل الزمني دايمًا، السقف الفعلي بقى **١٠٠٬٠٠٠ نقطة كل ٣٠ ثانية**، وأي إضافة أسرع من كده بترجع `score reject reason=rate`.

## المسار كوحدة — بعد الإصلاح

```
اللاعب بيلعب
   ↓ matchId
DataService.UpdateScoreAfterMatch ──→ RPC awlamy_score_report  (nakama/awlamy_score.lua)
                                          ↓ يتحقق · يقصّ · يمنع التكرار · يجمّع
                                          ↓ permission_write = 0
                              storage "player"/"profile"  ← قراءة بس
                              leaderboard "awlamy_global" ← قراءة بس
                                          ↓
                              رد {ok, score, kills, deaths, matches}
                                          ↓
                       الكلاينت بيقرا ok → نجاح أو رفض
```

**مفيش مسار كتابة من العميل للبروفايل.** تغيير الاسم بيمر على `awlamy_profile_save` اللي بياخد الاسم بس وبيتجاهل أي رقم.

---

## الملفات

| # | الملف | المسار |
|---|---|---|
| ١ | `IDataService.cs` | `Assets/_Project/Scripts/Interfaces/IDataService.cs` |
| ٢ | `ILeaderboardService.cs` | `Assets/_Project/Scripts/Interfaces/ILeaderboardService.cs` |
| ٣ | `DataService.cs` | `Assets/_Project/Scripts/Net/DataService.cs` |
| ٤ | `LeaderboardService.cs` | `Assets/_Project/Scripts/Net/LeaderboardService.cs` |
| ٥ | `AdsController.cs` | `Assets/_Project/Scripts/Ads/AdsController.cs` |
| ٦ | `AdsConsent.cs` | `Assets/_Project/Scripts/Ads/AdsConsent.cs` |
| ٧ | `CrashReporter.cs` | `Assets/_Project/Scripts/Core/CrashReporter.cs` |
| ٨ | `AppUpdateGate.cs` | `Assets/_Project/Scripts/Core/AppUpdateGate.cs` |
| ٩ | `PrivacyPolicyScreen.cs` | `Assets/_Project/Scripts/UI/PrivacyPolicyScreen.cs` |
| ١٠ | `privacy-policy.txt` | `Assets/_Project/Resources/privacy-policy.txt` |
| ١١ | `awlamy_score.lua` | `nakama/awlamy_score.lua` |
| ١٢ | `AnalyticsService.cs` | `Assets/_Project/Scripts/Core/AnalyticsService.cs` |

---

## السيرفر

ملف واحد في مجلد موديولات ناكاما + إعادة تشغيل: `nakama/awlamy_score.lua`.
**مفيش توكن ولا مفتاح ولا صلاحية.** الملف بيسجّل RPCين: `awlamy_score_report` و`awlamy_profile_save`.
**مين:** مسؤول البناء — ومش هيتنشر غير بموافقة مهند.

---

## ١٢ — التحليلات (بند «التحليلات» في «مهم»)

`AnalyticsService.cs` — الحزمة `unity.services.analytics 6.3.0` كانت في `manifest.json` وصفر كود بينادي عليها.
التعريف `AWLAMI_ANALYTICS` بيفعّل الاستدعاء الحقيقي (نفس نمط `AWLAMI_ADMOB`). لو مش مفعّل: `ANALYTICS_SKIP`.

**أربعة أحداث مجهولة:** `session_start` (نسخة التطبيق) · `match_started` (الوضع) · `match_ended` (قتلات · وفيات · المدة · المركز · فوز) · `screen` (اسم الشاشة).
**مفيش:** اسم لاعب · بريد · معرّف حساب · موقع. وفيه مفتاح إيقاف من الإعدادات (`SetEnabled`).

**السياسة اتحدّثت في نفس التسليم:** بند «إحصائيات الاستخدام» بقى يسمّي الأربعة أحداث، والإصدار بقى **١٫١** في العربي والإنجليزي.
**ممنوع التركيب بأي نسخة قديمة من `privacy-policy.txt`** — الكود والسياسة لازم ينزلوا مع بعض.

## اللي لسه مش متحقق

- **مفيش رن ولا ترجمة.** كل سطور اللوج متوقعة من الكود.
- **المراجعة التانية مش مني** — أنا اللي كتبت، فمحتاجة المراجع تاني زي ما اتفقنا.
- **سلوك ناكاما مع `permission_write = 0` عند الإنشاء** — المراجع شكّك فيه. بعد التعديل ده **العميل مش بينشئ البروفايل أصلًا** (السيرفر هو اللي بيكتبه أول مرة)، فالشك ده اتحل من مساره — بس لسه محتاج رن يتأكد.
- **الفاصل الزمني ٣٠ ثانية ثابت.** لو الماتشات بقت أقصر من كده (وضع تدريب مثلًا)، الرقم ده لازم يراجع — وهو مسجّل هنا كرقم، مش كحقيقة.
- **`AdsController.Boot()` لازم تتنادى مرة عند الإقلاع** عشان تقرا قرار الموافقة. مكانها في البوتستراب — مش جزء من الوحدة دي.
- **سحب الموافقة (EEA)** لسه `Reset()` بس، مفيش واجهة. مقبول لمصر، ومكتوب كتحفظ.
