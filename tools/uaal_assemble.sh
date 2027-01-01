#!/usr/bin/env bash
# uaal_assemble.sh — يركّب وحدة الواجهة (Jetpack Compose) على مشروع Gradle اللي يونتي صدّره.
# الاستخدام: tools/uaal_assemble.sh <مجلد-مشروع-يونتي> <نسخة> <versionCode> <مخرج.apk>
set -euo pipefail

PROJ="${1:?مجلد مشروع يونتي}"
VER="${2:-1.0.0}"
VCODE="${3:-1}"
OUT="${4:-out.apk}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"

echo "UAAL proj=$PROJ ver=$VER code=$VCODE out=$OUT"

# ١) لقّي جذر المشروع اللي فيه settings.gradle و unityLibrary
if [ ! -f "$PROJ/settings.gradle" ]; then
  FOUND=$(find "$PROJ" -maxdepth 3 -name settings.gradle -printf '%h\n' | head -1)
  [ -n "$FOUND" ] || { echo "UAAL_FAIL no_settings_gradle"; exit 1; }
  PROJ="$FOUND"
fi
[ -d "$PROJ/unityLibrary" ] || { echo "UAAL_FAIL no_unityLibrary in $PROJ"; exit 1; }
echo "UAAL root=$PROJ"

# ٢) انسخ وحدة الواجهة
rm -rf "$PROJ/composeui"
cp -r "$ROOT/android/composeui" "$PROJ/composeui"
echo "UAAL_OK module_copied"

# ٣) settings.gradle: شيل launcher، ضيف composeui
sed -i "s/':launcher'[[:space:]]*,[[:space:]]*//" "$PROJ/settings.gradle"
sed -i "s/,[[:space:]]*':launcher'//" "$PROJ/settings.gradle"
sed -i "s/include[[:space:]]*':launcher'//" "$PROJ/settings.gradle"
grep -q "composeui" "$PROJ/settings.gradle" || printf "\ninclude ':composeui'\n" >> "$PROJ/settings.gradle"
echo "UAAL_OK settings_patched"
grep -n "include" "$PROJ/settings.gradle" | head -5

# ٤) build.gradle الجذر: كلاس باث Kotlin
if ! grep -q "kotlin-gradle-plugin" "$PROJ/build.gradle"; then
  if grep -q "dependencies {" "$PROJ/build.gradle"; then
    sed -i "0,/dependencies {/s//dependencies {\n        classpath 'org.jetbrains.kotlin:kotlin-gradle-plugin:1.9.22'/" "$PROJ/build.gradle"
  else
    printf "\nbuildscript { dependencies { classpath 'org.jetbrains.kotlin:kotlin-gradle-plugin:1.9.22' } }\n" >> "$PROJ/build.gradle"
  fi
fi
echo "UAAL_OK root_gradle_patched"

# ٥) gradle.properties: AndroidX
grep -q 'android.useAndroidX' "$PROJ/gradle.properties" 2>/dev/null || {
  echo 'android.useAndroidX=true' >> "$PROJ/gradle.properties"
  echo 'android.enableJetifier=true' >> "$PROJ/gradle.properties"
}
echo "UAAL_OK properties_patched"

# ٦) ابنِ
cd "$PROJ"
chmod +x gradlew || true
./gradlew --no-daemon :composeui:assembleRelease \
  -PawlamyVersionCode="$VCODE" -PawlamyVersionName="$VER" 2>&1 | tail -60

APK=$(find "$PROJ/composeui/build/outputs/apk" -name '*.apk' | head -1)
[ -n "$APK" ] || { echo "UAAL_FAIL no_apk"; exit 1; }
cp "$APK" "$OUT"
echo "UAAL_OK apk=$OUT bytes=$(stat -c%s "$OUT") sha256=$(sha256sum "$OUT" | cut -d' ' -f1)"
