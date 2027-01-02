# تعديل وركفلو جاهز — مش مدفوع

`unity-build-retry.diff` و`unity-build-retry.yml` = إعادة محاولة واحدة في خطوة تصريف
`unity-build.yml` لو الفشل سببه شبكة الباكدجات (`ECONNRESET` · `Cannot connect to '…'` ·
`could not be added to the local file system`).

**مش مدفوع بالقصد** (قرار ٢ يناير ٣:٢٣): سببه الأصلي `package.openupm.com` اتشال خلاص —
الباكدجات الأربعة بقت تاربالات في `Packages/` والسكوب ريجستري اتشال. التعديل بيحمي من عطل
مش موجود، ودفع ملف وركفلو محتاج توكن بصلاحية `workflow`.

**يترجع إمتى:** لو التصريف فشل تاني بسبب الشبكة من أي مستضيف. ساعتها `git apply ci/unity-build-retry.diff`
ويراجع ويترفع بتوكن workflow.

**الفرق:** ٩٣ إضافة / ٧٤ حذف، أغلبها إزاحة مسافات (الأمر بقى جوه دالة). صفر سطر منطق اتغير.
`yaml.safe_load` صالح · `u_yaml_shell` → `blocks=68 bad=0`.
