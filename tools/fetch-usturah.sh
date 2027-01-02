#!/usr/bin/env bash
# tools/fetch-usturah.sh — بيجيب خطوط Usturah الرسمية وقت البناء.
#
# ليه مش متدفوعة: LICENSE.txt v1.0 بيمنع «رفع ملفات الخط في مكان تاني كملف تنزيل»،
# والمستودع عام. التضمين في اللعبة مسموح صريحًا، فبتتجاب هنا وبتتحط في Assets/Vendor/Fonts/Usturah.
#
# المصدر: https://astrasolve.itch.io/usturah-arabic-fonts  (v1.0 · 5,157,214 بايت · ٢ يناير ٢٠٢٧)
#
# أي فشل هنا بيطلع بسطر USTURAH_FETCH fail=<السبب> و exit 1 — ومفيش مسار بيكمّل من غير الخطوط.
# سطر النجاح: USTURAH_FETCH fonts=20 bytes=<n>
set -euo pipefail

PAGE="https://astrasolve.itch.io/usturah-arabic-fonts"
DEST="${1:-Assets/Vendor/Fonts/Usturah}"
EXPECTED=20

die() { echo "USTURAH_FETCH fail=$1"; exit 1; }

TMPD="$(mktemp -d)"
trap 'rm -rf "$TMPD"' EXIT

echo "USTURAH_FETCH start page=$PAGE dest=$DEST"

curl -sL --max-time 60 "$PAGE" -o "$TMPD/page.html" || die page_fetch
grep -q "usturah" "$TMPD/page.html" || die page_empty

TOKEN=$(grep -oE 'name="csrf_token" value="[^"]+"' "$TMPD/page.html" | head -1 | sed 's/.*value="//;s/"//' || true)
UPLOAD=$(grep -oE 'upload_id="[0-9]+"' "$TMPD/page.html" | head -1 | sed 's/.*="//;s/"//' || true)
[ -n "$TOKEN" ] || die no_csrf_token
[ -n "$UPLOAD" ] || die no_upload_id

URL=$(curl -s --max-time 60 -X POST "$PAGE/file/$UPLOAD?source=game_download" \
  -H "X-Requested-With: XMLHttpRequest" -H "Referer: $PAGE" --data "csrf_token=$TOKEN" \
  | sed 's/.*"url":"//;s/".*//' | sed 's#\\/#/#g' || true)
[ -n "$URL" ] || die no_download_url

curl -sL --max-time 180 "$URL" -o "$TMPD/usturah.zip" || die zip_download
[ -s "$TMPD/usturah.zip" ] || die zip_empty

BYTES=$(wc -c < "$TMPD/usturah.zip")
[ "$BYTES" -gt 1000000 ] || die zip_too_small bytes=$BYTES

unzip -tq "$TMPD/usturah.zip" >/dev/null || die zip_corrupt
unzip -q "$TMPD/usturah.zip" -d "$TMPD/x" || die zip_extract

SRC="$TMPD/x/Usturah Arabic Fonts/plain"
[ -d "$SRC" ] || die plain_dir_missing
[ -f "$TMPD/x/Usturah Arabic Fonts/LICENSE.txt" ] || die license_missing

mkdir -p "$DEST"
cp "$SRC"/*.ttf "$DEST/" || die copy_failed
cp "$TMPD/x/Usturah Arabic Fonts/LICENSE.txt" "$DEST/LICENSE.txt" || die license_copy_failed

FONTS=$(ls -1 "$DEST"/*.ttf 2>/dev/null | wc -l | tr -d ' ')
[ "$FONTS" -eq "$EXPECTED" ] || die font_count=$FONTS expected=$EXPECTED

echo "USTURAH_FETCH fonts=$FONTS bytes=$BYTES"
