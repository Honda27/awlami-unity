// PATH: Assets/_Project/Scripts/World/MapBounds.cs
// بيحقق: عيب ٤ في DEFECT-LOG — الزون كان محسوب على خريطة ٥٠٠×٥٠٠ والخريطة الحقيقية ٨٠٠×٨٠٠.
//
// السبب الجذري: رقم حجم الخريطة كان مكتوب بالإيد في كل ملف لوحده:
//   ZoneController._mapHalf = 250        (من مصدر Godot: خريطة ٥٠٠)
//   MinimapController.TERRAIN_HALF = 400 (الخريطة الحقيقية في Unity: ٨٠٠)
// الاتنين صح في سياقهم، وغلط لما يتقارنوا.
//
// الحل: مصدر واحد. أي ملف بيقيس على الخريطة بيقرا من هنا.
//
// القيمة ٤٠٠ مش اختراع: هي نفسها اللي في `UI/Map/MinimapController.cs`
// (`TERRAIN_HALF = 400f` · تعليق: terrain goes from -400 to +400, size = 800)
// وفي `UI/Map/FullMapToggle.cs` (`_terrainCenter = 400f`).
//
// سطور التحقق: MAP_BOUNDS half=… size=… source=…

using UnityEngine;

namespace Awlamy.World
{
    /// <summary>حدود الخريطة في مكان واحد. مفيش رقم خريطة مكتوب بالإيد في أي ملف تاني.</summary>
    public static class MapBounds
    {
        /// <summary>نص ضلع الخريطة بالمتر. الخريطة ٨٠٠×٨٠٠.</summary>
        public const float Half = 400f;

        /// <summary>ضلع الخريطة الكامل.</summary>
        public const float Size = Half * 2f;

        /// <summary>مساحة الخريطة بالمتر المربع.</summary>
        public const float Area = Size * Size;

        /// <summary>أقصى إحداثي مسموح — الحواف.</summary>
        public static Vector3 Clamp(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, -Half, Half);
            p.z = Mathf.Clamp(p.z, -Half, Half);
            return p;
        }

        /// <summary>هل النقطة جوه الخريطة؟</summary>
        public static bool Contains(Vector3 p)
        {
            return p.x >= -Half && p.x <= Half && p.z >= -Half && p.z <= Half;
        }

        /// <summary>نسبة مساحة دايرة من مساحة الخريطة — بيستخدمها فحص الزون.</summary>
        public static float CircleCoverage(float radius)
        {
            if (Area <= 0f) return 0f;
            return Mathf.PI * radius * radius / Area;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LogOnce()
        {
            Debug.Log($"MAP_BOUNDS half={Half:F0} size={Size:F0} area_m2={Area:F0} source=MinimapController.TERRAIN_HALF");
        }
    }
}
