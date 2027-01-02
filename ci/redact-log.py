#!/usr/bin/env python3
"""إخفاء أسرار البناء قبل ما اللوج يتطبع أو يترفع كـartifact.

جيتهاب بيخفي الأسرار في اللوج المباشر بس — ملف الـartifact بيتحمّل زي ما هو،
وسطر أوامر يونتي بيحتوي -androidKeystorePass و-androidKeyaliasPass.

القيم بتتشال كنص حرفي مش regex، عشان الرموز الخاصة في كلمات السر.
سر فاضي = مفيش استبدال (مش بنستبدل الفراغ بفراغ).
بعد المسح بندوّر تاني على كل قيمة: لو لسه موجودة الخطوة بتفشل من غير ما تطبعها.

الاستخدام: python3 ci/redact-log.py <in> <out>
"""
import os
import sys

# الأربعة اللي ممكن تسرّب: كلمة سر المخزن، كلمة سر المفتاح، الاسم المستعار، والـbase64
SECRET_ENV = (
    "AWLAMI_KEYSTORE_PASSWORD",
    "ZONE_KEYSTORE_PASS",
    "ZONE_KEYSTORE_ALIAS",
    "AWLAMI_KEYSTORE_B64",
)


def main() -> int:
    if len(sys.argv) != 3:
        print("usage: redact-log.py <in> <out>", file=sys.stderr)
        return 2
    src, dst = sys.argv[1], sys.argv[2]

    with open(src, "rb") as fh:
        raw = fh.read()
    data = raw.decode("utf-8", "replace")

    secrets = []
    for key in SECRET_ENV:
        val = os.environ.get(key, "")
        if val:  # فاضي = مفيش استبدال
            secrets.append(val)

    masked = 0
    for val in secrets:
        n = data.count(val)
        if n:
            masked += n
            data = data.replace(val, "***")

    # فحص تاني: أي قيمة لسه موجودة = فشل، ومن غير طباعة القيمة نفسها
    leaked = sum(1 for val in secrets if val in data)

    with open(dst, "w", encoding="utf-8") as fh:
        fh.write(data)

    print("REDACT bytes_in=%d bytes_out=%d masked=%d secrets=%d leaked=%d"
          % (len(raw), len(data), masked, len(secrets), leaked))
    if leaked:
        print("REDACT FAIL: فيه %d قيمة لسه في اللوج — ممنوع الرفع" % leaked)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
