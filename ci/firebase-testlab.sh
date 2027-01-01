#!/usr/bin/env bash
# ci/firebase-testlab.sh — تشغيل APK على جهاز حقيقي في Firebase Test Lab (robo).
#
# ⚠️ مش شغّال لحد ما الحساب يتظبط (خطوة عند الأب/مهند، مش هنا):
#   GCP_SA_KEY       مفتاح service account بصيغة JSON (سرّ — بيتحفظ كـsecret، مش في الريبو)
#   GCP_PROJECT_ID   معرّف مشروع Google Cloud اللي عليه Test Lab
#   GCP_RESULTS_BUCKET  باكت نتائج (زي gs://awlamy-testlab-results)
#   الحساب لازم يكون مفعّل عليه Firebase Test Lab (خطة Spark المجانية فيها كوتة يومية).
#
# الاستخدام:  ci/firebase-testlab.sh build/Android/*.apk
set -uo pipefail

APK="${1:-}"
if [ -z "$APK" ] || [ ! -f "$APK" ]; then
  echo "GATE testlab=no_apk"; exit 2
fi
for v in GCP_SA_KEY GCP_PROJECT_ID GCP_RESULTS_BUCKET; do
  if [ -z "${!v:-}" ]; then echo "GATE testlab=missing_${v}"; exit 3; fi
done

KEY_FILE="$(mktemp)"
printf "%s" "$GCP_SA_KEY" > "$KEY_FILE"
trap 'rm -f "$KEY_FILE"' EXIT

gcloud auth activate-service-account --key-file="$KEY_FILE" --quiet || { echo "GATE testlab=auth_failed"; exit 4; }
gcloud config set project "$GCP_PROJECT_ID" --quiet

echo "GATE testlab_apk=$APK bytes=$(stat -c %s "$APK") sha256=$(sha256sum "$APK" | cut -d' ' -f1)"

# robo: بيلف في التطبيق لوحده ويصوّر — مناسب لنسخة أولى فيها مشاهد بس.
gcloud firebase test android run \
  --type robo \
  --app "$APK" \
  --device model=redfin,version=30,locale=en,orientation=portrait \
  --timeout 10m \
  --robo-directives "" \
  --results-bucket "$GCP_RESULTS_BUCKET" \
  --results-dir "awlamy-$(date -u +%Y%m%dT%H%M%SZ)" \
  --project "$GCP_PROJECT_ID" 2>&1 | tee build/testlab.log

RC=${PIPESTATUS[0]}
echo "GATE testlab_rc=$RC"
exit "$RC"
