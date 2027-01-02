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
