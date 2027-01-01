// TextureRules.cs — قواعد حجم التكستشر عند الاستيراد، بالمسار مش بالملف.
// السبب المقيس (٣١-١٢): تكستشرات الشخصية ١٨ ملف كلهم 4096×4096، ومنهم ٩ نسخ
// " 1.png" بصمتها = بصمة الأصل بالحرف (١٠٨ ميجا مكرّرة). والأصل بيشاور عليه
// Ch15_body.mat، والنسخة المكرّرة بيشاور عليها character.fbx.meta — الاتنين مستخدمين.
// فمفيش حذف: بنسقّط الحجم عند الاستيراد بس. الملفات على القرص زي ما هي.
using UnityEditor;
using UnityEngine;

public class TextureRules : AssetPostprocessor
{
    // عدّاد بدل سطر لكل ملف — السطر لكل تكستشر كان بيضخّم اللوج ويبطّأ الاستيراد
    static readonly System.Collections.Generic.Dictionary<string,int> _counts = new System.Collections.Generic.Dictionary<string,int>();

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
        int c; _counts.TryGetValue(rule, out c); _counts[rule] = c + 1;
    }

    // سطر واحد في آخر كل دفعة استيراد
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (_counts.Count == 0) return;
        int total = 0, cp = 0, cd = 0, pk = 0;
        foreach (var kv in _counts)
        {
            total += kv.Value;
            if (kv.Key == "char_player") cp = kv.Value;
            else if (kv.Key == "char_duplicate") cd = kv.Value;
            else if (kv.Key == "pack") pk = kv.Value;
        }
        Debug.Log("GATE_TEX total=" + total + " char_player=" + cp + " char_duplicate=" + cd + " pack=" + pk);
        _counts.Clear();
    }
}
