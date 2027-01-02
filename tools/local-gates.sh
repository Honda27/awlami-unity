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
run python3 gate/selftest.py
run python3 gate/u_yaml_shell.py --dir .github/workflows
run python3 gate/u_codeschool.py --root Assets/_Project/Scripts --baseline gate/codeschool-baseline.json --fail-on-increase
run python3 gate/u_orphans.py --root Assets --baseline gate/orphans-baseline.json --fail-on-new
# نفس منطق CI بالحرف: البوابات اللي فشلها مقبول مؤقتًا متسجلة بالاسم، وأي فشل جديد يوقف.
echo "== python3 gate/audit.py --root ."
set +e
python3 gate/audit.py --root . | tee /tmp/local-audit.txt
code=${PIPESTATUS[0]}
set -e
ALLOWED="u_quality.py u_size.py"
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
