# سجل العيوب — awlami-unity

**الغرض:** مرجع واحد لكل نوع عيب عندنا: عدده دلوقتي، حالته، الأمر اللي أثبت الرقم، وآخر مرة اتقاس، ومين مسؤوله.
كل تسليم جديد بيتقاس على الجدول ده.

**المرجع الزمني:** `main` في `Honda27/awlami-unity` — قُرِئ مباشرة **الجمعة ١ يناير ٢٠٢٧، ١٢:١٤ ظهرًا (EET)**.
أرقام `sweep.py` من نسخة محلية مسحوبة الساعة **١١:٥٢** على الكوميت **`ee62c08`** (٤٥٤ ملف في `Assets/_Project`).
أداة القراءة **مش بترجّع SHA**، فالسجل بيسجّل **التاريخ والوقت**، والكوميت مكتوب في كل صف اتحسب منه.

---

## إزاي تحدّث السجل (بدل ما تعدّل الجدول بإيدك)

```bash
python3 tools/register.py --root <نسخة كاملة من الريبو> \
    --workflows .github/workflows \
    --apk <apk> \
    --json register/snapshot-$(date +%F).json \
    --baseline register/snapshot-2027-01-01.json
```

بيشغّل `sweep.py` و`register_scan.py` و`gate/u_assets.py` و`gate/a_apk.py`، ويطبع الجدول بالأرقام، ويحفظ لقطة JSON، **ويقارنها باللقطة اللي قبلها** فيقول إيه اللي اتغير ومين زاد ومين نقص. اللقطة الأساسية محفوظة في `register/snapshot-2027-01-01.json`.

**الفرق بين السجل ده وتقرير مسح:** التقرير صورة في وقت؛ السجل ملف بيتبارد بين لقطتين. أي رقم بيتغيّر لازم يبان في `DIFF`.

---

## الوسمات (اقرأها قبل الجدول)

| الوسم | معناه |
|---|---|
| **رقم** | مقيس بأمر بينفّذ، والأمر مكتوب في عمود «الأمر». |
| **رقم + مرشّح** | مقيس، لكن فيه ملف مش قادر أقراه فمش أقدر أنفي إنه بيشير للأصل. مش مؤكد ١٠٠٪. |
| **مش مقيس** | مفيش رقم. السبب والأمر اللي هيقيسه مكتوبين. **ممنوع** يتحوّل لتخمين. |
| **مقفول** | النوع ده مفيهوش ولا عيب دلوقتي — والرقم صفر بدليل. |
| **مفتوح** | فيه عيوب بعددها. |

**حدّ أداة لازم يتعرف:** أي ملف أكبر من حد معيّن بيرجع **فاضي** من أداة قراءة GitHub. الدليل: `Assets/New Terrain.asset` و`Assets/_Project/Scenes/Arena_01.unity` و`NavMesh.asset` و`OcclusionCullingData.asset` كلهم رجعوا **٠ بايت**، بينما ملف ١١٧ كيلو (`HitEffect.prefab`) رجع كامل. يعني «٠ بايت» مش دليل إن الملف فاضي — ده دليل إن **الأداة مش قادرة تقراه**. كل صف اتأثر بالحد ده مكتوب فيه **مش مقيس**.

**حد تاني:** قائمة أي مجلد من الـAPI بترجع **٢٠ مدخل بس** والباقي «N more omitted» — يعني الملف اللي بره أول ٢٠ مدخل **مش موجود في مسحي**، مش إنه مش موجود في الريبو. ده اللي خلّى `OnShowScreen.asset` (المدخل ٢١ في مجلد `Events`) يغيب عن المسح الأول.

---

## ١) الترجمة

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| أسماء أنواع متعارضة (نفس الاسم في نطاقين) | ترجمة | **٠** | مقفول | `python3 tools/sweep.py --root <mirror> --only dup_type` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| أعضاء متعارضين (نفس العضو مرتين في كلاس) | ترجمة | **٠** | مقفول | `… --only dup_member` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| نطاق مش موجود (`using` لنطاق مش معرّف) | ترجمة | **٠** | مقفول | `… --only missing_type` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| مرجع مش موجود (نوع مستخدم بلا تعريف) | ترجمة | **٠** | مقفول | `… --only missing_ref` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| تحذيرات CS (`warning CS`) | ترجمة | **مش مقيس** | مفتوح | مفيش عدّاد ليها: `grep -c 'warning CS' .github/workflows/unity-compile-check.yml` = **٠**. العدّاد الموجود بيعدّ `error CS` بس. القياس: `grep -c 'warning CS' unity-compile.log` بعد رن | — | مسؤول البناء |

**ملاحظة على «نطاق مش موجود»:** التقرير اللي قبله قال ١ (`using MOSC` في `WheelVehicle.cs`). **التصحيح:** السطر جوه `#if MULTIOSCONTROLS` (سطر ١٠–١٢)، فمش نطاق ناقص. الرقم الصحيح **٠** على `ee62c08`.

---

## ٢) الأصول

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| `.meta` ناقص — ملفات | أصول | **٠** | مقفول | `… --only missing_meta` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| `.meta` ناقص — مجلدات | أصول | **٢** | مفتوح | قائمة `GET /contents/Assets/_Project/Scripts`: كل مجلد معاه `<اسمه>.meta` ما عدا **`Combat`** و**`Feel`** | ٢٠٢٧-٠١-٠١ · `main` | الباني |
| `.meta` يتيم (ميتاداتا بلا ملف/مجلد) | أصول | **٢** | مفتوح | `GET /contents/Assets/_Project/Audio` → **404** و`…/Core` → **404**، بينما `Audio.meta` و`Core.meta` موجودين | ٢٠٢٧-٠١-٠١ · `main` | الباني |
| GUID مكرر | أصول | **٠** | مقفول | `… --only dup_guid` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| GUID مكسور (مرجع لميتاداتا مش موجودة) | أصول | **٠** | مقفول | `… --only missing_ref` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| Missing Script في مشاهد/بريفابز (`m_Script: {fileID: 0}`) | أصول | **٠** | مقفول | `… --only missing_script` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| Missing Reference (مرجع سيريالايزد فاضي) | أصول | **٠** | مقفول | `… --only missing_ref` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| **ScriptableObject مكسور** | أصول | **٥** — ٤ بـ`{fileID: 0}` + ١ بـGUID ميت | مفتوح | `grep -l 'm_Script: {fileID: 0}' $(find . -name '*.asset')` → ٤ · و`grep -rl '5e262f5a14790c8e55851deb91715797' --include=*.meta .` → **صفر** | ٢٠٢٧-٠١-٠١ · `main` | الباني |
| تكستشرات مكررة | أصول | **١٧٥ مجموعة · ١٩٠٫٥ ميجا (٥٠٫٢٪ من الـAPK)** | مفتوح | `python3 gate/a_apk.py <apk>` على APK بصمة `d6754b034592c3322cab0142275ae267e4056475ec3c27da5cbc4aa23d59c689` | ٢٠٢٦-١٢-٣١ | الباني |
| أصول LFS بايتر (الملف مؤشر مش محتوى) | أصول | **٩** | مفتوح | `grep -rl 'git-lfs.github.com/spec' Assets/_Project` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| أصول مش مستخدمة (مرجعيتهم صفر) | أصول | **٤١ مقيس · ٣٥ بعد استبعاد ٦ بيشاور عليهم `Arena_01`** | مفتوح | `python3 tools/register_scan.py --root <mirror>` — القائمة الكاملة في الملحق أ | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |

**الخمسة المكسورة بالاسم** (كلهم في `Assets/_Project/ScriptableObjects/Events/`):

| الأصل | الدليل | السبب |
|---|---|---|
| `OnAmmoChanged.asset` | سطر ١٢: `m_Script: {fileID: 0}` | السكربت مش مربوط خالص |
| `OnHealthChanged.asset` | سطر ١٢: `m_Script: {fileID: 0}` | نفس السبب |
| `OnPlayerDamaged.asset` | سطر ١٢: `m_Script: {fileID: 0}` | نفس السبب |
| `OnPlayerKill.asset` | سطر ١٢: `m_Script: {fileID: 0}` | نفس السبب |
| `OnShowScreen.asset` | سطر ١٢: `guid: 5e262f5a14790c8e55851deb91715797` — والـGUID ده **مش موجود في أي `.meta`** في المشروع | السكربت اللي كان مربوط اتمسح أو اتنقل؛ والكلاس `StringEvent` موجود في `Scripts/Events/GameEventT.cs` بس بجِيد تاني `d8eff3335625e3149a780fd83fc94848` |

**تصحيح على إثبات الباني:** الخامس `OnShowScreen` **مش** `{fileID: 0}` — ده GUID ميت. الرقم ٥ صح، والدليل مختلف. لو الـgrep بتاعه على كل `Assets` لقى سطر `{fileID: 0}` خامس، يبقى الإجمالي **٦** مش ٥ — محتاج السطور بالاسم والمسار.

الستة الباقيين سليمين: `OnGamePaused` · `OnGameResumed` · `OnMatchEnded` · `OnMatchStarted` · `OnPlayerDied` · `OnPlayerRespawned`، وكمان `GameEvents.asset` و`PlayerStats.asset`.

**التسعة LFS بايتر:** `character.fbx` · `Ch15_1001_Diffuse.png` · `Ch15_1001_Normal.png` · `Ch15_1002_Diffuse.png` · `Ch15_1002_Emissive.png` · `Ch15_1002_Normal.png` · `Ch15_1002_Specular.png` · `Lightmap-0_comp_dir.png` · `Lightmap-0_comp_light.exr`.
الوركفلو نفسه بيسجّل العدد: `GATE lfs_missing=…` — وبيقول `failed_continue` ويكمّل، فالبناء بينجح بأصول بايتر.

---

## ٣) المشاهد

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| مشهد فاضي (صفر GameObject) | مشاهد | **١ مؤكد** — `Results.unity` | مفتوح — **القرار: يتصلح** | `grep -c '^--- !u!1 &' Assets/_Project/Scenes/*.unity` → `Results.unity` = **٠**، والملف ٣٤٧٨ بايت فيه ٤ بلوكات إعدادات بس (RenderSettings · LightmapSettings · NavMeshSettings · OcclusionCulling). **المطلوب:** شاشة النتائج تتبني **في المشهد** كعناصر محفوظة، **مش تتولد بالكود وقت التشغيل** | ٢٠٢٧-٠١-٠١ · `ee62c08` | مدير اللعبة |
| مشهد فاضي — غير مقروء | مشاهد | **مش مقيس** — `Arena_01.unity` | مفتوح | الملف أكبر من حد قراءة الأداة (بيرجع ٠ بايت زي `New Terrain.asset`). **مطلوب من الباني:** `stat -c %s` + `sha256sum` + أول ٤٠ سطر من الملف. وبعدها: `grep -c '^--- !u!1 &'` | — | الباني يقيس، مدير اللعبة يصلح |
| مشهد مش في البناء | مشاهد | **٠** — ٧ من ٧ مدرجين | مقفول | `grep 'path:.*\.unity' ProjectSettings/EditorBuildSettings.asset` | ٢٠٢٧-٠١-٠١ · `main` | مسؤول البناء |
| مشهد معطّل في البناء (`enabled: 0`) | مشاهد | **١** — `Arena_Test.unity` | **مقفول — مقصود** | نفس الأمر — `- enabled: 0` قبل مسار `Arena_Test` | ٢٠٢٧-٠١-٠١ · `main` | مدير اللعبة |
| بريفاب مش مستخدم | مشاهد | **٢٣ مرشّح من ٢٦** | مفتوح | `python3 tools/register_scan.py --root <mirror>` — القائمة في الملحق ب | ٢٠٢٧-٠١-٠١ · `ee62c08` | مدير اللعبة |

عدد الـGameObject في كل مشهد مقروء:

```
Arena_Test        15
Boot               3
Lobby             21
MainMenu          66
Results            0   ← فاضي
UserNameScreen    26
Arena_01           —   ← مش مقروء
```

**ليه `Results` فاضي مهم:** ده مشهد شاشة النتائج، ومدرج في البناء ومفعّل. صفر GameObject = مفيش شاشة نتائج أصلًا.

---

## ٤) الكود

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| كود ميت (كلاس/عضو بلا أي مرجع) | كود | **٦١** | مفتوح | `… --only dead_code` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| مقارنة بالاسم (`CompareTag`/`tag ==` بسلسلة) | كود | **١٢** | مفتوح | `… --only name_compare` — وكل الـ١٢ بيستخدموا تاجات **معرّفة** في `TagManager` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| مرجع مش متحقق (`?.` / `GetComponent` بلا فحص) | كود | **١٣ مرشّح** | مفتوح | `… --only null_deref` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| `asmdef` فاضي | كود | **٠** | مقفول | `find . -name '*.asmdef' | wc -l` → **٠** في `Assets/_Project` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| `asmdef` مش مستخدم | كود | **لا ينطبق** — صفر `asmdef` | مقفول | نفس الأمر | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |

**اللي بيترتب على صفر `asmdef`:** كل كود اللعبة (١٣٨ ملف `.cs`) في تجميعة واحدة `Assembly-CSharp`. أي تعديل في أي ملف بيعيد تصريف المشروع كله. دي مش عيب بحد ذاتها في السجل، بس دي السبب الجذري لبطء دورة التعديل، ومكانها قسم الأداء.

---

## ٥) الشبكة

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| عميل-سلطة (`[Command]` بلا فحص سلطة في الجسم) | شبكة | **١** — `Combat/HitboxRouter.cs:90` (`CmdReportHit`) | مفتوح | `python3 tools/register_scan.py --root <mirror>` → `NET_COMMANDS_NO_AUTHORITY` | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| `[ClientRpc]` بلا هوية لاعب | شبكة | **٠ عيب** (٦ بث مقصود) | مقفول | نفس الأمر → `NET_CLIENTRPC_NO_IDENTITY` = ٦ بعد استبعاد سطرين تعليقات؛ كلهم بث حالة/VFX مش حالة لاعب واحد | ٢٠٢٧-٠١-٠١ · `ee62c08` | الباني |
| قيمة جاية من العميل ومستخدمة كحقيقة | شبكة | **مش مقيس** | مفتوح | ٥ أوامر بس (`grep -n -A14 '\[Command\]'`) — مراجعة يدوية لكل بارامتر | — | الباني |
| كائنات مش على الشبكة | شبكة | **مش مقيس** | مفتوح | محتاج مطابقة `NetworkManager.spawnPrefabs` مع كل بريفاب فيه سكربت شبكة؛ `Player.prefab` فيه مكوّن شبكة (`sceneId`/`assetId`) لكن ٢٣ بريفاب تاني مش مقيسين | — | الباني |

**العيب اللي كان اتقال واتقفل:** `PlayerHealth.cs` كان بيستخدم `[ClientRpc]` في `RpcOnHealthChanged`/`RpcOnDied` بلا هوية لاعب — يعني كل عميل بينزل شاشة موت لما أي لاعب يموت. **دلوقتي الكود بيستخدم `[TargetRpc]` مع `connectionToClient`** (سطر ١٣٠ وما بعده، والتعليق فوقه بيشرح السبب). الحالة: **مقفول**.

**القياسات الخام (بدون تعليقات):** `[Command]` = ٤ · `[ClientRpc]` = ١٠ · `[TargetRpc]` = ٣ · `[SyncVar]` = ٥ · كلاسات `NetworkBehaviour` = ١١.
**تصحيح:** الأرقام الأولى اللي كتبتها (٥ · ١٣ · ٤) كانت `grep` خام **بيعدّ التعليقات** كأنها كود — التلاتة اللي زيادة كانوا أسطر شرح في `NetRpcRelay.cs`. العدّاد بقى بيستبعد `//` و`/* */` بـ`in_comment()`.

---

## ٦) البناء

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| خطوة ناقصة في الوركفلو — LFS بيكمّل بفشل | بناء | **١** | مفتوح | `sed -n '1,125p' .github/workflows/unity-build.yml | grep -c 'failed_continue'` = **٢** (`lfs_fetch` و`lfs_checkout`) — البناء بيكمّل بأصول بايتر | ٢٠٢٧-٠١-٠١ · `main` | مسؤول البناء |
| بوابة ناقصة — تطابق `BUILD_SHA` مع كوميت الريبو | بناء | **١** | مفتوح | `grep -c 'GATE build_sha' .github/workflows/*.yml` = **٠** — ورن r38 أثبت إن `BUILD_SHA` جوه التطبيق ≠ كوميت الريبو | ٢٠٢٧-٠١-٠١ · `main` | مسؤول البناء |
| بوابة ناقصة — تحذيرات CS | بناء | **١** | مفتوح | `grep -c 'warning CS' …unity-compile-check.yml` = **٠** | ٢٠٢٧-٠١-٠١ · `main` | مسؤول البناء |
| ~~بوابة ناقصة — سقف حجم APK~~ | بناء | **موجودة** — `GATE apk_size_ok` | **مقفول** | `grep -n 'apk_size_ok' .github/workflows/unity-build.yml` → سطر ١١٧: بيفشل لو الحجم < ٢٠ ميجا أو > ١٫٦ جيجا. **تصحيح لغلطة في تقريري السابق** (كنت بدوّرت على اسم `size_limit` ومشفتش الاسم الحقيقي) | ٢٠٢٧-٠١-٠١ · `main` | مسؤول البناء |
| بوابة ناقصة — قائمة المشاهد المفعّلة | بناء | **١** | مفتوح | `grep -c 'GATE scene_list'` = **٠** — مشهد فاضي زي `Results` بيعدّي البناء عادي | ٢٠٢٧-٠١-٠١ · `main` | مسؤول البناء |
| نسخة/توقيع | بناء | **مقيس** | مقفول | التوقيع: `GATE signature_ok=true/false` · بصمة الـAPK: `GATE apk_sha256` · النسخة: `aapt2 dump badging` بيطبع `versionCode`، و`a_apk.py --previous` بيمنع الرجوع لورا | ٢٠٢٧-٠١-٠١ · `main` | مسؤول البناء |

**إجمالي البوابات الموجودة:** **٢٦** بوابة مختلفة، ٣٣ سطر `GATE` في ٣ وركفلوهات. (كان مكتوب ٢٤ — الـgrep الأول كان بيسيب أسماء بتخلص بـ`=`.)
**الناقص ٣ بوابات بس** (مش ٥ زي ما كتبت في التقرير الأول): `build_sha` · `scene_list` · `warning CS`.
الموجود: `lfs_objects` · `lfs_missing` · `lfs_fetch` · `lfs_checkout` · `keystore_bytes` · `disk_before_mb` · `disk_after_mb` · `cache_hit` · `apk`/`apk_bytes` · `unity` · `sig_image` · `signature_ok` · `cleartext` · `oom_lines` · `alf_files` · `ulf_files` · `ulf_bytes` · `unity_bin` · `unity_exit` · `docker_exit` · `log` · `log_lines` · `cs_errors` · `compile`.

---

## ٧) التراخيص

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| أصل بلا ترخيص — ريبو اللعبة | تراخيص | **١** — `reshyl-inventory` (مستخدم، وترخيصه مش مكتوب في أي ملف) | مفتوح | `docs/ASSET-REGISTER.md` سطر «reshyl-inventory» | ٢٠٢٦-١٢-٣١ | المستشار التقني |
| أصل بلا ترخيص — ريبو الزون | تراخيص | **٢** — `gloot` · `save_system` (من ١٠ في `awlami-zone-src/addons`) | مفتوح | `/downloads/THIRD-PARTY-TRUE.md` — ٧ MIT · ١ مملوك (fusion) · ٢ بلا ترخيص | ٢٠٢٦-١٢-٣١ | الباني |
| إشعار غلط | تراخيص | **١** — `THIRD-PARTY-NOTICES.md` بيقول «no external library» وفيه مكتبات مدمجة | مفتوح | نفس التقرير — ٤٥ من ٤٦ ريبو بيقولوا الجملة دي | ٢٠٢٦-١٢-٣١ | المستشار التقني |
| ريبو بلا ملف ترخيص | تراخيص | **٠** | مقفول | ٤٦ من ٤٦ عندهم `LICENSE` + `OWNERSHIP.md` + `THIRD-PARTY-NOTICES.md` | ٢٠٢٦-١٢-٣١ | المستشار التقني |

---

## ٨) الأداء

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| تكرار (تكستشرات) | أداء | **١٩٠٫٥ ميجا · ٥٠٫٢٪** | مفتوح | `python3 gate/a_apk.py <apk>` → ٢٦٠٣ ملف `.ctex` · ١٣٨٦ مميز · ١٧٥ مجموعة | ٢٠٢٦-١٢-٣١ | الباني |
| الحجم الكلي للـAPK | أداء | **مش مقيس دلوقتي** | مفتوح | الملف مش موجود في مساحة العمل. القياس: `stat -c %s <apk>` — والوركفلو بيطبعه أصلًا في `GATE apk_bytes=` | — | مسؤول البناء |
| أصول تقيلة (داخل `Assets/_Project`) | أداء | **٥٫٨٥ ميجا إجمالي · أثقل ملف ٨٢٧ كيلو** | مفتوح | `python3 tools/register_scan.py --root <mirror>` → قسم `WEIGHT` | ٢٠٢٧-٠١-٠١ · `ee62c08` | مدير اللعبة |

أثقل ٥ ملفات: `Idle_Rifle.anim` ٨٢٧ك · `Aim_Rifle.anim` ٧٥٣ك · `Rajdhani-Bold.ttf` ٤١٣ك · `Run_Rifle.anim` ٤٠٦ك · `Rajdhani-SemiBold.ttf` ٤٠٤ك.

**تحذير على الرقم ده:** ده وزن **ملفات المصدر** في `_Project` بس (٥٫٨٥ ميجا). الوزن الحقيقي في الـAPK جاي من `Assets/AssetsPack` (١٥٩٤ ملف) و`Assets/Mirror` و`Photon` — وكلهم **بره** نسختي، فمش مقيسين.

---

## ٩) الواجهة

| النوع | الفئة | العدد الحالي | الحالة | الأمر اللي بيثبت الرقم | آخر قياس | المسؤول |
|---|---|---|---|---|---|---|
| تراكب نصوص / خروج عن الشاشة | واجهة | **مش مقيس** | مفتوح | محتاج فريمات من رن على جهاز + قياس مستطيلات العناصر. مفيش قياس ساكن بيثبته | — | مدير اللعبة |
| عناصر ناقصة | واجهة | **١ مؤكد** — `Results.unity` صفر GameObject | مفتوح — **القرار: يتصلح** | `grep -c '^--- !u!1 &' Assets/_Project/Scenes/Results.unity` = **٠** — شاشة النتائج تتبني في المشهد مش بالكود | ٢٠٢٧-٠١-٠١ · `ee62c08` | مدير اللعبة |

---

## اللي مش مقيس — وليه، وإيه اللي هيقيسه

| البند | السبب الحقيقي | اللي هيقيسه |
|---|---|---|
| تحذيرات CS | مفيش مترجم في متناولي. بوابة التحذيرات نفسها مش موجودة | رن `unity-compile-check.yml` + `grep -c 'warning CS' unity-compile.log` |
| محتوى `Arena_01.unity` | الملف أكبر من حد قراءة أداة GitHub (بترجع ٠ بايت لأي ملف كبير) | `wc -c` + `grep -c '^--- !u!1 &'` على نسخة كاملة من الريبو |
| أصول مش مستخدمة — تأكيد نهائي | المرجعيات في `Arena_01` مش مقروءة، وأجزاء من `Assets` (AssetsPack · Mirror · Photon · Awlamy) بره النسخة | `register_scan.py` على نسخة كاملة من الريبو |
| قيمة جاية من العميل | ٥ أوامر بس، بس محتاجة مراجعة سطر بسطر لكل بارامتر | مراجعة يدوية (`grep -n -A14 '\[Command\]'`) |
| كائنات مش على الشبكة | محتاج مطابقة `spawnPrefabs` في `NetworkManager` مع ٢٦ بريفاب | مقارنة في المحرر أو سكربت على نسخة كاملة |
| حجم APK الحالي | الـAPK مش موجود في مساحة العمل | `stat -c %s` على آخر أرتفاكت من الرن |
| تراكب نصوص الواجهة | محتاج بكسل من رن حقيقي | فريمات الرن + قياس مستطيلات العناصر |

**حدود النسخة اللي اتمسحت:** ٤٥٤ ملف في `Assets/_Project` على `ee62c08`. **بره النسخة:** `Assets/AssetsPack` (١٥٩٤ ملف) · `Assets/Mirror` · `Assets/Photon` · `Assets/Awlamy` · `Assets/Game` · `Assets/BigRookGames` · `Assets/HDRPDefaultResources` · `Assets/AddressableAssetsData` · `Assets/Editor` و٢٦ مجلد تاني في `Assets`. كل أرقام الأصول فوق **لا تشملهم**.

---

## الملحق أ — الـ٣٥ أصل مرشّح إنهم مش مستخدمين

```
Animations/Masks/Main.mask
Animations/Masks/Torso.mask
Animations/Weapons/Aim_Rifle.anim
Animations/Weapons/Fire_Rifle.anim
Animations/Weapons/Idle_Rifle.anim
Animations/Weapons/Run_Rifle.anim
Animations/Weapons/Walk_Rifle.anim
Charecter/Materials/Ch15_body.mat
Charecter/Materials/Ch15_body1.mat
Charecter/Textures/Ch15_1001_Normal.png
Charecter/Textures/Ch15_1002_Emissive.png
Charecter/Textures/Ch15_1002_Normal.png
Charecter/Textures/Ch15_1002_Specular.png
Charecter/character.fbx
Fonts/Rajdhani-Bold.ttf
Fonts/Rajdhani-Light.ttf
Fonts/Rajdhani-Medium.ttf
Fonts/Rajdhani-Regular.ttf
Fonts/Rajdhani-SemiBold.ttf
Materials/Ground_Mat.mat
Materials/Sky_Main.mat
Materials/Zone/ZoneMaterial.mat
ScriptableObjects/Events/OnAmmoChanged.asset
ScriptableObjects/Events/OnGamePaused.asset
ScriptableObjects/Events/OnGameResumed.asset
ScriptableObjects/Events/OnHealthChanged.asset
ScriptableObjects/Events/OnMatchEnded.asset
ScriptableObjects/Events/OnMatchStarted.asset
ScriptableObjects/Events/OnPlayerDamaged.asset
ScriptableObjects/Events/OnPlayerDied.asset
ScriptableObjects/Events/OnPlayerKill.asset
ScriptableObjects/Events/OnPlayerRespawned.asset
ScriptableObjects/Events/OnShowScreen.asset
ScriptableObjects/GameEvents.asset
ScriptableObjects/PlayerStats.asset
```

الـ١٣ اللي في `ScriptableObjects/` كلهم نظام أحداث كامل مش موصول بأي مشهد أو بريفاب: صفر مرجع لـGUID بتاعهم في كل الملفات القابلة للقراءة.

## الملحق ب — الـ٢٣ بريفاب مرشّح إنهم مش مستخدمين

```
Prefabs/Bot/Bot_Test.prefab
Prefabs/Particle system/HitEffect.prefab
Prefabs/Trees/Background_Tree_Atlas.prefab + .001 … .007   (٨)
Prefabs/bushes/Background_Tree_Atlas.008 · .010 · .012      (٣)
Prefabs/rocks/Rocks.prefab + .001 … .007                    (٨)
Prefabs/UI/KillFeedItem.prefab
Prefabs/UI/PlayerListItem.prefab
```

المستخدم فعليًا **٣** من ٢٦: `Prefabs/Player/Player.prefab` · `Prefabs/UI/HUD_Canvas.prefab` · `Prefabs/UI/LeaderboardRowTemplate.prefab`.
الباقي ٢٣ كلهم مرشحين إنهم مش مستخدمين — ومنهم `HitEffect.prefab` و`Bot_Test.prefab` اللي المفروض يكونوا في اللعب.

---

## كل الأوامر في مكان واحد

```bash
# مسح العيوب العشرة (ترجمة · أصول · كود)
python3 tools/sweep.py --root <mirror>

# سجل العيوب: أصول مش مستخدمة · مشاهد · شبكة · أوزان
python3 tools/register_scan.py --root <mirror> --build-settings <EditorBuildSettings.asset>

# تكرار التكستشرات على الـAPK الحقيقي
python3 gate/a_apk.py <apk>

# الأصول المكسورة بالاسم
grep -l 'm_Script: {fileID: 0}' $(find . -name '*.asset')

# أصول LFS بايتر
grep -rl 'git-lfs.github.com/spec' Assets/_Project

# مشاهد فاضية
grep -c '^--- !u!1 &' Assets/_Project/Scenes/*.unity

# المشاهد المدرجة والمعطّلة
grep 'path:.*\.unity' ProjectSettings/EditorBuildSettings.asset

# بوابات البناء الناقصة
grep -c 'GATE build_sha\|GATE scene_list\|warning CS' .github/workflows/*.yml
```

---

## أسئلة مفتوحة (محتاجة إجابة، مش تخمين)

1. **إجمالي الأصول المكسورة ٥ ولا ٦؟** — الخامس `OnShowScreen.asset` مؤكد، لكن بدليل GUID ميت مش `{fileID: 0}`. لو الـgrep بتاع الباني لقى سطر `{fileID: 0}` خامس بره `ScriptableObjects/Events/`، يبقى الإجمالي ٦. **مطلوب: سطور الـgrep بالمسار ورقم السطر.**
2. **`Arena_01.unity`** — محتاجه من الباني: `stat -c %s` + `sha256sum` + أول ٤٠ سطر. لحد ما يوصل، المشهد و٦ أصول و٢٣ بريفاب كلهم «مرشّح» مش «مؤكد».

**اللي اتجاوب:**
- `Arena_Test` معطّل **مقصود** (مشهد اختبار) — البند مقفول.
- `Results` فاضي **عيب يتصلح** — الشاشة تتبني في المشهد، مش بالكود. البند مفتوح بمسؤول: مدير اللعبة.
- الخامس المكسور اتحدد: `OnShowScreen.asset` — والبند اتحدّث بـ٥.

## ملاحظة على نسخ الأصول المتعطّلة (١ يناير ٢٠٢٧)

في `Assets/Awlamy/BattleRoyale/Vendor/` فيه **نسختين مكرّرتين** من أصول موجودة في `Assets/Vendor/`:
- `reshyl-inventory/Runtime/Reshyl.Inventory.asmdef`
- `Arcade_Car_Physics/Scripts/VehicleBehaviour.asmdef`

الاتنين اتعطّلوا بـ`defineConstraints: ["AWLAMI_DISABLE_VENDOR_COPY"]` لأن أسماءهم كانت بتتصادم مع الأصل
(ويونتي بيرفض الأسيمبلي المكرر وبيعمل `Scripts have compiler errors` من غير سطر `error CS`).

**النسخ دي كود ميت في الشجرة.** متتصرفش، ومش شغالة، ومحدش يستخدمها. لو حد شافها بعدين لازم يعرف إنها متعطّلة بقصد.

ونفس الحال: `Assets/Vendor/GameShield/.../Modules/Web/SecuredRequest.cs` محاط بـ`#if AWLAMI_CRYPTO_PROVIDER_PRESENT`
لأن `ICryptoProvider` مش موجود في المشروع ولا في أي حزمة ولا DLL. مسار الطلبات المشفّرة في GameShield **مقفول** لحد ما الجزء الناقص ييجي.

## 2027-01-01 — أسماء asmdef مكررة (سبب توقف الكومبايل من غير أي error CS)
- العَرَض: `Scripts have compiler errors` بعد ٠.١٧ ثانية ترجمة وبدون سطر `error CS` واحد (رن #52).
- السبب: `VehicleBehaviour` و`Reshyl.Inventory` كل واحد منهم معرّف في asmdefين. يونتي بيطبع
  `Assembly with name 'X' already exists` وبيسقط الترجمة قبل ما يشغّل الـC# compiler، عشان كده مفيش CS.
- الإصلاح: النسخة المعطّلة (اللي عليها `defineConstraints: AWLAMI_DISABLE_VENDOR_COPY`) اتسمّت
  `VehicleBehaviour_DisabledVendorCopy` و`Reshyl.Inventory_DisabledVendorCopy`. مفيش ملف اتمسح ومفيش سطر كود اتشال؛
  النسخة دي كود ميت مقصود ومش بتترجم (الـdefineConstraint لسه موجود) — مش لايف.
- ملاحظة: `defineConstraints` لوحدها **مش** بتمنع تصادم الاسم. لازم اسم فريد + constraint.

## 2027-01-01 — YAML بايظ في Unity.Tasks.dll.meta و Unity.Compat.dll.meta
- العَرَض: `Unable to parse file …: [Parser Failure at line 18]` + `Assertion failed on expression: 'IsMapping()'` ٦ مرات
  + `The GUID … cannot be extracted by the YAML Parser`.
- السبب: تعديل f5473fd كتب سطر تالف (`01` مكان مفتاح المنصة) فبقى الملف YAML غير صالح.
- الإصلاح: الملفين رجعوا YAML صالح بنفس البنية، والمكوّن مطفّي على كل المنصات (`Any: enabled: 0`، `Editor: enabled: 0`)
  — نفس اللي f5473fd كان قاصده. مفيش DLL اتمسح.

## 2027-01-01 — تكرار websocket-sharp.dll و Google.VersionHandler.dll (تحذير، مش سبب الفشل)
- الرن #51 كان فيه نفس التحذيرين بالحرف وطلع ٢١٢ خطأ CS عادي، والرن #52 طلع بنفس التحذيرين.
- يعني يونتي بيختار نسخة ويكمّل (`using 'Packages/…' and ignoring 'Assets/…'`). مش سبب إيقاف الترجمة، ومفيش داعي نلمسه.

## سجل الرنز — قياس حي

### رن #52 · `53196658477` · كوميت 77fa754 · **فشل**
- جوب `compile` · ٨ دقايق ١١ ثانية · `error CS` = **صفر** · زمن الترجمة ٠.١٧ ثانية.
- السبب: اسمين asmdef مكررين (`VehicleBehaviour`، `Reshyl.Inventory`) — ٤ سطور `Assembly with name … already exists`.
  يونتي بيسقط الترجمة قبل الـC# compiler، عشان كده مفيش CS خالص. **اتصلح في 3efd897.**
- كمان: `Unity.Tasks/Compat.dll.meta` كان YAML بايخ من f5473fd (٦ asserts + فشل قراءة GUID). **اتصلح في 3efd897.**
- تكرار `websocket-sharp.dll` و`Google.VersionHandler.dll`: تحذير موجود برضه في #51 اللي طلع ٢١٢ خطأ — مش سبب. مالوش لازمة يتلمس.

### رن #53 · `53199356491` · كوميت 3efd897 · **فشل**
- جوب `compile` · ٢١:٠٣:٥٠Z → ٢١:١٢:٠١Z = **٨ دقايق ١١ ثانية** · ترجمة ١١١.٢ ثانية.
- `Assembly with name … already exists` = **صفر** (الإصلاح نجح). asserts = **صفر**. المترجم اشتغل لأول مرة على ١٢٦ موقع خطأ فريد.
- `error CS` = ٥٦٦ سطر = **١٢٦ موقع فريد** (تكرار ٤-٧× للسطر في اللوج).
- التصنيف:
  - **٨٨ موقع** `Assets/Vendor/GameShield` — CS0234 `DevsDaddy.Shared` مش موجود (المكتبة مش في الريبو ولا DLL) + CS0246 `IPayload` و`ICryptoProvider`.
    أول سطر: `Core/GameShield.cs(12,17): error CS0234 … 'Shared' does not exist in the namespace 'DevsDaddy'`
  - **٣٣ موقع** `Assets/_Project/Tests/EditMode/ZoneExposureTests.cs` — CS0103 `ZoneDamageMath`.
    أول سطر: `(18,46): error CS0103: The name 'ZoneDamageMath' does not exist in the current context`
  - **٥ مواقع** `Assets/Vendor/inventory/Runtime/Item.cs` — CS0234 `Reshyl.Stats` + CS0246 `StatsContainer`/`StatField`.
    أول سطر: `(1,14): error CS0234 … 'Stats' does not exist in the namespace 'Reshyl'`
- ملاحظة مقيسة: `namespace Reshyl.Stats` صفر ملف في كل التاريخ (`git log --all -S` فاضي)، والـGUID `c5b84db04cd0edd4c8757b8a39e3f0f2` مالوش `.meta` — المرجع كان معلّق من الأصل، مش من إعادة التسمية.

### إصلاح 3efd897+ (بعد رن #53) — التلاتة في كوميت واحد، كل واحدة بسبب مسمّى
1. **GameShield (٨٨ موقع · CS0234 `DevsDaddy.Shared` + CS0246 `IPayload`/`ICryptoProvider`)**
   — **متوقف**: محتاج `DevsDaddy.Shared`، مش في الريبو ومش هنجيبه مدفوع.
   - `GameShield.asmdef` خد `defineConstraints: ["AWLAMI_GAMESHIELD_PRESENT"]` — guard واحد للمجمّع كله (٩٣ ملف .cs فضلوا مكانهم).
   - اللي بينادي عليه من بره اتعطّل بنفس الـguard: `_Project/Scripts/Security/AwlamyShield.cs` (الملف كله)، `Editor/GameShieldSetup.cs` (الملف كله)، وسطر `GameShieldSetup.Run()` في `Editor/BuildScript.cs`.
   - يعني الحماية (AntiCheat + الحفظ المشفّر) مش شغالة في النسخة دي. مش شرط لنسخة أولى تتلعب.
2. **ZoneExposureTests (٣٣ موقع · CS0103 `ZoneDamageMath`)** — مش تعطيل، توصيل:
   - `ZoneDamageMath.cs` مكانه كان في `Assembly-CSharp` والـasmdef بتاع التست **مش قادر** يشوف Assembly-CSharp (يونتي مابيسمحش بده أصلاً).
   - الحل: مجلد `_Project/Scripts/Zone/Math/` بasmdef جديد `Awlamy.Zone.Math` (autoReferenced)، والملف اتنقل بيه (بالـ.meta، نفس الـGUID)، والـtest asmdef بقى فيه reference ليه.
   - `ZoneController.cs` فضل في مكانه وبيقدر يستعمل الدالة عادي.
3. **inventory/Item.cs (٥ مواقع · CS0234 `Reshyl.Stats` + CS0246 `StatsContainer`/`StatField`)**
   — المرجع لـ`Reshyl.Stats` معلّق من الأصل (الـGUID `c5b84db04cd0edd4c8757b8a39e3f0f2` مالوش `.meta`، والـnamespace مش موجود في أي ملف ولا في أي كوميت في التاريخ).
   - المواضع الخمسة + السطرين اللي بيستعملوهم (`Price`/`Weight`) اتعطّلوا بـ`#if AWLAMI_RESHYL_STATS_PRESENT`. مفيش ملف اتمسح ومفيش سطر اتشال.
   - صفر مستخدم لـ`Item.Price`/`Item.Weight`/`Item.Stats` بره الملف (اتقاس بـgrep).

### رن #54 · `53201107431` · كوميت c0b5a57 · **فشل**
- جوب `compile` · ٨ دقايق ٣١ ثانية · **١٤ موقع فريد** (كان ١٢٦).
- الشرط التلاتي: CS0234 `DevsDaddy` = **٠** · CS0103 `ZoneDamageMath` = **٠** · CS0234 `Reshyl.Stats` = **٠**.
- ليه ظهرت أخطاء جديدة: `_Project/Scripts` (Assembly-CSharp) **كانت مش بتتترجم** وهي تبع GameShield — لما GameShield فشل، اتخطّت، فأخطاؤها كانت مستخبية ورا الـ١٢٦.

### الـ١٤ موقع — سبب مسمّى لكل واحدة قبل التعديل
| # | الموقع | الكود | السبب المقيس | التعديل |
|---|---|---|---|---|
| ١-٦ | `Economy/ServerWallet.cs` | CS0246 `NakamaLobbyProvider` | الكلاس موجود في `Net/NakamaLobbyProvider.cs` جوه `namespace Awlamy.Net`، والملف في `Awlamy.Economy` ومفيهوش `using Awlamy.Net` | اتضاف الـusing |
| ٧-٩ | `security/AntiCheat.cs` | CS0246 `PlayerHealth` | `PlayerHealth` مش موجود في الريبو. الحدث اللي الملف بيسمعه `OnAnyDamage(string,string,float,bool)` هو **بالحرف** توقيع `PlayerStateMachine.OnAnyDamage` | النوع اتبدّل لـ`PlayerStateMachine` (٩ مواضع) — نفس التوقيع، والسيرفر-أونلي مفيش فيه مشكلة مزامنة |
| ١٠ | `Feel/LocalPlayerWatcher.cs` | CS0246 `PlayerHealth` | نفس السبب، **بس مش نفس الحل**: الملف بيقرا `Health`/`IsAlive` من لاعب محلي على العميل، و`PlayerStateMachine.CurrentHP` **مش `[SyncVar]`** (اتقاس: صفر SyncVar في الملف) — فتبديل النوع كان هيسكت الحدث من غير ما يبان | بلوك الصحة/الموت اتعطّل بـ`#if AWLAMI_PLAYER_HEALTH_PRESENT`، والسلاح بقى بيتقرا من `net` مباشرة ففضل شغال |
| ١١-١٢ | `netcode/MirrorMatchManager.cs` | CS0115 | الكلاس `NetworkBehaviour`، و`OnServerConnect`/`OnServerDisconnect` دول `virtual` على `NetworkManager` مش على `NetworkBehaviour` | الـ`override` اتشال، والاتنين بقوا بيتسجلوا على `NetworkServer.OnConnectedEvent`/`OnDisconnectedEvent` (موجودين فعلًا في `Mirror/Core/NetworkServer.cs:129-130`) في `OnStartServer`، وبيتشالوا في `OnStopServer` |
| ١٣ | `Items/AwlamyItemBridge.cs` | CS0118 `ItemManager` | `ItemManager` اسم namespace (`ItemManager.Runtime`/`ItemManager.Editor`) فبيغلب على اسم الكلاس | alias `using IMItem = ItemManager.Runtime.ItemManager;` |
| ١٤ | `Player/ArmorSystem.cs` | CS0102 `OnArmorChanged` | الاسم معرّف مرتين في نفس الكلاس: method للـSyncVar hook (سطر ٣٥) وevent ستاتيك (سطر ١٠٠) | الـhook اتسمّى `HookArmorChanged` و`nameof` اتحدّث. الـevent العام زي ما هو فمفيش كود بره اتأثر |

**بند متوقف جديد للتسجيل:** مؤشرات `Damaged`/`Died` في `LocalPlayerWatcher` **متوقفة** — محتاجة مكوّن صحة متزامن (`PlayerHealth` مش في الريبو). شرط الرجوع: لما مكوّن صحة فيه `[SyncVar]` للصحة يبقى موجود، يتشال الـguard ويتعمل رن. `WeaponChanged`/`DistanceStep` شغالين.

### رن #55 · `53202691261` · كوميت c826166 · **فشل** · ٨ دقايق ١٥ ثانية (٢١:٣١:٤٣Z → ٢١:٣٩:٣٣Z)
- **١ موقع فريد** (كان ١٤). الخمسة اللي كانوا في #54 كلهم **٠**: NakamaLobbyProvider · PlayerHealth · MirrorMatchManager · ItemManager(CS0118 اللي اتعالج) · ArmorSystem.
- المتبقي الوحيد: `Items/AwlamyItemBridge.cs(71,16): error CS0118: 'ItemManager' is a namespace but is used like a type`.
- السبب: الـalias `IMItem` غطّى `ItemManager.Instance` بس، وفيه ٣ استخدامات للنوع نفسه فضلت عريانة: `static ItemManager Ensure()` · `AddComponent<ItemManager>()` · `typeof(ItemManager)`.
- الإصلاح: التلاتة اتبدّلوا لـ`IMItem`. صفر استخدام عريان للنوع باقي (اللي فاضل: تعليقات ونصوص و`using ItemManager.Runtime` والـalias).

## 2027-01-02 — توصيل العالم بنقطة بداية الماتش (توصيل مش بناء)

### اللي اتقاس الأول (قبل أي تعديل)
| الحقيقة | الدليل |
|---|---|
| `WorldBuilder` **موجود وشغّال في Arena_01** | `Arena_01.unity` سطر ١٧٩١٠٧-١٧٩١١٨: GameObject اسمه `WorldBuilder` · `m_IsActive: 1` · المكوّن `m_Enabled: 1` (guid `27c32770…`) |
| `HouseBuilder` و`VegetationBuilder` على نفس الـGameObject | نفس البلوك: `cb7c590d…` (HouseBuilder) و`990eca29…` (VegetationBuilder) |
| `WorldBuilder.Start()` بينادي `BuildAll()` | `WorldBuilder.cs` |
| `TerrainField` مش محتاج مكوّن | `public static class TerrainField` — النداء ستاتيك (`TerrainField.Height`) |
| `EnvironmentRig` مش في أي مشهد | بيتعمل من `Editor/MatchAssembler.Assemble()` اللي `BuildScript` بيناديها قبل كل بناء (`BuildScript.cs:99`) |
| `Arena_01` في Build Settings | `ProjectSettings/EditorBuildSettings.asset` → `enabled: 1` |
| `MatchBootstrap` مش في مشهد في الريبو | بيتحط على جذر Arena_01 وقت البناء بـ`MatchAssembler` (خطوة ٥) |
| **المشكلة الحقيقية** | `u_wiring`: `WorldBuilder.BuildAll` = **caller_files=0 (DEAD)** — مفيش أي كود بينادي بناء العالم، فلو الـGameObject اتقفل أو المشهد اتغيّر مفيش حاجة هتنبّه |

### التعديل
- `WorldBuilder`: اتضاف `public bool Built` + حماية `if (Built) return;` في أول `BuildAll()` — البناء مرة واحدة مهما اتنده من كذا نقطة.
- `MatchBootstrap` (نقطة بداية الماتش): بعد ما الهوست يقوم وقبل البوتات، بيدوّر على `WorldBuilder`:
  - موجود ولسه ما بناش → `wb.BuildAll()` + `GATE_WORLD built_from=match_bootstrap`
  - موجود وباني → `GATE_WORLD already_built=1`
  - مش موجود → `GATE_WORLD builder=missing`
- `gate/wiring_required.json`: اتضاف `WorldBuilder.BuildAll` و`VegetationBuilder.Build` و`HouseBuilder.Build` كرموز مطلوبة.

### القياس قبل/بعد (u_wiring)
| | قبل | بعد |
|---|---|---|
| `BuildAll` caller_files | **0 (DEAD)** | **1 (OK)** |
| رموز البوابة | ١٧/١٨ · VERDICT REPORT | **١٨/١٨ · VERDICT PASS** |

**مفيش كتابة عالم جديد ومفيش مسح.** التغيير: ٣ ملفات (`WorldBuilder.cs` · `MatchBootstrap.cs` · `gate/wiring_required.json`).

### رن #56 · `53203847538` · كوميت 73c5c50 · **فشل** · ٨ دقايق ٣٧ ثانية (٢١:٤١:٠٩Z → ٢١:٤٩:٤٦Z)
- **٢٨ موقع فريد** (كان ١). التوزيع: CS0103 ×١١ · CS0246 ×٦ · CS1061 ×٤ · CS1503 ×٤ · CS0117 ×٢ · CS0034 ×١.
- **مش انحدار من إصلاح الـalias:** لوج #55 فيه **صفر** سطر `CS0117`/`OnServerConnect` (اتقاس بالبحث في اللوج كله). السبب إن الخطأ القديم (CS0118) كان **خطأ إعلان** فالمترجم مابيشتغلش على أجسام الميثودز؛ أول ما اتصلح، بانوا كل أخطاء الأجسام مرة واحدة. الدليل: كل الـ٢٨ كلهم أخطاء جسم (CS0117 على `base.OnServerConnect`، CS1503 تحويل وسيط، CS0103 اسم، CS1061 عضو) — مفيش ولا خطأ إعلان فيهم.

### الـ٢٨ — سبب مسمّى لكل مجموعة قبل التعديل
| # | المواقع | السبب | التعديل |
|---|---|---|---|
| ١ | ٥ · `stats/MatchStatsTracker.cs` | `PlayerHealth` مش في الريبو. توقيع `OnAnyDamage(string,string,float,bool)` و`OnAnyDeath(string,string)` **مطابق بالحرف** لـ`PlayerStateMachine`، و`netId` موجودة (NetworkBehaviour) | النوع اتبدّل لـ`PlayerStateMachine` |
| ٢ | ٣ · `Feel/HitMarker.cs` | نفس السبب، ونفس التطابق (`isLocalPlayer`/`netId` موجودين) | نفس التبديل |
| ٣ | ١ · `Feel/ToastHooks.cs` | `PlayerHealth.MaxHealth` ↔ `PlayerStateMachine.MaxHP` | `GetComponent<PlayerStateMachine>()?.MaxHP ?? 150` |
| ٤ | ١ · `Player/SpectatorController.cs` | `PlayerHealth.IsAlive` ↔ `PlayerStateMachine.IsDead` (اللاعب نفسه، مش مكوّن تاني) | `if (ph.IsDead) continue;` |
| ٥ | ٢ · `netcode/MirrorMatchManager.cs` | `base.OnServerConnect/OnServerDisconnect` — الميثودز دي مش على `NetworkBehaviour`؛ كانت متبقية من شيل الـ`override` في الكوميت اللي قبله | الـ`base.` اتشال من الاتنين (النداء بقى على أحداث `NetworkServer`) |
| ٦ | ١ · `Feel/LocalPlayerWatcher.cs` | `_player = null;` بره الـguard بعد ما الحقل نفسه اتحط في `#if` | السطر دخل جوه نفس الـguard |
| ٧ | ٣ · `UI/AwlamyDownedHud.cs` | `_player` **مش معرّف في الكلاس خالص** (CS0103)، و`isLocalPlayer` على `DownedReviveController` (MonoBehaviour مش NetworkBehaviour) | اتضاف حقل `PlayerStateMachine _player` وبيتسند لحظة الربط، و`isLocalPlayer` بقى من `NetworkIdentity` |
| ٨ | ٢ · `Net/QueueClient.cs` · `Zone/ZoneController.cs` | `NetBridge` في `namespace Awlamy.Net` والملفين مش مستوردينه | `using Awlamy.Net;` |
| ٩ | ١ · `Zone/ZoneController.cs` | `MatchBuildSettings` في `Awlamy.Core` | `using Awlamy.Core;` |
| ١٠ | ١ · `Auth/AuthService.cs` | `res` هو `FirebaseUser` نفسه، فـ`res.User` مش موجود | `res != null ? res.UserId : "?"` |
| ١١ | ١ · `World/HouseBuilder.cs` | `Mathf.Sqrt(rng.NextDouble())` — `NextDouble` بترجّع double و`Mathf.Sqrt` بتاخد float | `System.Math.Sqrt` |
| ١٢ | ٣ · `World/VegetationBuilder.cs` | `Graphics.DrawMeshInstanced` بتاخد `Matrix4x4[]` وإحنا بنديلها `List<Matrix4x4>` | `.ToArray()` |
| ١٣ | ١ · `World/VegetationBuilder.cs` | `m.GetColumn(3)` بترجّع `Vector4` و`Vector4 + Vector3` غامضة | `(Vector3)m.GetColumn(3)` |

### بند متوقف جديد
`BattleRoyale/net/ServerClock.cs` — **متوقف**: `IClient.TimeAsync` و`ITime` **مش موجودين في Nakama 3.x** (اتأكد من `IClient.cs` في nakama-dotnet v3: مفيش أي ميثود وقت، ومفيش نوع `ITime`). الـguard `AWLAMI_NAKAMA_TIME_API`.
شرط الرجوع: لما يبقى فيه مصدر وقت من السيرفر (RPC على ناكاما بيرجّع الوقت، أو قرار باستعمال `ISession.Expires` كمرساة) — يتشال الـguard ويتعمل رن.
أثره: `MissionService` بيستنى `ServerClock.IsSynced` فالمهام اليومية/الأسبوعية مش هتشتغل لحد ساعتها.

## 2027-01-02 — ميتا وسكربتات مكررة (أرقام قبل/بعد مقيسة)

### ١) ميتا ناقصة
| | قبل | بعد |
|---|---|---|
| ملفات بلا `.meta` | **١٣٦** | **٠** |
| مجلدات بلا `.meta` | **١٤٤** | **٠** |
اتولّد GUID جديد لكل واحد (`uuid4().hex`)، والمجلدات بـ`folderAsset: yes`. منهم **٤٨ سكربت `.cs`**.

### ٢) ميتا يتيمة (أصلها مش موجود)
| | قبل | بعد |
|---|---|---|
| ميتا يتيمة | **١١** | **٠** |
اتنقلوا لـ`Vendor~/meta-orphans/` (يونتي بيتجاهل `~`). **العدد المقيس ١١، مش ١٧** — القياس: `find Assets -name '*.meta'` ثم اختبار وجود الأصل لكل واحد. الـ١١ كلهم ميتا **مجلدات فاضية** (يونتي كان بيعمل المجلدات دي وقت الاستيراد).

### ٣) `Assets/Vendor/parachute/` → `Vendor~/parachute/`
| | قبل | بعد |
|---|---|---|
| GUID مكرر في الشجرة | **٥١** | **٠** |
| ملفات جوّه parachute | ٢٦٥ | — |
- **المستثنيان الوحيدان اللي فضلوا في مكانهم بميتاهم:** `Assets/Vendor/parachute/Assets/TutorialInfo/Scripts/Readme.cs` (guid `fcf7219b…`) و`Assets/Vendor/parachute/Assets/TutorialInfo/Icons/URP.png` (guid `727a7530…`) — لأن `Assets/Readme.asset` و`Assets/StarterAssets/Readme.asset` بيشاوروا عليهم.
- **مكسب إضافي مقيس:** parachute كان شايل نسخة تانية من سكربتات `Drop/` (`PlaneController` · `CameraController` · `BoxController` · `UIController` · `PlaneUIController` · `LaserController` · `Wind`). بعد النقل، كل اسم ليه **تعريف واحد** في `Assets` (اتأكد بالبحث: `class X` في `Assets` = ١ لكل واحد). قبل كده كانوا موجودين مرتين بنفس الـGUID، ويونتي كان بيستورد واحد ويسيب التاني — يعني تعريف مكرر مستخبي.
- **مفيش مسح:** ٢٦٥ ملف انتقلوا، وصفر ملف اتمسح.

### ٤) تصحيحات في السجل
- **بند «٥ ScriptableObject مكسور» — مش قائم.** مقيس على HEAD: `grep -rl 'm_Script: {fileID: 0}' --include=*.asset Assets` = **٠**. والـGUID `5e262f5a14790c8e55851deb91715797` موجود فعلًا في `_Project/Scripts/Events/StringEvent.cs.meta`. البند اتقفل في `b977dd2`.
- **بند جديد: مراجع ماتيريال لـGUID مش موجود.** **٣٩** ملف `.mat` (مش ٥٠ — العدد المقيس ٣٩) فيهم مرجع لـ`d0353a89…`، والـGUID ده **مالوش `.meta`** في الريبو. صفر `prefab`/`asset`/`scene` بيشاور عليه. مش بيكسر ترجمة، بس بيتسجل.

## 2027-01-02 — بنود النقل من جودو: ممنوع تتحول لليونتي (٧ بنود، كل واحد بحالته)

| # | العيب في الأصل | حالته عندنا دلوقتي | الدليل المقيس |
|---|---|---|---|
| ١ | مفيش خط عربي، والنص بيطلع مربعات | **مفتوح — نفس العيب** | `Assets/_Project/Fonts/` فيه `Rajdhani-Bold.ttf` بس (لاتيني). صفر ذكر `Arabic` في أي `.cs`. مفيش أي TMP FontAsset عربي في الشجرة. **مطلوب قبل أي بناء: خط عربي + TMP بدعم عربي + اختبار بصري للنص** |
| ٢ | `main.gd:173` موت صاحب الأوضة مش بينهي الماتش | **مفتوح — ومقيس** | `MatchManager.EndMatch()` معرّف، ومفيش أي مستدعي خارجي ليه (`grep '\.EndMatch()'` في `_Project/Scripts` = سطر واحد جوه نفس الملف بيسطّف اللوت). يعني نهاية الماتش مش موصولة بأي مسار موت |
| ٣ | `character.gd:210` صوت الطلقة محلي على اللي بيضرب بس | **محتاج قياس دقيق** | `Feel/CombatAudio.cs` موجود، بس صفر `Cmd`/`Rpc` في `Weapons/*.cs` (غير `WeaponSwitcher.CmdSwitch`). المؤشر إن الصوت محلي زي الأصل — لازم يتقاس بلوج من ناحيتين |
| ٤ | السيرفر بياخد مكان اللاعب من العميل زي ما هو | **محتاج قياس** | صفر `CmdMove`/`CmdTransform`/`NetworkTransform` في `_Project`. المزامنة بتمشي عبر `Net/ServerMoveRelay.cs` — لازم يتقرا ويتقاس |
| ٥ | السيرفر بيبني السلاح والدمج من flags العميل | **العيب موجود بالحرف** | `Combat/NetworkWeaponFire.cs:37` → `CmdFire(origin, direction, range, amount, weaponId, attackerId)` — **`amount` (الضرر) جاي من العميل**. و`Weapons/RifleWeapon.cs:64` بينادي `RequestDamage(Damage, …)` بقيمة محلية |
| ٦ | التحقق على خط الرؤية بس مش اتجاه الطلقة | **العيب موجود وأسوأ** | `BattleRoyale/security/AntiCheat.cs`: صفر `Raycast`، صفر `direction`، صفر `angle` — مفيش تحقق اتجاه خالص، ولا خط رؤية |
| ٧ | البوتات بتزوّد ذخيرتها لوحدها | **محتاج قياس** | `Weapons/WeaponBase.cs` بيخصم `_currentAmmo` ويعيد التلقيم؛ البوتات بتستعمل نفس السلاح. لازم يتأكد إن الخصم والتلقيم على السيرفر بس |

**القاعدة الملزمة للبورت:** السيرفر هو المرجع في المكان والسلاح والذخيرة والضرر. أي بند فوق لسه «محتاج قياس» ميتقفلش بكلمة — يتقفل بلوج.

## 2027-01-02 — الـ١٦ بند الجديدة: حالتها والترتيب

### الدرجة أ — بيمنع اللعب (أول ما يتحل)
| # | البند | الحالة المقيسة | الدليل |
|---|---|---|---|
| ١ | سكوادات + revive وdowned | **موجود** | `BattleRoyale/revive/` ٥ ملفات + `BattleRoyale/teams/` ٢ + `teams/SquadAssigner` |
| ٤ | spectate بعد الموت | **موجود** | `Player/SpectatorController.cs` (وصلحته: النازف بقى مستثنى من القايمة) |
| ١٦ | توطين وتعليمات تحكم | **ناقص** | صفر خط عربي · صفر `LocalizationTable` · صفر `Tutorial` · صفر ذكر `Arabic` في أي `.cs` |
| ١٥ | تحقق سيرفر من الحركة والذخيرة | **جزئي — وفيه ثغرة مقيسة** | `AntiCheat.cs` موجود بس صفر `Raycast`/`direction`/`angle`/`ammo` فيه. و`NetworkWeaponFire.CmdFire(...)` بياخد `amount` من العميل |

### الدرجة ب — بيخلي اللعب مفهوم
| # | البند | الحالة المقيسة | الدليل |
|---|---|---|---|
| ٢ | أسماء/تاجات فوق الراس + شريط صحة | **ناقص** | صفر `NameTag`/`nametag` في `_Project/Scripts` |
| ٣ | kill feed + killcam + مؤشر اتجاه الضرب | **جزئي (٢ من ٣)** | `UI/KillFeedController.cs` موجود · `Feel/HitMarker.cs` موجود · صفر `KillCam` |
| ٩ | خريطة كاملة بزووم | **جزئي** | `UI/Map/FullMapToggle.cs` + `UI/Map/MinimapController.cs` موجودين — الزووم محتاج قياس |
| ١٠ | إعدادات: حساسية · جرافيك · صوت · لغة · قائمة إيقاف | **جزئي** | `UI/Settings/SettingsScreen.cs` موجود · **اللغة ناقصة** (نفس بند ١٦) |
| ١٢ | هوية لاعب · لوبي · كود أوضة · إعادة اتصال | **جزئي** | `Auth/AuthService.cs` · `Net/NetLobby.cs` · `Net/ReconnectManager.cs` · `RoomCode` في `LobbyManager`/`MainMenuManager` |

### الدرجة ج — الباقي
| # | البند | الحالة المقيسة | الدليل |
|---|---|---|---|
| ٥ | انفنتوري وشنطة وattachments وسكوبات | **جزئي** | `InventoryCore` موجود · `Attachment` ذكر واحد (`choices/PlayerChoices.cs`) · `Scope` في `SniperWeapon`/`ItemCatalog` — منظومة اتاتشمنت كاملة **ناقصة** |
| ٦ | قنابل وmelee | **جزئي** | `Combat/Grenade.cs` + `GrenadeThrower.cs` موجودين · **صفر melee** |
| ٧ | عربيات | **موجود** | `BattleRoyale/vehicles/` ٤ + `Vehicles/` ٧ |
| ٨ | صناديق لوت وأبواب تتفتح | **جزئي** | `Door` مذكور في `World/HouseBuilder.cs` و`housing/RoomBuilder.cs` · **صفر `LootBox`** |
| ١١ | بروجريشن/رانك/XP/عملة/سكنات/شاشة إحصائيات | **جزئي** | `ProgressionService` · `ServerWallet` · `MatchStatsTracker` · `ResultsHero` — **الرانك والسكنات ناقصين** |
| ١٣ | موسيقى وأمبينس وخطوات وتعصير وإصابات | **جزئي** | `Managers/AudioManager.cs` · `Feel/CombatAudio.cs` · `WeatherSystem` — **الخطوات والتعصير (juice) محتاجين قياس** |
| ١٤ | مابات متعددة وليل/نهار ومية | **جزئي** | `maps/MapCatalog.cs` · `weather/WeatherSystem.cs` · `Water` مذكور في `World/TerrainField.cs` فقط |

**قاعدة الترتيب:** أ قبل ب قبل ج. ومفيش بند يتقفل من غير دليل ملف أو لوج.

### رن #57 · `53205179643` · كوميت 5ee500e · **فشل** · ١١ دقيقة ١٢ ثانية (٢١:٥٢:٣٢Z → ٢٢:٠٣:٤٤Z)
- **٢ موقع فريد** (كان ٢٨). الاتنين CS0433 في مجمّع الـEditor بس — يعني مجمّعات التشغيل كلها صرّفت.
- `Inventory/Editor/ItemCollectionDrawer.cs(7,34)` — `ItemCollection` في Assembly-CSharp و`Reshyl.Inventory`.
- `Vendor/Loot/Editor/LootSimulatorWindow.cs(36,42)` — `ILootTable` في Assembly-CSharp و`LRT.Smith.Loot`.

**تصحيح للسبب المعلن:** النوعين **مش في النطاق العام**. المقيس: `_Project/Scripts/Inventory/ItemCollection.cs` بيعرّف `namespace Reshyl.Inventory`، و`_Project/Scripts/Loot/ILootTable.cs` بيعرّف `namespace LRT.Smith.Loot` — **نفس النطاق ونفس الاسم بالحرف**، والملفين **متطابقين بالبايت** مع نسخة الباكدج (`diff` = فاضي). يعني المشكلة مش نطاق عام، المشكلة نسخة مكررة من نفس النوع في مجمّعين.

**الإصلاح (بدون لمس الباكدج وبدون مسح نوع):** المشكلة كانت في **مجمّع الـEditor** بس لأنه بيشوف المجمّعين. فكل ملف Editor اتعمله asmdef بيشوف مصدر واحد:
- `Assets/Vendor/Loot/Editor/LRT.Smith.Loot.Editor.asmdef` → `references: ["LRT.Smith.Loot"]`، `includePlatforms: ["Editor"]` → `ILootTable`/`ILootSystem`/`LootSystemExtensions` كلهم من الباكدج، مفيش Assembly-CSharp في المدى.
- `Assets/_Project/Scripts/Inventory/Editor/Awlamy.Inventory.Editor.asmdef` → `references: ["Reshyl.Inventory"]` → `ItemCollection` من الباكدج.
- اتأكدت إن الملفين مش بيستعملوا أي نوع من كودنا (صفر `using Awlamy.*` فيهم).

## 2027-01-02 — تكرار أنواع الباكدج جوّه شجرتنا (مسجّل، مش هيتنقل دلوقتي)
كودنا شايل **نسخة متطابقة بالبايت** من أنواع الباكدج، في نفس النطاق:
| ملف عندنا | نظيره في الباكدج | الحالة |
|---|---|---|
| `_Project/Scripts/Inventory/ItemCollection.cs` | `Vendor/inventory/Runtime/ItemCollection.cs` | `diff` فاضي · نفس `namespace Reshyl.Inventory` |
| `_Project/Scripts/Loot/ILootTable.cs` | `Vendor/Loot/Runtime/ILootTable.cs` | `diff` فاضي · نفس `namespace LRT.Smith.Loot` |
- مش بيتنقلوا دلوقتي. **الحل الدائم:** أرشيف زي `parachute` (نقل لـ`Vendor~`) **بعد** ما البناء يبقى أخضر، لأن نقلهم بيغيّر أي مجمّع بيشوف النوع.
- لحد ساعتها، التصادم ممنوع يظهر في الكود الجديد: أي ملف Editor بيستعمل أنواع الباكدج لازم يكون في asmdef بيشوف مصدر واحد (زي ما اتعمل في `LRT.Smith.Loot.Editor` و`Awlamy.Inventory.Editor`).

### رن #58 · `53207237483` · كوميت 50de72f · **فشل** · ٨ دقايق ٢٩ ثانية (٢٢:١٠:٠٨Z → ٢٢:١٨:٣٧Z)
- **٣ مواقع فريدة** (كان ٢). كلهم في `Assets/Editor` (مجمّع Assembly-CSharp-Editor):
  - `ItemDefinitions.cs(43,54)` و`(46,52)` — CS0433 `Item` في Assembly-CSharp و`Reshyl.Inventory`.
  - `NakamaSelfTest.cs(21,53)` — CS0246 `NakamaConfig` (الكلاس في `namespace Awlamy.Net` والملف مكنش مستورده).
- **السبب الجذري للـCS0433:** `Assembly-CSharp-Editor` بياخد **auto-reference** لكل asmdef، فبيشوف نسختين من نفس النوع. الـasmdef اللي عملته حل مشكلة ملفين بس؛ أي ملف Editor تاني بيلاقي نفس التصادم — وده اللي حصل.
- **الإصلاح:** `autoReferenced: false` على `LRT.Smith.Loot.asmdef` و`Reshyl.Inventory.asmdef` — بكده مفيش **أي** كومبايل بيشوف النسختين. اللي محتاج الباكدج بياخده بـreference صريح (`Reshyl.Inventory.Editor` بالـGUID، و`LRT.Smith.Loot.Editor` و`Awlamy.Inventory.Editor` بالاسم). مفيش مسح ومفيش لمس لمحتوى الباكدج.
- `NakamaSelfTest.cs`: اتضاف `using Awlamy.Net;`.

## 2027-01-02 — رن #59: التصريف عدّى ✅ (أول مرة)
- جوب `compile` **success** · ٢٢:٢٤:٤١Z → ٢٢:٤١:٢٣Z = **١٦ دقيقة ٤٢ ثانية** · كوميت `8e58bf5`.
- جوب `build` بدأ بعده على طول (٢٢:٤١:٣٧Z) — ده أول رن بيوصل لبناء APK.
- **تصحيح مهم:** جوب `build` بيعتمد على `compile` بس (`needs: compile`). `gates` **workflow منفصل تمامًا** ومش شرط لأي جوب في `unity-build.yml` — فحمرته مش بتوقف البناء.

### `gate/sec_secrets.py` — تصحيح تصنيف مفتاح Firebase
- **قبل:** مفتاح `google_api_key` في `Assets/google-services.json` كان بيتحسب تسريب → `فحص المشروع` في جوب `gates` أحمر.
- **بعد:** المفتاح بقى **INFO** (مفتاح عميل بيتحط في كل APK بالتصميم؛ الحماية تقييده في GCP مش إخفاؤه). `private_key` وservice-account لسه **FAIL**.
- **القياس بعد التطبيق:** `SEC_GATE files_read=8347 fails=0 uncertain=1 status=PASS` · ٥ سطور INFO للمفتاح.
- `google-services.json` فيه ٥ عملاء: `com.awlami.app` · `com.awlami.honda` · `com.awlami.network` · `com.awlami.t.cash` · **`com.awlamy.zone`** — والأخير هو `applicationIdentifier.Android` في `ProjectSettings.asset`. يعني إعداد فايربيس للباكدج الصح موجود.

### جوب `gates` كان بيعلّق (٧ رنز واقفين على نفس الخطوة)
- العَرَض: #70–#76 كلهم واقفين على جوب «سجل العيوب بالأرقام» خطوة `register` (من ٢٢:١٠Z لحد ٢٢:٤٨Z = ٣٧+ دقيقة).
- **مش concurrency:** `gates.yml` مفيهاش بلوك `concurrency` أصلاً، وكل رن `created_at == run_started_at` (صفر انتظار في الطابور).
- السبب المقيس: `tools/sweep.py` → `rule_dead_code` كان بيعمل **regex جديد لكل نوع × كل ملف** (~٣٠٠٠ نوع × ١٠١٢٢ ملف). اتعمل عليه faulthandler dump ووقّف جوه `re.search` سطر ٢٤٨.
- الإصلاح: فهرس واحد بدل الملايين — كلمات كل ملف `.cs` في `set`، وكل نصوص المشاهد في blob واحد. نفس النتيجة (`\bName\b` = مطابقة كلمة).
- **القياس:** قبل >١١٥ ثانية (وقطعته) · بعد **٧٠.٦ ثانية** على نفس الشجرة.
- ملاحظة: `tools/register_scan.py` نفسه ~١٠٠ ثانية (فحص GUID مكرر على ١٠ آلاف ملف) — مش معلّق، بس بطيء. يتسجّل.

### رن #59 · `53208988288` · كوميت 8e58bf5 · **فشل في build** · التصريف عدّى (١٦د٤٢ث) · build ١٥د١٥ث
- الخطوة الفاشلة: `build` · **٨ «Run game-ci/unity-builder@v4»** · ٢٢:٤٥:١٧Z → ٢٢:٥٦:٥٢Z. `device` اتخطّى.
- الخطأ الحرفي:
  `Library/PackageCache/com.unity.external-dependency-manager@2.1.1/Editor/EDMResolverSettings.cs(19,37): error CS0234: The type or namespace name 'ProjectSettings' does not exist in the namespace 'Google'`
  وبعدها `error CS0122: 'ProjectSettings' is inaccessible due to its protection level`، وبعدهم `Error building Player because scripts have compile errors in the editor`.
- **السبب:** `Google.ProjectSettings` معرّف جوه `Assets/PlayServicesResolver/Editor/Google.VersionHandlerImpl_v1.2.89.0.dll` (٧ إشارات بـ`strings`)، والـ`.meta` بتاعه كان `Editor: enabled: 0` — يعني الـDLL مطفّي في المحرر، ومجمّع EDM.Editor مش لاقي النوع.
- **الإصلاح ١:** `Google.VersionHandlerImpl_v1.2.89.0.dll.meta` → `Editor: Editor` → `enabled: 1`. مفيش نسخة تانية من الـImpl في الشجرة فمفيش تكرار متوقع.

### `Assets/Editor/InputSetup.cs` — ملف إدخال بايظ كل بناء
- الخطأ الحرفي: `Could not parse input actions in JSON format from 'Assets/Resources/AwlamyControls.inputactions' (System.ArgumentException: JSON parse error: Invalid value.` + `CreateAsset() should not be used to create a file of type 'inputactions'`.
- **السبب:** سطر ٥٢ كان `AssetDatabase.CreateAsset(asset, Path)` — بيكتب الملف كـScriptableObject مش كـJSON، فالـ`InputActionImporter` بيرفضه.
- **الإصلاح ٢:** `System.IO.File.WriteAllText(Path, asset.ToJson())` + `AssetDatabase.ImportAsset(Path, ImportAssetOptions.ForceUpdate)` + `Refresh()`.

## ٢ يناير ٢٠٢٧ — سجل الرنات

| # | الرن | الكوميت | النتيجة | السبب |
|---|---|---|---|---|
| 65 | 53220223158 | 3c50a0d | فشل | `bash: line 5: /apksigner: No such file or directory` — `BT` فاضي في بوابة التوقيع (arm64 + x86_64) |
| 66 | 53226428930 | 89b3800 | **ملغي** 01:26:54Z | اتلغى من بره الوركفلو بعد ١٧ د في جوب `build`. الـAPI مفيهاش `cancelled_by` |
| 67 | 53227034000 | 1d5e4d9 | **ملغي** 01:07:19Z | اتلغى بعد ٢ ثانية من إنشاء #68 — رن منتظر في نفس الـconcurrency group |
| 68 | 53227266615 | 556c9fc | **ملغي** بأمر المشرف | اتلغى عشان #69 يبقى النسخة الصح |
| 69 | — | (هذا الكوميت) | — | كل الأكشنات Node 24 + matrix ستة |

## قاعدة ٢٠٢٧-٠١-٠٢ — الملف اليتيم

**ملف جديد مايتحسبش مقفول غير لما يبقى له مستدعي.** وجود الملف في `Assets/` مش دليل إنه شغال — لازم يكون فيه سطر بينداه، أو `[RuntimeInitializeOnLoadMethod]` جواه، أو مكوّن متسجل في سين.

الفحص قبل قفل أي بند:
```
grep -rn "ClassName" Assets --include=*.cs --include=*.unity --include=*.asset | grep -v "ClassName.cs"
```
لو النتيجة فاضية → البند مفتوح، مهما كان الكود سليم.

اتطبق على ٧ ملفات: `AnalyticsService` · `AppUpdateGate` · `PingWheelUI` · `DeathBoxSpawner` · `MovementTuning` · `HealStrategy` · `ShieldRechargeStrategy`.

## أوبجكتات LFS ناقصة — قرار ٢٠٢٧-٠١-٠٢

٨ ملفات مؤشراتهم في الريبو ومحتواهم **مش موجود لا محليًا ولا على السيرفر** (`git lfs push --all origin` بيرجّعهم `(missing)`، و`git lfs fsck --pointers` بيقول OK). الملفات على القرص ١٣٠–١٣١ بايت = مؤشرات، مش أصول.

| الملف | الحجم (بايت) | الوظيفة | السبب |
|---|---|---|---|
| `Photon/…/Stylized city/Models/car_1.FBX` | ٣٥٩٬٤٨٩ | عربية ديمو `DemoSlotRacer` | حزمة Photon PUN demo — المحتوى مش موجود |
| `…/car_3.FBX` | ٣٣١٬٣٧٨ | نفسها | نفسها |
| `…/car_4.FBX` | ٣١١٬٤٤٠ | نفسها | نفسها |
| `…/hamvee.FBX` | ٣٢٠٬٧٩٦ | نفسها | نفسها |
| `…/tree_1.FBX` | ١١٣٬٣٨٦ | شجرة ديمو | نفسها |
| `…/tree_6.FBX` | ١١٢٬٢٦٤ | شجرة ديمو | نفسها |
| `…/bush1.FBX` | ٣٩٬٢٩٥ | شجيرة ديمو | نفسها |
| `StarterAssets/TutorialInfo/Icons/ReadMeImg.PNG` | ٢٣٠٬٣١٣ | أيقونة شاشة تعليمية | حزمة StarterAssets |

**الإجمالي ١٬٨١٨٬٣٦١ بايت (~١٫٧٣ ميجا).** ولا واحد منهم داخل في بناء اللعبة — كلهم ديمو/تعليمي.

**القرار:** بوابة LFS في `unity-build.yml` بتتخطاهم **بالاسم الكامل** بس، وبأي أوبجكت ناقص جديد البناء بيقف. البوابة **مش متشالة**، ومفيش ملف اتمسح. لو رجع الأصل من kenney.nl، التخطي يتشال والبوابة تتشدد تاني.

## رنز ٢٠٢٧-٠١-٠٢ (بعد إصلاح الرخصة)

| الرن | الكوميت | النتيجة | السبب |
|---|---|---|---|
| 53235079674 | 734af9c | **فشل** — جوب `compile`، ٧د ٣٤ث | ٩٢× `error CS1003` في `Loot/LootTable.cs` سطور ٩٣ · ٩٦ · ٩٨ — تنصيص مش مهرّب (`"1x HCOG "Classic""`). الرخصة كانت سليمة: المحاولة التانية بالـulf نجحت وترجمت ٦٠ ثانية. |
| 53234677377 | 3aa74ab | **ملغي** | ألغيته بأمر الأب قبل ما يخلص — كان من غير أي طريقة تفعيل. |

## ترقيع ١٢ — رفع أساس مدرسة الكود (اتصلح)

| البند | التفاصيل |
|---|---|
| الترقيع | `e42a1be` رفعت أساس `debug_log` ٧٨٢→٧٨٥ و`camera_main` ٢٥→٢٦ عشان البوابة تعدّي |
| السبب | لوجات إقلاع زودتها أنا في `AwlamyBoot`، وتعليق فيه لفظ `Camera.main` |
| التصحيح | الأساس رجع **٧٨٢ · ٢٥** بالظبط. اللي اتحرك هو الكود: دمجت لوجين lootcontainer في واحد، شلت لوج `movement_tuning` (مكرر مع `MOVE_TUNE_*`)، وأعدت صياغة التعليق |
| الحالة | اتصلح — `gate_exit=0` بالقياس |

### رنز ٢٠٢٧-٠١-٠٢ (تكملة — بعد إصلاح الرخصة)

| الرن | الكوميت | النتيجة | السبب المقيس من اللوج |
|---|---|---|---|
| 53236017585 | 0553520 | **فشل** — جوب `compile` | `BattlePassService.cs(93,14): error CS0102` (تعريف مكرر لـ`Save`) + `DeathBox.cs(259,24): error CS0246` (`Item` ناقص `using Reshyl.Inventory`) |
| 53236511052 | cca8e46 | **فشل** — جوب `فحص المشروع` | `بوابات مدرسة الكود زادت: debug_log` |
| 53236536933 | cbca319 | **فشل** — جوب `فحص المشروع` | `بوابات مدرسة الكود زادت: debug_log` |
| 53237184619 | db92ac6 | **فشل** — جوب `فحص المشروع` | `بوابات مدرسة الكود زادت: debug_log` |
| 53237192550 | db92ac6 | **فشل** — جوب `compile` | `بوابات مدرسة الكود زادت: debug_log` |
| 53237327708 | 3213f4b | **فشل** — جوب `فحص المشروع` | `بوابات مدرسة الكود زادت: debug_log` |
| 53238208434 | 2ab9108 | **فشل** — جوب `فحص المشروع` | `بوابات مدرسة الكود زادت: debug_log` |
| 53238349158 | 2ab9108 | **فشل** — جوب `compile` | `بوابات مدرسة الكود زادت: debug_log` |
| 53238935582 | e42a1be | **فشل** — جوب `فحص المشروع` | `gates5`: ١. كود FAIL · ٤٧ مخالفة · ٣. ويب FAIL · ١ مخالفة (خروج ١) |
| 53238936463 | e42a1be | **فشل** — جوب `compile` | `gates5`: ٤٧ كود · ١ ويب · ٣ تطبيق → `set -euo pipefail` وقّف الخطوة، فالبناء اتخطّى. بواباتي عدّت: `cs_debug_log 785=785 ok` · `yaml_shell bad=0` |
| 53239246539 | 1c819d3 | **فشل** — جوب `فحص المشروع` | `gates5`: ١. كود FAIL · ٤٧ مخالفة · ٣. ويب FAIL · ١ مخالفة |
| 53239669780 | 8212536 | **شغال** | أول رن بعد بوابات v3 (خروج ٠) + `build/` من أول خطوة |

## عيب مؤسسي — البناء مش بيشتغل على push (اتصلح)

| البند | التفاصيل |
|---|---|
| العيب | `unity-build-android` كان `workflow_dispatch` بس. كل الكوميتات من `b6c4f30` لـ`1e780a3` محدش بناها، وأنا كنت ببلّغ «اتدفع» وأنا فاكر إنه بيتبني |
| الدليل | `GET /actions/workflows/475737173/runs` رجّع ٨ رنز كلهم `workflow_dispatch` — ولا واحد `push` |
| الحل | `on: push: branches: [main]` على `unity-build.yml`، و`build-farm.yml` كمان |
| زيادة | مزرعة بناء `build-farm.yml`: مصفوفة `arm64` + `x86_64`، كل وظيفة بترفع أثرها بـ`if: always()`، و`farm-status` بيجمع `build/farm-status.json` + `build/farm.html` |
| الحالة | اتصلح — الكوميت اللي شايل التغيير مسجّل تحت |

## طريق رسمي — أوامر المستشار

أمر المستشار → الوكيل صاحب صلاحية الريبو ينفذه على `consultant-run.yml` (كوميت `ea4c939`).
مفيش مفاتيح جديدة للمستشار، ومفيش صلاحيات كتابة على الريبو من عنده.

## قاعدة البوابات (أمر المالك — ٢٠٢٧-٠١-٠٢)

> «البوابة الحقيقية هي أداة رسمية بتشتغل وبتخرج بكودها. البوابة المكتوبة باليد اللي بتخرج صفر دايمًا تتشال — لأنها بتطمن من غير ما تقيس.»

| البند | التفاصيل |
|---|---|
| الحالة المؤقتة | `wiring gate` كل أمر جواه `\|\| true` — ده **زينة مش بوابة**، ومقبول بس لحد ما البناء يوصل ويطلّع APK |
| بعد أول APK | البوابة تبقى أداة رسمية واحدة: يونتي يترجم + `aapt`/`apksigner` يقرأوا الـAPK |
| المرفوض | أي بوابة يدوية تخرج صفر دايمًا وتفضل في مسار البناء |

## ترجمة حقيقية — ٢٠٢٧-٠١-٠٢

| الملف | الفرع | الرن | النتيجة | الدليل |
|---|---|---|---|---|
| `RankedService.cs` → `Assets/_Project/Scripts/BattleRoyale/ranked/` | `compile/ranked-currency` (`9bf9eb5`) | 53241076148 | **سليم** — صفر خطأ منه | الرن رجّع ١٤ خطأ فريد، **نفس الـ١٤ الموجودين قبل إضافة الملفين بالحرف ونفس السطور** |
| `CurrencyService.cs` → `Assets/_Project/Scripts/Economy/` | نفس الفرع | نفس الرن | **سليم** — صفر خطأ منه | نفس الدليل |
| `IapService.cs` | — | — | **مش مترجم** | الملف مش عندي؛ النسخة اللي عند الأب قديمة قبل الإصلاح |

**الترجمة هي الحكم، مش القراءة.** الملفين دول اتفحصوا قراءة بس من مدير اللعبة، والترجمة أكدت إنهم سليمين.

### أول ١٤ خطأ ترجمة حقيقي (رن 53240531073 على `ac5d85b`)
| الملف | السطر | الكود | السبب |
|---|---|---|---|
| `Core/AppUpdateGate.cs` | 62 · 69 | CS1061 · CS0021 | `IEnumerable<IApiStorageObject>` بيتعامل كمصفوفة |
| `Net/DataService.cs` | 100 · 110 | CS1061 · CS0021 | نفس السبب |
| `Core/AwlamyBoot.cs` | 59×2 · 66 · 68 · 78 | CS0176 | `NetworkManager.startPositions` عضو static |
| `Core/CrashReporter.cs` | 116 | CS1061 | `UnityEngine.CrashReport` مفيهاش `stackTrace` |
| `Net/LeaderboardService.cs` | 61 · 66 | CS0029 | `string`→`long` و`string`→`int` ضمني |
| `Zone/ZoneController.cs` | 109 · 121 | CS0246 · CS0103 | `MatchBuildSettings` و`NetBridge` — ناقص `using Awlamy.Core` و`using Awlamy.Net` |

اتصلحوا في `bd628cd` · `8fe1f17` · `d7c3f3a` · `cdded27` · `51748c4`.

### سطور الرنز ٢٠٢٧-٠١-٠٢ (تكملة ٢)

| الرن | الفرع/الكوميت | النتيجة | السبب المقيس |
|---|---|---|---|
| 53239986991 | main bcc4be5 | **ملغي** | مجموعة كونكرنسي واحدة `unity-build` — جيت هب ألغى المستني |
| 53239987015 | main bcc4be5 | **فشل** | وظيفة `farm` (استدعاء `uses` + matrix) ما اتولدتش — `jobs=0` |
| 53240284890 | main a2c0c5a | **فشل** | نفس السبب: `jobs=0`، `farm-status` بس اللي اشتغل |
| 53240364019 | main 8c4e23e | **فشل** — `unity build` | ١٥٦ سطر `error CS` — أولها `DataService.cs(100,40) CS1061` |
| 53240411720 | main 8ea39c2 | **فشل** — `unity build` | ١٥٦ سطر `error CS` — نفس أول خطأ |
| 53240490156 | main 355a1a9 | **فشل** — `unity build` | ١٦٩ سطر — أولها `LeaderboardService.cs(61,29) CS0029` |
| 53240852368 | main f78ae16 | **فشل** — `unity build` | ١٦٨ سطر — نفس أول خطأ |
| 53240531073 | main ac5d85b | **فشل** — `unity build` | ٢٨ سطر · **١٤ خطأ فريد** (الجدول فوق) · `GATE unity_exit=1 method=ulf` — الرخصة عدّت |
| 53241076148 | compile/ranked-currency 9bf9eb5 | **فشل** — `unity build` | ١٤ خطأ فريد، **نفسهم بالحرف** → الملفين المضافين سليمين |

## رخصة يونتي — مقعد واحد (اتصلح بالقفل)

> رخصة يونتي مقعد واحد — أي ترجمتين متزامنتين بترمي الرخصة والتانية تفشل بـ`No license activation found`.

| البند | التفاصيل |
|---|---|
| الدليل | `53242502863` · `53242126625` · `53242466304` — التلاتة `cs_total=0` و`GATE unity_exit=1 method=ulf` ثم `license_attempt=2 method=credentials` ثم `No valid Unity Editor license found` |
| المقابل | `53240531073` بنفس الـ`ulf` **نجح** في الرخصة وترجم — الفرق إنه كان الرن الوحيد الشغال |
| الحل | `concurrency: {group: unity-license, cancel-in-progress: false}` على **جوب** `compile` — الجوبات بتصطف، مفيش إلغاء |
| اللي اتساب | مجموعة الوركفلو `unity-build-${{ github.run_id }}` زي ما هي — مفيش إلغاء على مستوى الرن |

## رخصة يونتي — القاعدة الكاملة (أمر المالك)

> رخصة يونتي: مقعد واحد + كل حاوية = جهاز جديد. لازم طابور + إرجاع الرخصة + `.ulf`.

| الطبقة | الحل | الحالة |
|---|---|---|
| التزامن | `concurrency: {group: unity-license, cancel-in-progress: false}` على جوب `compile` | مثبّت (`96245c6`) |
| إرجاع المقعد | خطوة `return license` بـ`if: always()` آخر الجوب — `Unity -returnlicense` | مثبّت (هذا الكوميت) |
| التفعيل | `.ulf` في `secrets.UNITY_LICENSE` هو **الأساسي** (`license_attempt=1 method=ulf`)، وبيانات الدخول احتياطي | موجود من قبل |
| المصدر | GameCI: «every container rebuild looks like a brand new machine to Unity's licensing service» | — |

## رخصة Personal — مفيش .ulf خالص (تصحيح جذري)

> توثيق GameCI: «Personal: UNITY_EMAIL + UNITY_PASSWORD — Online activation. Personal cannot use `.alf` / `.ulf` at all.» · Pro/Plus: `UNITY_SERIAL`.

| البند | التفاصيل |
|---|---|
| الغلط | الوركفلو كان **بيبدأ** بالـ`.ulf` (`license_attempt=1 method=ulf`)، والرخصة Personal. طريقة مش مسموحة، وبتسيب حالة بايظة قبل المحاولة الصح |
| الدليل | `license_attempt=1 method=ulf` → `unity_exit=1` → `attempt=2 method=credentials reason=ulf_failed` → `No valid Unity Editor license found` في ٦ رنز |
| الرقم | **رن واحد من عشرة** نجح (`53240531073`) — الباقي كان بيحاول بالطريقة الغلط |
| الإصلاح | مسار `.ulf` اتشال بالكامل (`UNITY_LICENSE` مش بيتقرأ)، التفعيل أونلاين بالإيميل والباسورد بس · `return license` سايب · الطابور سايب |

## قاعدة الدفعات — رن واحد لكل دفعة (أمر المالك)

> كل كوميت بيفتح رن = هدر. الدفعة تتجمع، والوسطاني `[skip ci]`.

| البند | التفاصيل |
|---|---|
| المشكلة | ٣ كوميتات إصلاح = ٣ رنز كاملة (~١٠ دقايق لكل واحد) = ٣٠ دقيقة في الطابور بدل ١٠ |
| القاعدة | كوميتات الإصلاح الوسطانية رسالتها فيها `[skip ci]` · كوميت واحد أخير فيه كل الإصلاحات هو اللي يفتح الرن |
| القياس | رنز #89 · #90 · #91 كانوا شغالين في نفس الوقت على نفس الرخصة |

## الرخصة — الـ.ulf هو الحل المقيس (قرار المالك)

| الطريقة | الرن | النتيجة |
|---|---|---|
| `.ulf` أساسي | 53240531073 | **نجح** — ترجم وطلع ١٤ خطأ CS |
| أونلاين (إيميل+باسورد) | 53244096026 | **فشل** — `Code 404 · Found 0 entitlement groups and 0 free entitlements` |
| `.ulf` مع رنز متزامنة | 53242502863 · 53242126625 · 53242466304 | فشل — المقعد مشغول (مش عيب الـulf) |

القاعدة: **الـ`.ulf` أساسي** · الطابور `unity-license` · `return license` بـ`if: always()`. لو الـ`.ulf` فشل **مع** الاتنين دول، الحل الوحيد `UNITY_SERIAL`.

### سطور الرنز (تكملة ٣)

| الرن | الكوميت | النتيجة | السبب المقيس |
|---|---|---|---|
| 53242126625 | 51748c4 | فشل — `unity build` | رخصة: `No valid Unity Editor license` · `cs_total=0` |
| 53242466304 | 58f14b7 | فشل — `unity build` | رخصة · `cs_total=0` |
| 53242502863 | compile/iap 26d5eb4 | فشل — `unity build` | رخصة · `cs_total=0` · `IapService` ما اترجمش |
| 53242830004 | c29abf6 | فشل — `unity build` | رخصة · `cs_total=0` |
| 53243606563 | 96245c6 | فشل — `unity build` | رخصة |
| 53244006656 | 31aec07 | ملغي | استُبدل برن أحدث |
| 53244096026 | 30d1cef | فشل — `unity build` | **أونلاين**: `Code 404 · 0 entitlement groups` · `cs_total=0` |
| 53245184500 | 7a5e6bb | ملغي | استُبدل |
| 53245253555 | 3c7079f | فشل — `unity build` | أونلاين (قبل رجوع الـulf) · `cs_total=0` |

### سطور الرنز (تكملة ٤) — ٢ يناير، فرع `ci/security-actions`

| الرن | الكوميت | النتيجة | السبب المقيس |
|---|---|---|---|
| 53262775594 | d0f9af0 | نجح — `security` | codeql-csharp · gitleaks · dependency-review كلهم success |
| 53262775636 | d0f9af0 | فشل — `فحص المشروع` / خطوة «بوابات مدرسة الكود» | `cs_debug_log 808 > 782` · `cs_public_fields 637 > 628` · `cs_find_object 44 > 39` · `cs_long_functions 26 > 25` — كلها كود اتضاف في c7b59e0 و052299c وf49ac7a |
| 53262775613 | d0f9af0 | لسه شغال | — |
| 53264066289 | 8ffab16 | نجح — `security` | التلاتة success |
| 53264066310 | 8ffab16 | **نجح — `فحص المشروع`** | بعد الإصلاح: `cs_debug_log 778/782 improved` · `cs_public_fields 628/628 ok` · `cs_find_object 39/39 ok` · `cs_long_functions 25/25 ok` · `cs_long_files 9/9` · `cs_camera_main 25/25` |
| 53264161692 | 66e54b5 | نجح — `build-farm` | تجميع حالة، مش بناء |

**إصلاح 8ffab16:** `Mark.I` بدل `Debug.Log` المتفرق (Core/Mark.cs) · `FindFirstObjectByType` بدل `FindObjectOfType` · خصائص بدل الحقول العامة في IapService · تقسيم `PlayMarkers.Start` لـ٣ دوال · `ResultsBootstrap` بقى MonoBehaviour ومربوط في `Results.unity` بـGUID a2b6f4a7e7814bf59e206ce8c0c32ba9. الأساس ما اترفعش ومفيش ملف اتمسح.

## بوابة ما قبل البناء (٢ يناير ٢٠٢٧)

| العنصر | المكان | القياس |
|---|---|---|
| أرقام المستند (فيزياء/رياضيات) | `tools/verify-numbers.sh` + `.py` | `GATE PASS` للاتنين على `ff51d15` |
| شكل الأزرار | `gate/u_button_skin.py` | `GATE btn_total=19 real=19 builtin=0 no_sprite=0` |
| التوصيل | `gate/u_wiring.py` → `tools/local-gates.sh --prebuild` | pass → exit 0 · سكربت مكسور → `GATE prebuild_gates fail=1` وexit 1 |

`unity-build.yml` بينادي `gate/u_wiring.py` كبوابة بتوقف البناء، فالبوابتين بقوا جوه المسار ده من غير أي تعديل على ملف وركفلو.

## قاعدة (٢ يناير ٢٠٢٧): الرنز اللي بتتلغي هي اللي مستنية

`unity-build.yml:68-70` فيه `concurrency` على مستوى الجوب باسم `unity-license`. GitHub بيسمح بجوب **واحد pending** في المجموعة، فأول ما جوب جديد يدخلها بيلغي اللي مستني.
**الدليل:** عدد خطوات الجوب هو الحكم — الجوب اللي `steps=0` مات قبل أول خطوة (كان مستني)، واللي شغال بيعرض خطواته.
**القاعدة:** مفيش تعديل على الوركفلو. التشغيل = **رن واحد في المرة**. والريبو public فمفيش سقف دفع.
| 53279361303 | a0413ff (feat/furniture) | **فشل — build(arm64) الخطوة ١٢** | compile success · build فشل عند `game-ci/unity-builder@v6`: الرخصة رجعت (`Successfully returned the entitlement license`) وبعدها `Docker run exited with code 1` من غير سطر `error CS` ولا `No space`. السبب لسه مش مسمّى. |
| 53284107043 | 8fa6874 | شغال | ٢٠ خطوة في compile |
| 53284219839 · 53284351266 | af2bd49 · 79f5cef | **اتلغوا** | `steps=0` — كانوا مستنيين على مجموعة `unity-license`، والجوب الأحدث دخل فشالهم |

## قواعد اتقفلت (٢ يناير ٢٠٢٧)
- **مفيش إلغاء ومفيش دفع إلا بعد قراءة الحالة في نفس اللحظة.** أي رن `in_progress` بيتساب.
- **الملفات اللي تتنقل في التنضيف أصول بس** (صور · موديلات · مشاهد). أي `.cs` يفضل مكانه، وتكرار الكود يتصلح بالكود مش بالنقل — النقل كسر `CS0246` مرتين (ItemData · Inventory).
- **الأثاث القديم ميتشالش من الريبو** — يتشال من المانيفست/المشهد بس.
- **قاعدة:** قبل أي `git add -A` — `git status --short | grep -E '^\s*M.*\.github/'` ولو فيه ملف وركفلو متعدّل يتشال من الكوميت. الدفع بيترفض: `refusing to allow a PAT to update workflow ... without workflow scope`.
- **قاعدة:** أي اسم نوع/خاصية من كلام أي حد يتأكد من الـAPI قبل ما يدخل كود. `ModelImporterAnimationType.Humanoid` مش موجودة — الصح `.Human` (CS0117 · رن 53287197308).
- **2027-01-02 · رن 53322943712 (d74c72d):** build ✓ · release-gate ✗ ٦/١١ (٥ التوقيع مش مقيس · ٦–٩ مفيش logcat). APK vc439 نُشر build-439. مفيش تشغيل جهاز ⇒ صفر سطور UI_GATE/UIDUMP/DEVICE_FPS.
- **2027-01-02 · استثناء G0:** `Assets/StarterAssets/TutorialInfo/Icons/ReadMeImg.PNG` (oid `fbb2202154cd755f85ca729ff8e64566f57bcbc4b1af735c0cba2b7d181826cf`) — أوبجكت LFS مش موجود على السيرفر (404)، والكوميت الوحيد اللي بيشاور عليه (`1f1f131`) فيه pointer بس، ومفيش نسخة غير LFS في التاريخ. صورة README في StarterAssets، مش أصل في اللعبة. **الاستثناء ده قرار الأب (رسالته ٧:٢٠:٤١م: «قراري في LFS: استثني ReadMeImg.PNG من G0… متلمسش») — مش قرار مهند. والملف مايتلمسش ومايتحذفش.**

## ٢ يناير ٢٠٢٧ — دفعات الأصول
- **أثاث:** الأثاث اتنقل للنسخ في `Assets/Vendor/Furniture` (120 fbx · 4.1 ميجا · كوميت `a20d6da`)، والقديم في `Vendor~/AssetsPack/z4/models` (240 ملف · 4.6 ميجا) **سايب زي ما هو، مش داخل البناء** (يونتي بيتجاهل مجلد فيه `~`). **مش هيتمسح** إلا بأمر صريح من مهند.
- **أصول ١:** `a717e39` — 161 ملف · 10,331,748 بايت (88 glb · 55 fbx · 10 jpg · 3 png · 2 hdr · 2 txt · 1 csv) تحت `Assets/Vendor/<المصدر>/`.
- **أصول ٢:** `a20d6da` — 416 ملف · 6,445,735 بايت (292 ogg · 120 fbx · 4 txt) + `SOURCES.csv` مدموج 161 → 577 سطر (إضافة بس، صفر سطر قديم اتمسح).
- **2027-01-02 · ميرور: `NetworkManager has a NetworkIdentity component`** — `Assets/_Project/Scenes/Arena_01.unity` · أوبجكت **`Network`** (fileID `5511223344556677889`) كان عليه ٦ كومبوننتس منهم `NetworkManager` (`…891`) و`NetworkIdentity` (`…893`). ميرور نفسه بيقول إن ده بيعطّل أوبجكت مدير الشبكة. **الإصلاح:** الكومبوننت `…893` اتشال (بلوك 17 سطر + سطر مرجعه من `m_Component`)؛ الأوبجكت والمشهد وباقي الـ4 كومبوننتس زي ما هما — 6 → 5 كومبوننتس، وصفر ذكر متبقي للـfileID في الملف. الدليل قبل: ٣ سطور في لوج رن `53339843823` (17640 · 29511 · 29608).

## ٢ يناير ٢٠٢٧ — المكوّنات الميتة (dead-files-60)
المنهج: قبل أي تحطيط، بحث عن `RuntimeInitializeOnLoadMethod` في كل ملف — اللي بيعمل نفسه وقت التشغيل مش بيتحط (وإلا يبقى نسختين).
- **١٨ مكوّن بيعمل نفسه** — مش محتاجين مكان: منهم `AwlamyCombatHud` و`AwlamyDownedHud` (بيسجّلوا على `sceneLoaded` وبيعملوا الـCanvas بالكود).
- **اتحطوا في مشهد (١٠):** `ResultsHero` → `Results.unity` · `LoadingTips` → `Boot.unity` · `FriendsPanel` · `MissionScreen` · `SupportScreen` · `UpgradeCostPreview` · `GraphicsSplitPreview` · `CharacterLayerPreview` → `Lobby.unity` (الـCanvas موجود) · `ProgressHud` · `ServerTime` → `Arena_01.unity`.
- **لسه (١):** `Vehicles/DemoScripts/CameraFollow.cs` — سكربت ديمو للمركبة، لازم يتحط على جسم مركبة مش على الجذر؛ مفيش مركبة في `Arena_01` حاليًا، فتحطيطه على الجذر هيحرّك الكاميرا غلط.
- **٢٠ خدمة/ستاتيك** (منهم `AuthService` · `UIManager` · `PlayerChoices` · `QueueClient` · `HealStrategy` · `ShieldRechargeStrategy` + ٧ سكربتات إديتور + تست + SO) — دول مش مكوّنات مشهد؛ اللي محتاج تنفيذ بيتنادى من الكود.
- **تكرار — ٢ يناير · رن ١٤٤:** خطوة اسمها «wiring gate (تقارير — مش بوابة)» في `unity-build.yml` فشلت فحوّلت جوب `compile` لأحمر ومنعت البناء كله (جوب `unity build` = skipped). خطوة معرّفة إنها تقرير لازم متوقفش حكم: `continue-on-error: true` أو تنقل بعد خطوة الحكم. **ده نفس فئة عيب سابق** (بوابة تقرير بتحكم). الإصلاح في ملف وركفلو — توكن الوكيل مالوش `workflow` scope، فالتعديل مطلوب من المالك.
- **دَين تقني — ٢ يناير:** **٧ ملفات** لسه بتنادي `UnityEngine.Input` بـ**١٥ موضع** (`UI/PingWheelUI.cs` · `Loot/InventoryUI.cs` · `Feel/RunFeel.cs` · `Vehicles/MotorBike.cs` · `Vehicles/WheelVehicle.cs` · `Combat/GrenadeThrower.cs` · `Drop/PlaneController.cs`). مش عيب دلوقتي: `ProjectSettings.asset:982 activeInputHandler: 2` = Both، فالقديم شغال. الترحيل للـInput System بند لاحق، **مش بيلمس قبل ما اللعبة تتلعب**.
- **2027-01-02 · رن 145 (cb1de71) فشل في `compile`:** `Assets/_Project/Scripts/Net/NetMatchManager.cs(195,43): error CS0019: Operator '!=' cannot be applied to operands of type 'LobbyRoom' and '<null>'`. السبب: `LobbyRoom` **ستْرَكَت** (`NetLobby.cs:22`) و`netmatch-host` كتب `room != null`. الإصلاح: `ResolveHostAddress(room.address)` مباشرة (الغرفة الفاضية = `address` فاضي، ونفس المسار). كوميت الإصلاح: `e1a9a02`.
