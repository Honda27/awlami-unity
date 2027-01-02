#!/usr/bin/env python3
"""إخفاء أي سر قبل ما اللوج يتطبع أو يترفع كـartifact.

جيتهاب بيخفي الأسرار في اللوج المباشر بس — ملف الـartifact بيتحمّل زي ما هو.
سطر أوامر يونتي بيحتوي -androidKeystorePass و-androidKeyaliasPass، فالتنقيح
بيغطي القيم نفسها وكمان شكل الأرجومنت.

الاستخدام: python3 ci/redact-log.py <in> <out>
"""
import os
import re
import sys

SECRET_ENV = (
    "AWLAMI_KEYSTORE_PASSWORD",
    "ZONE_KEYSTORE_PASS",
    "AWLAMI_KEYSTORE_B64",
    "UNITY_PASSWORD",
    "UNITY_LICENSE",
)

ARG_PATTERNS = (
    r"(-androidKeystorePass|-androidKeyaliasPass)([= ]+)\S+",
    # True/False دول تشخيص مش أسرار — بنسيبهم
    r"(?i)(storepass|keypass)([=: ]+)(?!True\b|False\b)\S+",
)


def main() -> int:
    if len(sys.argv) != 3:
        print("usage: redact-log.py <in> <out>", file=sys.stderr)
        return 2
    src, dst = sys.argv[1], sys.argv[2]
    with open(src, "rb") as fh:
        raw = fh.read()
    data = raw.decode("utf-8", "replace")
    hits = 0
    for key in SECRET_ENV:
        val = os.environ.get(key, "")
        if val and len(val) >= 4:
            hits += data.count(val)
            data = data.replace(val, "***")
    for pat in ARG_PATTERNS:
        data, n = re.subn(pat, lambda m: m.group(1) + m.group(2) + "***", data)
        hits += n
    with open(dst, "w", encoding="utf-8") as fh:
        fh.write(data)
    print("REDACT ok bytes_in=%d bytes_out=%d masked=%d" % (len(raw), len(data), hits))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
