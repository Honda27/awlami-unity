# وزن المشروع — اللي بيدخل البيلد واللي لأ

**الكوميت:** `31aec07` · **التاريخ:** ٢ يناير ٢٠٢٧ · **القاعدة R18.1.**

## الطريقة

مشاهد البيلد المفعّلة **٥** (من `ProjectSettings/EditorBuildSettings.asset`): `Boot` · `UserNameScreen` · `MainMenu` · `Lobby` · `Arena_01`.
مشيت ورا كل `guid` من الخمسة دول + مجلد `Assets/Resources` بالكامل، جوّه `.unity` و`.prefab` و`.mat` و`.asset`، لحد ما مفيش جديد.

## الرقم

| | ملفات | ميجا |
|---|---|---|
| إجمالي اللي تحت `Assets/` | **٢٬٧٥٨** | **٤٩٥٫٧** |
| **موصول بالبيلد** | **٢٣٠** | **٣٩٫٩** |
| **مش موصول بأي مرجع** | **٢٬٥٢٨** | **٤٥٥٫٨** |

**يعني ٩٢٪ من وزن المشروع مش موصول بمشهد واحد من اللي بيتنشر.**

## أكبر ١٥ حاجة مش موصولة

| ميجا | الملف |
|---|---|
| 95.1 | `Assets/Firebase/Plugins/x86_64/FirebaseCppApp-14_3_0.bundle` |
| 75.3 | `Assets/Firebase/Plugins/x86_64/FirebaseCppApp-14_3_0.so` |
| 63.8 | `Assets/Vendor/Arcade_Car_Physics/DemoScene/LightingData.asset` |
| 21.1 | `Assets/Firebase/m2repository/com/google/firebase/firebase-app-unity/14.3.0/firebase-app-unity-14.3.0.srcaar` |
| 18.6 | `Assets/StarterAssets/ThirdPersonController/Character/Textures/Armature_Arms_Normal.tif` |
| 18.4 | `Assets/Vendor/GameShield/Packages/r1_gameshield.unitypackage` |
| 17.6 | `Assets/StarterAssets/ThirdPersonController/Character/Textures/Armature_Body_Normal.tif` |
| 16.5 | `Assets/StarterAssets/ThirdPersonController/Character/Textures/Armature_Legs_Normal.tif` |
| 15.5 | `Assets/Firebase/Plugins/x86_64/FirebaseCppApp-14_3_0.dll` |
| 11.1 | `Assets/Vendor/GameShield/Unity Game Shield/Assets/DevsDaddy/GameShield/Demo/Assets/Lights/DemoScene/LightingData.asset` |
| 6.5 | `Assets/Mirror/Transports/Encryption/Plugins/BouncyCastle/Mirror.BouncyCastle.Cryptography.dll` |
| 5.1 | `Assets/StarterAssets/ThirdPersonController/Character/Textures/Armature_Body_AlbedoTransparency.tif` |
| 4.7 | `Assets/StarterAssets/ThirdPersonController/Character/Textures/Armature_Arms_AlbedoTransparency.tif` |
| 4.6 | `Assets/StarterAssets/ThirdPersonController/Character/Textures/Armature_Legs_AlbedoTransparency.tif` |
| 2.8 | `Assets/ProceduralTerrainPainter/_Demo/TerrainData/TerrainChunk_0.asset` |

## الحدود — لازم تتقرا

1. **الرقم ده حد أدنى مش حد أقصى**: الصور والموديلات (`.png .jpg .fbx`) مخزنة بـGit LFS، فحجمها في الشجرة **١٣٠ بايت** (pointer) مش حجمها الحقيقي. يعني ٤٥٥٫٨ ميجا دي أقل من الحقيقة.
2. **التحليل ساكن**: بيمشي على الـGUIDs بس. أي حاجة بتتحمّل بالكود (`Resources.Load` — **١٤** نداء · `Instantiate` بالاسم · Addressables · تحميل مشهد بالاسم) مش هتظهر. عشان كده ضفت `Assets/Resources` كله كوصل.
3. **الوزن في الريبو ≠ الوزن في الـAPK.** يونيتي بتشيل اللي مش مستخدم وقت البناء. الرقم ده بيقول «الريبو متخم»، مش «الـAPK كبير». قياس الـAPK محتاج ملف APK (**٠ ملف APK عندي**).

## اللي طلع في الطريق (عيب حقيقي)

`ProjectSettings/EditorBuildSettings.asset` فيه إعداد `com.unity.addressableassets` بيشاور على GUID `65480ff5dace8dc43b322d2b851dcd28`، والـGUID ده ملك `Vendor~/legacy/AddressableAssetsData/DefaultObject.asset` — ومجلد فيه `~` **يونيتي بتتجاهله بالكامل**. والباكدج `com.unity.addressables` **مش في `manifest.json`** (٠).
يعني إعداد اللايف-أوبس في المشروع **مش موجود**؛ اللي موجود إشارة لملف يونيتي مش شايفاه.

**R18.2:** أي إعداد بيشاور على مجلد فيه `~` = إعداد مش موجود. يتشال السطرين دول من `EditorBuildSettings.asset` أو تتركّب الباكدج ويرجع الإعداد في مكان يونيتي شايفاه.
