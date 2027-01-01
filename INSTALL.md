# تركيب البوابات — ورقة واحدة

**آخر تحديث:** ١ يناير ٢٠٢٧ · **الاختبار الذاتي عند التسليم:** `SELFTEST cases=53 ok=53 bad=0`

كل الملفات تتحط في `gate/` في الريبو. بعد التركيب، تحقق من الـmd5 — لو مختلف، الملف مش اللي اتبعت.

## الملفات (24 ملف)

| الملف | md5 | وظيفته |
|---|---|---|
| `a_apk.py` | `df48fb76a48e41acf63e615173ba3219` | A-APK-1 · شروط أندرويد للتركيب — بتفحص الـAPK نفسه، مش السكربت اللي بناه. |
| `audit.py` | `bcbd67a93679aa095adc09de0185031b` | audit.py · مدخل واحد لكل الفحوص — بيحدد نوع المشروع ويشغّل البوابات المناسبة. |
| `dump_pck.gd` | `ece4a03f711bde5f3cd4b5f1b6129c66` | محتوى الحزمة المنشورة — يشتغل بـGodot وبيرجّع `PCK_REPORT` |
| `g_imports.py` | `9fb7cd347c2519efdbd487b9c4c9206d` | G-IMPORTS-1 · كل مستورد في الحزمة لازم يكون سليم ولاقي ملفه. |
| `g_input.py` | `30cb36d8d39ea2fbf4c9c53fe8d49f1b` | G-INPUT-1 · كل زرار واجهة بيستقبل لمس على أندرويد. |
| `g_perf.py` | `79e361e0344bb9e61ca3ea8b847995d3` | G-PERF-1 · قراءة PERF_REPORT من مسبار الأداء وفرض الحدود. |
| `g_shadow.py` | `8a3ed80b4f295b42cb84eb63642a926b` | G-SHADOW-1 · إعداد الظل مكتوب صريح ومقيس. |
| `g_size.py` | `e528d1709a442c5ae287e06765654f28` | G-SIZE-1 · حجم البناء + ملفات المصدر. |
| `g_tex.py` | `f9f3bb47e7361384f810267c0e777dd5` | G-TEX-1 · تكرار التكستشرات بالـmd5. |
| `g_tex_import.py` | `2623255bb6a24d7a39d7537639482800` | G-TEXIMPORT-1 v2 (Godot) · إعداد استيراد التكستشر — بيفرّق بين «قيمة افتراضية» و«استخدام ف |
| `g_texdup.py` | `0f65d10d6990a9050fbc6198e6480e51` | G-TEXDUP-1 · تكرار التكستشرات بالمسار — بيدور على ملفات .ctex متطابقة بالبايت تحت أسماء مخ |
| `run_all.py` | `d794df903ec550ebeeec2c2c5cd0d3a8` | مشغّل بوابات أولامي — سطر واحد لكل بوابة + ملخص. |
| `run_all_unity.py` | `53b35815136d31b6971a93064726aee7` | مشغّل بوابات يونيتي. الاستخدام: |
| `sec_secrets.py` | `47f0fd0a8357b5433bb04820bc190041` | SEC-SECRETS-1 · أسرار مكتوبة في الكود (أي ريبو، أي لغة). |
| `selftest.py` | `1f5222a9c80cd8222d0d83f202d36384` | selftest.py · اختبار ذاتي للبوابات — يبني مشاريع وهمية ويتأكد إن كل بوابة بتحكم صح. |
| `u_assets.py` | `58ea1fc96a7ee5b5eaf98d47e9619d8a` | U-ASSETS-1 (Unity) · أصول مكسورة: ScriptableObject ميت · LFS بايتر · .meta ناقص/يتيم · مشه |
| `u_compile.py` | `00731b27dc4b2d2623eca962aa865400` | U-COMPILE-1 v4 (Unity) · CS0101 بمفتاح صحيح: أسمبلي + نيم سبيس + نوع عليا + مش partial. |
| `u_eos.py` | `8ebd029dfb28055071d4f7131b60f130` | U-EOS-1 (Unity) · حالة EOS على أندرويد: الـdefine والإعداد. |
| `u_gradle.py` | `8150abcfd903940ff362ece603afa833` | U-GRADLE-1 v2 (Unity/Android) · مين بيجرّ androidx.core 1.15 على AGP 7.4.2 — والحل الصحيح. |
| `u_input.py` | `b7a787bb096f5f75083f21b606c82b72` | U-INPUT-1 (Unity) · الواجهة بتستقبل لمس على أندرويد. |
| `u_perf.py` | `5310e6544ccea84b652bc18860a889da` | U-PERF-1 (Unity) · قراءة تقرير أداء من ProfilerRecorder وفرض الحدود. |
| `u_quality.py` | `e9e70942be0c3028f1a21c1e1de5b464` | U-QUALITY-1 (Unity) · مستويات الجودة للموبايل: shadowDistance <= 60 · cascades <= 2 · msaa |
| `u_scene.py` | `2a21c188421ce5b04dcf6142eee0bf80` | U-SCENE-1 (Unity) · سلامة المشاهد والـprefabs: سكربتات ميتة ومراجع guid. |
| `u_size.py` | `50a29d04e9ae46f7df30173a39756bf5` | U-SIZE-1 (Unity) · حجم المشروع + تكرار الأصول + مكتبات تقيلة في manifest.json. |

## التشغيل

```bash
python3 gate/selftest.py                      # لازم 53/53 قبل أي حاجة
python3 gate/audit.py --root .                # مدخل واحد، بيحدد نوع المشروع
python3 gate/run_all_unity.py --root .        # بوابات يونيتي السبع لوحده
```

## حالات المخرج

| الحالة | معناها | كود الخروج |
|---|---|---|
| `PASS` | البوابة قرأت كل المدخلات ومفيش عيب | ٠ |
| `REPORT` | فيه عيوب، بس البوابة مش حاكم دلوقتي (`--fail-on-defect` بيحوّلها FAIL) | ٠ |
| `FAIL` | عيب مؤكد | ١ |
| `UNCERTAIN` | البوابة مش قادرة تقرا مدخل — **مش PASS** | ٢ |
| `INCOMPLETE` | قرأت أقل من كل الملفات — **مش PASS** | ٣ |
| `SKIP` | مالها مدخل أصلًا (زي `u_eos` على مشروع مالوش EOS) | ٠ |

**قاعدة:** `SKIP` و`REPORT` و`UNCERTAIN` مش نجاح. البوابة اللي مش بتشهد ماينفعش تتقري كشهادة.

## تعديلات محلية على ٥ ملفات (مقيسة، مش منسوخة)

الـmd5 فوق محدَّث من الملفات اللي في الريبو فعلاً. الخمسة دول اتعدّلوا بعد التسليم، وكل تعديل اتقاس على الريبو قبل وبعد:

| الملف | العيب اللي اتصلح | القياس |
|---|---|---|
| `u_input.py` | كان بيدوّر على الكلمة `GraphicRaycaster` جوه ملف المشهد — والكلمة دي مبتظهرش في YAML خالص (المكوّنات بالـGUID). طلّع ٢٠ «عيب» كلهم كدب. | `bad=20` → `bad=0` · `raycaster=4` · النطاق بقى المشاهد اللي بتتبني (`EditorBuildSettings`) مش ٩٦ مشهد أمثلة |
| `u_compile.py` | `missing_type` كان بيعدّ الاسم في السطر من غير فهرس أنواع، و`photon` كان بيوقف البوابة وهو مش خطأ كومبايل. | `findings=1146` → `0` · `declared_types=3107` · `photon_legacy` بقى عدّاد لوحده · وضيف `duplicate_type` بحساب assembly + نطاق + عدد معانيات الجنيريك |
| `g_size.py` | `PASS` وهي مش لاقية APK ولا PCK | بقت `SKIP` (rc=2) لما مفيش قياس |
| `u_eos.py` | `FAIL` على مشروع مالوش EOS أصلاً | بقت `SKIP` |
| `sec_secrets.py` | كانت بتلقط نفسها (سطر ٨ في الـdocstring) | بتتخطى ملفها · `fails=0` |

**بعد الخمسة: `SELFTEST cases=53 ok=53 bad=0` · `AUDIT_SUMMARY gates=10 pass=6 fail=2 soft=1 skip=1`.**

`u_gradle.py` و`u_quality.py` نسخة الريبو زي ما هي (قرار).
