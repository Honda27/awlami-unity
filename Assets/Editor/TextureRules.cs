// TextureRules.cs — قواعد حجم التكستشر عند الاستيراد، بالمسار مش بالملف.
// السبب المقيس (٣١-١٢): تكستشرات الشخصية ١٨ ملف كلهم 4096×4096، ومنهم ٩ نسخ
// " 1.png" بصمتها = بصمة الأصل بالحرف (١٠٨ ميجا مكرّرة). والأصل بيشاور عليه
// Ch15_body.mat، والنسخة المكرّرة بيشاور عليها character.fbx.meta — الاتنين مستخدمين.
// فمفيش حذف: بنسقّط الحجم عند الاستيراد بس. الملفات على القرص زي ما هي.
using UnityEditor;
using UnityEngine;

public class TextureRules : AssetPostprocessor
{
    public const int CHAR_PLAYER = 1024;   // شخصية اللاعب — ٥١٢ هتبان وحشة على موبايل
    public const int PACK        = 512;    // مدنيين وأثاث وخامات
    public const int DUPLICATE   = 256;    // النسخ المكرّرة " 1.png"

    void OnPreprocessTexture()
    {
        var ti = (TextureImporter)assetImporter;
        string p = assetPath.Replace('\\', '/');
        int size;
        string rule;
        if (p.Contains("/_Project/Charecter/Textures/") && p.Contains(" 1."))
        { size = DUPLICATE; rule = "char_duplicate"; }
        else if (p.Contains("/_Project/Charecter/Textures/"))
        { size = CHAR_PLAYER; rule = "char_player"; }
        else if (p.Contains("/AssetsPack/"))
        { size = PACK; rule = "pack"; }
        else return;

        ti.maxTextureSize = size;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.npotScale = TextureImporterNPOTScale.ToNearest;
        ti.mipmapEnabled = true;
        Debug.Log("GATE_TEX rule=" + rule + " size=" + size + " path=" + p);
    }
}
