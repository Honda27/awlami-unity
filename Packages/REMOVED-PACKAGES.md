# باكدجات اتشالت من `manifest.json` — وإزاي ترجع

## `com.playeveryware.eos` 6.3.2 — اتشال ٢ يناير ٢٠٢٧

- **الحجم:** ١٢٩٫٥ ميجا (تاربال من `https://package.openupm.com`).
- **سبب الشيل:** صفر ملف `.cs` في الريبو بيشاور عليه، و`EOS_DISABLE` معرّف في
  `ProjectSettings/ProjectSettings.asset` سطر ٨٥٨ ضمن تعريفات أندرويد — يعني معطّل بالقصد.
  تحميله كان بيخلي كل تصريف محتاج شبكة خارجية عشان باكدج مش مستخدم.
- **الرجوع في سطر واحد:** في `Packages/manifest.json` جوه `dependencies`، زوّد:

```json
"com.playeveryware.eos": "6.3.2"
```

  ولازم معاه ترجع السكوب ريجستري (اتشال هو كمان):

```json
"scopedRegistries": [
  { "name": "package.openupm.com", "url": "https://package.openupm.com",
    "scopes": ["com.playeveryware.eos"] }
]
```

- **السجل:** `register/EVENTS-2027-01-02.md` (سطر ١٥:٢١).

## الباقي اتحوّل تاربالات جوّه `Packages/`

`com.crashkonijn.goap` 3.1.2 · `com.cysharp.unitask` 2.5.12 ·
`com.heroiclabs.nakama-unity` 3.23.0 · `com.svermeulen.extenject` 9.2.0-stcf3

كلهم مسجلين `file:...tgz` في الـmanifest. سبب التحويل: `package.openupm.com` رجّع
`ECONNRESET` في رنّين، والتصريف كان بيقف قبل ما يلمس أي كود.

## نصوص الرخص اللي مكانت جوه التاربالات

`com.cysharp.unitask` 2.5.12 و`com.crashkonijn.goap` 3.1.2 التاربال بتاعهم مفيهوش ملف رخصة،
فنص الرخصة الأصلي اتنزّل من المستودع المصدر وحطّينا جنب التاربال في نفس المجلد:

- `Packages/LICENSE-unity-unitask.txt` — MIT · © 2019 Yoshifumi Kawai / Cysharp, Inc.
  المصدر: https://raw.githubusercontent.com/Cysharp/UniTask/master/LICENSE (١٬٠٩٨ بايت)
- `Packages/LICENSE-goap.txt` — Apache License 2.0
  المصدر: https://raw.githubusercontent.com/crashkonijn/GOAP/master/LICENSE (١١٬٣٥٧ بايت)

`com.svermeulen.extenject` و`com.heroiclabs.nakama-unity` نص الرخصة جوّه التاربال نفسه
(`package/LICENSE.txt` و`package/LICENSE.md`) فمش محتاجين نسخة برّه.
