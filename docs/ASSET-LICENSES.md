# فهرس رخص الأصول الخارجية

**اتولد من الشجرة نفسها** — أمر واحد: `git ls-tree -r HEAD --name-only | grep -iE 'licen|copying'`.
**الكوميت:** `31aec07` · **التاريخ:** ٢ يناير ٢٠٢٧.

**الرقم:** **١٩** جذر خارجي · **٩** فيهم ملف رخصة · **١٠** من غير ملف رخصة · **٤٣** ملف رخصة موجود في الريبو.

> العمود الأخير بيقول أول ملف رخصة **داخل** الجذر — ومش بالضرورة بتاع الحزمة نفسها (مثال: `Assets/Mirror` أول ملف رخصة فيه هو `Mono.Cecil`، مش ميرور).

| الجذر | ملفات | ملف رخصة | المسار |
|---|---|---|---|
| `Assets/Awlamy` | 103 | نعم | `Assets/Awlamy/BattleRoyale/Vendor/LRTools-LICENSE.txt` |
| `Assets/BigRookGames` | 68 | **مفيش** | — |
| `Assets/Editor` | 42 | **مفيش** | — |
| `Assets/Editor Default Resources` | 37 | **مفيش** | — |
| `Assets/Firebase` | 84 | **مفيش** | — |
| `Assets/Game` | 76 | **مفيش** | — |
| `Assets/GoogleSignIn` | 54 | **مفيش** | — |
| `Assets/Mirror` | 728 | نعم | `Assets/Mirror/Plugins/Mono.Cecil/License.txt` |
| `Assets/Photon` | 968 | نعم | `Assets/Photon/PhotonChat/Demos/Demo Chat/Resources/OpenSans/Apache License.txt` |
| `Assets/PlayFabSDK` | 235 | **مفيش** | — |
| `Assets/Plugins` | 96 | **مفيش** | — |
| `Assets/ProceduralTerrainPainter` | 112 | نعم | `Assets/ProceduralTerrainPainter/_Demo/Textures/_LICENSE.txt` |
| `Assets/StarterAssets` | 250 | نعم | `Assets/StarterAssets/license.txt` |
| `Assets/TextMesh Pro` | 332 | نعم | `Assets/TextMesh Pro/Fonts/License.txt` |
| `Assets/Textures` | 21 | نعم | `Assets/Textures/Weather/LICENCES.md` |
| `Assets/ThirdParty` | 576 | نعم | `Assets/ThirdParty/Kenney/CarKit/LICENSE.txt` |
| `Assets/Vendor` | 1133 | نعم | `Assets/Vendor/Arcade_Car_Physics/LICENSE.md` |
| `Assets/_Project` | 907 | **مفيش** | — |
| `Assets/low-poly-forest-tree-pack` | 194 | **مفيش** | — |

## الجذور اللي مفيهاش رخصة (١٠)

`Assets/BigRookGames` · `Assets/Editor` · `Assets/Editor Default Resources` · `Assets/Firebase` · `Assets/Game` · `Assets/GoogleSignIn` · `Assets/PlayFabSDK` · `Assets/Plugins` · `Assets/low-poly-forest-tree-pack` · `Assets/_Project`

**دي مش مخالفة بحد ذاتها** — Firebase وPlayFab وGoogleSignIn كلهم SDK بترخيص على موقعهم مش في الريبو. اللي **مخالفة** هو اللي ترخيصه مش معروف أصلًا: `low-poly-forest-tree-pack` و`BigRookGames` — دول أصول مشتراة/محملة، وملف الرخصة مش معاهم.

**القاعدة R16.1:** أي جذر من العشرة دول يتكتب جنبه رخصة قبل أي استخدام جديد.
