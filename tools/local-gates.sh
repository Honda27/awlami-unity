#!/usr/bin/env bash
# tools/local-gates.sh — نفس بوابات CI، بتشتغل محلي بدون GitHub Actions.
#
# السبب: رنات GitHub Actions بتترفض على الحساب (رفض دفع/سقف صرف)، فأي بوابة
# معتمدة على Actions بتقف من غير ذنب الكود. السكربت ده بيعمل نفس الفحوص بنفس
# الملفات والأساسات، وبيرجّع كود خروج غير صفر لو أي بوابة فشلت.
#
# الاستخدام: bash tools/local-gates.sh
set -uo pipefail
cd "$(dirname "$0")/.." || exit 2
fail=0
run() {
  echo "== $*"
  "$@" || { echo "GATE local_failed cmd=$*"; fail=1; }
}
prebuild_gates() {
# بوابة أرقام المستند (فيزياء/رياضيات): ٦٤ فحص + ٣٧ رقم مقابل المستند.
# السكربتات دي بتيجي مع الباتش اللي بيغيّر الأرقام؛ لو مش موجودة بنقول absent مش pass.
if [ -f tools/verify-numbers.sh ]; then
  run bash tools/verify-numbers.sh .
else
  echo "GATE verify_numbers=absent (script_not_in_tree)"
fi
if [ -f tools/verify-numbers.py ]; then
  run python3 tools/verify-numbers.py .
else
  echo "GATE verify_numbers_py=absent (script_not_in_tree)"
fi
# بوابة الحزمة قبل الدفع: أنواع مش معرّفة · ثوابت · مكونات · أعضاء · عدد الوسائط · using ناقص.
# القاعدة: نوع تحت الـns بتاعنا ومش معرّف = ERROR (فشل)، وأي نوع تاني مش معروف = WARN.
# عدّاد الملفات صفر = فشل، مش OK.
prebuild_pkg() {
  local root="$1" ns="$2"
  if [ ! -d "$root" ]; then echo "GATE pkg=absent root=$root"; return; fi
  python3 gate/check_unity_package.py --root "$root" --ns "$ns" 2>&1 | tee /tmp/pkggate.txt
  local rc=${PIPESTATUS[0]}
  echo "GATE pkg_exit=$rc root=$root ns=$ns $(grep -E '^FILES=' /tmp/pkggate.txt | head -1)"
  [ "$rc" -eq 0 ] || fail=1
}
prebuild_pkg Assets/_Project/Scripts/Feel Awlamy.Feel

# شرط الدفع: ملف C# من غير .meta = نوع مش موجود، والخطأ اللي بيطلع بعده (CS0246) بيضلّل.
census_cs_missing() {
  python3 gate/u_census.py --root . > /tmp/census.txt 2>&1 || true
  local n
  n=$(awk '/^-- ناقص/{f=1;next} /^-- /{f=0} f && /\.cs ::/' /tmp/census.txt | wc -l | tr -d ' ')
  echo "GATE census cs_without_meta=$n | $(head -1 /tmp/census.txt)"
  [ "$n" -eq 0 ] || fail=1
}
census_cs_missing

# بوابة شكل الأزرار: مفيش أيقونة مدمجة ومفيش زر بلا صورة.
if [ -f gate/u_button_skin.py ]; then
  run python3 gate/u_button_skin.py --root Assets/_Project/Scenes --fail-on-builtin \
    --skin-guid b7a1c3d5e9f24a6c8d0e1f2a3b4c5d6e
else
  echo "GATE button_skin=absent (script_not_in_tree)"
fi
}

if [ "${1:-}" = "--prebuild" ]; then
  prebuild_gates
  echo "GATE prebuild_gates fail=$fail"
  exit $fail
fi

run python3 gate/selftest.py
run python3 gate/u_yaml_shell.py --dir .github/workflows
run python3 gate/u_codeschool.py --root Assets/_Project/Scripts --baseline gate/codeschool-baseline.json --fail-on-increase
run python3 gate/u_orphans.py --root Assets --baseline gate/orphans-baseline.json --fail-on-new
# ٢ يناير: أنصاف أقطار الزون نسبة من نصف الخريطة — ممنوع رقم مطلق يعدّي نصف الخريطة.
run python3 gate/u_zone_radii.py --root .
# نفس منطق CI بالحرف: البوابات اللي فشلها مقبول مؤقتًا متسجلة بالاسم، وأي فشل جديد يوقف.
echo "== python3 gate/audit.py --root ."
set +e
python3 gate/audit.py --root . | tee /tmp/local-audit.txt
code=${PIPESTATUS[0]}
set -e
# قايمة الاستثناء من ملف واحد باسباب وتواريخ انتهاء — مش سطر مخبوز في السكربت
ALLOWED=$(awk -F'|' -v today="$(date +%F)" '!/^[[:space:]]*#/ && NF>=3 {gsub(/^[[:space:]]+|[[:space:]]+$/,"",$1); gsub(/[[:space:]]/,"",$3); if ($3!="-" && $3>=today) print $1}' gate/allowed.txt 2>/dev/null | sort -u | tr '\n' ' ')
grep -E '^GATE .* FAIL' /tmp/local-audit.txt | awk '{print $2}' | sort -u > /tmp/local-fails.txt || true
echo "FAIL: $(tr '\n' ' ' < /tmp/local-fails.txt)"
unexpected=$(comm -23 /tmp/local-fails.txt <(printf '%s\n' $ALLOWED | sort -u))
if [ -n "$unexpected" ]; then
  echo "GATE local_failed unexpected=$unexpected"
  fail=1
fi
if [ "$code" = "1" ] && [ -z "$unexpected" ]; then
  echo "GATE local_audit note=all_failures_are_allowed($ALLOWED)"
fi
echo "GATE local_gates fail=$fail"
exit $fail
