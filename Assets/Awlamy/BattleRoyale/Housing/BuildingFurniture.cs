// PATH: Assets/Awlamy/BattleRoyale/Housing/BuildingFurniture.cs
// بيتحقق منه: BUILDING_ROOM (kind · pieces) · BUILDING_FURN (piece · room · scale) في لوج البناء.
//
// ٢ يناير: النوع ده كان مستخدم في BuildingBuilder (KindsFor · PiecesFor · SuitableFor) ومش معرّف
// في أي ملف في الريبو — الترجمة كانت بتفشل بـCS0103. التعريف هنا مبني على مواضع الاستخدام
// اللي في BuildingBuilder، ومجموعات الأثاث مأخوذة بأسماء ملفاتها الحقيقية من
// Assets/Awlamy/BattleRoyale/Housing/Furniture/Resources/furniture-manifest.json.
//
// اللي محتاج تأكيد من صاحب نظام الأثاث: PiecesFor = ١ لكل أوضة (الحد الأدنى الآمن) —
// مش رقم مقيس من مستند، ولو فيه عدد قطع مقصود لكل نوع أوضة يتغيّر هنا وبس.
using System;

namespace Awlamy.BattleRoyale.Housing
{
    public static class BuildingFurniture
    {
        // ── مجموعات الأثاث: أسماء ملفات موجودة فعلًا في المانيفست ─────────────
        static readonly string[] Bedroom = { "Bed_Single.glb", "Bed_King.glb", "Drawer_1.glb" };
        static readonly string[] Living = { "Couch_Medium1.glb", "Couch_Large1.glb", "Table_RoundLarge.glb", "Chair_1.glb" };
        static readonly string[] Kitchen = { "Kitchen_2Drawers.glb", "Kitchen_Fridge.glb", "Kitchen_Oven.glb", "Kitchen_Sink.glb" };
        static readonly string[] Bath = { "Bathroom_Toilet.glb", "Bathroom_Bathtub.glb" };
        static readonly string[] Study = { "Bookshelf.glb", "Chair_1.glb", "Table_RoundLarge.glb" };
        static readonly string[] Plain = { "Chair_1.glb", "Table_RoundLarge.glb" };

        // أقصى عدد أوضى بيتحسب له نوع. KindsFor بترجع مصفوفة أطول من أي Plan.Rooms.Count
        // عشان الفهرسة kinds[i] متطلعش برّه المصفوفة.
        const int MaxRooms = 64;

        static readonly string[] Residential = { "bedroom", "living", "kitchen", "bath" };
        static readonly string[] School = { "study", "study", "living", "bath" };
        static readonly string[] Hospital = { "bath", "bedroom", "study", "kitchen" };
        static readonly string[] Warehouse = { "plain" };
        static readonly string[] Market = { "plain", "plain" };
        static readonly string[] Mosque = { "plain" };

        /// <summary>نمط أنواع الأوض حسب نوع المبنى.</summary>
        public static string[] PatternFor(string buildingKey)
        {
            switch ((buildingKey ?? "").ToLowerInvariant())
            {
                case "residential": return Residential;
                case "school": return School;
                case "hospital": return Hospital;
                case "warehouse": return Warehouse;
                case "market": return Market;
                case "mosque": return Mosque;
                default: return Plain;
            }
        }

        /// <summary>نوع الأوضة لكل أوضة في المبنى — بيلف على النمط لحد MaxRooms.</summary>
        public static string[] KindsFor(string buildingKey)
        {
            var pattern = PatternFor(buildingKey);
            var kinds = new string[MaxRooms];
            for (int i = 0; i < MaxRooms; i++) kinds[i] = pattern[i % pattern.Length];
            return kinds;
        }

        /// <summary>عدد قطع الأثاث في الأوضة. الحد الأدنى الآمن = ١ (محتاج تأكيد من صاحب النظام).</summary>
        public static int PiecesFor(string kind)
        {
            return 1;
        }

        /// <summary>ملفات الأثاث المسموحة لنوع الأوضة — من مانيفست الأثاث.</summary>
        public static string[] SuitableFor(string kind)
        {
            switch ((kind ?? "").ToLowerInvariant())
            {
                case "bedroom": return Bedroom;
                case "living": return Living;
                case "kitchen": return Kitchen;
                case "bath": return Bath;
                case "study": return Study;
                case "plain": return Plain;
                default: return Plain;
            }
        }
    }
}
