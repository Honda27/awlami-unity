// BuildingFurniture.cs — جدول توزيع الأثاث: نوع كل أوضة، وعدد القطع فيها، والقطع المسموحة.
//
// ده النوع اللي BuildingBuilder كان بينادي عليه ومكانش معرّف في أي ملف ولا في تاريخ الريبو
// (`git log --all -S"class BuildingFurniture"` فاضي). الجدول هنا منقول من البوابة المرجعية
// Tests/building_furniture_test.py اللي بتطبع BUILDING_FURN ok=6 fail=0 used=14 unused=0،
// ومطابق لخطة المباني Tests/building_plan_test.py (6 · 12 · 24 · 2 · 8 · 2 = 54 أوضة).
//
// الأرقام: 6 أنواع · 54 أوضة · 114 قطعة · 14 قطعة مستخدمة من 15 في المانيفست.
// Door_1.glb مستثنى — باب مش أثاث.
//
// قيدين إجباريين على الشكل:
//   ١. KindsFor بترجع string[] بعدد Plan.Rooms بالظبط وبنفس ترتيبه. الأوض بتتولّد في BuildingPlan
//      دور ورا دور، فترتيب الأنواع هنا دور ورا دور كمان. لو العدد اختلف BuildingBuilder بيرمي
//      IndexOutOfRangeException عند kinds[i].
//   ٢. الترتيب في SuitableFor مهم: BuildingBuilder بياخد pool[j % pool.Length] لأول n قطعة،
//      يعني اللي بيتحط فعلًا هو أول n عنصر من القائمة، مش أي n.
//
// سطور التحقق: BF_TABLE · BF_MISS

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.BattleRoyale.Housing
{
    public static class BuildingFurniture
    {
        /// <summary>الأثاث اللي بيتحط فعلًا — 14 من 15 في المانيفست. Door_1 باب مش أثاث.</summary>
        public static readonly string[] Pieces =
        {
            "Bed_Single.glb", "Bed_King.glb", "Couch_Medium1.glb", "Couch_Large1.glb",
            "Table_RoundLarge.glb", "Drawer_1.glb", "Kitchen_2Drawers.glb", "Chair_1.glb",
            "Bookshelf.glb", "Kitchen_Fridge.glb", "Kitchen_Oven.glb", "Kitchen_Sink.glb",
            "Bathroom_Toilet.glb", "Bathroom_Bathtub.glb",
        };

        /// <summary>اللي في المانيفست ومش أثاث. ممنوع يتحسب في التوزيع.</summary>
        public static readonly string[] NotFurniture = { "Door_1.glb" };

        // نوع الأوضة → القطع المسموحة، وبالترتيب اللي بيتحط بيه
        static readonly Dictionary<string, string[]> Suitable = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "bedroom",   new[] { "Bed_Single.glb", "Bed_King.glb", "Drawer_1.glb", "Bookshelf.glb" } },
            { "living",    new[] { "Couch_Medium1.glb", "Couch_Large1.glb", "Table_RoundLarge.glb", "Chair_1.glb" } },
            { "kitchen",   new[] { "Kitchen_2Drawers.glb", "Kitchen_Fridge.glb", "Kitchen_Oven.glb", "Kitchen_Sink.glb" } },
            { "bathroom",  new[] { "Bathroom_Toilet.glb", "Bathroom_Bathtub.glb" } },
            { "classroom", new[] { "Chair_1.glb", "Table_RoundLarge.glb", "Bookshelf.glb", "Drawer_1.glb" } },
            { "office",    new[] { "Drawer_1.glb", "Bookshelf.glb", "Chair_1.glb" } },
            { "ward",      new[] { "Bed_Single.glb", "Bed_King.glb", "Drawer_1.glb" } },
            { "hall",      new[] { "Table_RoundLarge.glb", "Chair_1.glb", "Bookshelf.glb" } },
            { "stall",     new[] { "Table_RoundLarge.glb", "Chair_1.glb", "Kitchen_2Drawers.glb" } },
            { "prayer",    new[] { "Bookshelf.glb", "Chair_1.glb" } },
            { "ablution",  new[] { "Bathroom_Toilet.glb", "Bathroom_Bathtub.glb" } },
        };

        // عدد القطع في الأوضة حسب نوعها. kitchen = 4 (عندها 4 قطع في البول)، والباقي 2.
        static readonly Dictionary<string, int> PerRoom = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "bedroom", 2 }, { "living", 2 }, { "kitchen", 4 }, { "bathroom", 2 },
            { "classroom", 2 }, { "office", 2 }, { "ward", 2 }, { "hall", 2 },
            { "stall", 2 }, { "prayer", 2 }, { "ablution", 2 },
        };

        // نوع كل أوضة في كل مبنى، بالترتيب اللي BuildingPlan بيولّد بيه (دور ورا دور)
        static readonly Dictionary<string, string[]> Layout = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "residential", new[] { "bedroom", "bedroom", "living", "kitchen", "bathroom", "living" } },
            { "school",      new[] { "classroom", "classroom", "classroom", "classroom", "classroom", "classroom",
                                     "classroom", "classroom", "classroom", "office", "bathroom", "bathroom" } },
            { "hospital",    Concat(Repeat("ward", 16), Repeat("office", 4), Repeat("bathroom", 4)) },
            { "warehouse",   new[] { "hall", "office" } },
            { "market",      Concat(Repeat("stall", 6), Repeat("kitchen", 2)) },
            { "mosque",      new[] { "prayer", "ablution" } },
        };

        public static string[] Types()
        {
            return new[] { "residential", "school", "hospital", "warehouse", "market", "mosque" };
        }

        /// <summary>
        /// نوع كل أوضة في المبنى، بنفس عدد وترتيب Plan.Rooms. بترجع نسخة — الكولر ممنوع يعدّل الجدول.
        /// </summary>
        public static string[] KindsFor(string typeKey)
        {
            string[] arr;
            if (string.IsNullOrEmpty(typeKey) || !Layout.TryGetValue(typeKey, out arr))
            {
                Debug.LogError("BF_MISS type=" + typeKey + " reason=type_not_in_table");
                return new string[0];
            }
            return (string[])arr.Clone();
        }

        /// <summary>عدد الأوض المتوقع للمبنى — للبوابة والمقارنة مع Plan.Rooms.Count.</summary>
        public static int RoomsFor(string typeKey)
        {
            string[] arr;
            return (!string.IsNullOrEmpty(typeKey) && Layout.TryGetValue(typeKey, out arr)) ? arr.Length : 0;
        }

        /// <summary>عدد القطع في أوضة من نوع معيّن. صفر = نوع مش في الجدول (وبيتسجل).</summary>
        public static int PiecesFor(string roomKind)
        {
            int n;
            if (string.IsNullOrEmpty(roomKind) || !PerRoom.TryGetValue(roomKind, out n))
            {
                Debug.LogError("BF_MISS kind=" + roomKind + " reason=kind_not_in_table");
                return 0;
            }
            return n;
        }

        /// <summary>القطع المسموحة لنوع الأوضة، بالترتيب اللي بيتحط بيه. بترجع نسخة.</summary>
        public static string[] SuitableFor(string roomKind)
        {
            string[] arr;
            if (string.IsNullOrEmpty(roomKind) || !Suitable.TryGetValue(roomKind, out arr))
            {
                Debug.LogError("BF_MISS kind=" + roomKind + " reason=no_pool");
                return new string[0];
            }
            return (string[])arr.Clone();
        }

        /// <summary>إجمالي القطع المتوقع للمبنى كله = مجموع PiecesFor على كل أوضة.</summary>
        public static int PieceCountFor(string typeKey)
        {
            string[] kinds = KindsFor(typeKey);
            int total = 0;
            for (int i = 0; i < kinds.Length; i++) total += PiecesFor(kinds[i]);
            return total;
        }

        public static bool IsFurniture(string file)
        {
            if (string.IsNullOrEmpty(file)) return false;
            for (int i = 0; i < NotFurniture.Length; i++)
                if (string.Equals(NotFurniture[i], file, StringComparison.OrdinalIgnoreCase)) return false;
            for (int i = 0; i < Pieces.Length; i++)
                if (string.Equals(Pieces[i], file, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // ── البوابة ──────────────────────────────────────────────────
        // بتحسب الجدول مرة واحدة عند بداية التشغيل وبتطبع الأرقام اللي البوابة بتقارن بيها.
        // BF_TABLE types=6 rooms=54 pieces=114 ok=1

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void SelfCheck()
        {
            int fail = 0, rooms = 0, pieces = 0;
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string[] types = Types();
            for (int t = 0; t < types.Length; t++)
            {
                string[] kinds = KindsFor(types[t]);
                if (kinds.Length == 0) { fail++; continue; }
                rooms += kinds.Length;

                for (int i = 0; i < kinds.Length; i++)
                {
                    int n = PiecesFor(kinds[i]);
                    string[] pool = SuitableFor(kinds[i]);
                    if (n <= 0) { Debug.LogError("BF_FAIL type=" + types[t] + " room=" + i + " reason=no_pieces kind=" + kinds[i]); fail++; }
                    if (pool.Length == 0) { Debug.LogError("BF_FAIL type=" + types[t] + " room=" + i + " reason=empty_pool kind=" + kinds[i]); fail++; }

                    int take = n < pool.Length ? n : pool.Length;
                    for (int j = 0; j < take; j++)
                    {
                        if (!IsFurniture(pool[j]))
                        {
                            Debug.LogError("BF_FAIL type=" + types[t] + " room=" + i + " reason=not_furniture file=" + pool[j]);
                            fail++;
                        }
                        used.Add(pool[j]);
                    }
                    pieces += take;
                }
            }

            Debug.Log("BF_TABLE types=" + types.Length + " rooms=" + rooms + " pieces=" + pieces
                      + " used=" + used.Count + " of=" + Pieces.Length
                      + " ok=" + (fail == 0 ? 1 : 0) + " fail=" + fail);
        }

        static string[] Repeat(string kind, int n)
        {
            string[] a = new string[n];
            for (int i = 0; i < n; i++) a[i] = kind;
            return a;
        }

        static string[] Concat(params string[][] parts)
        {
            int len = 0;
            for (int i = 0; i < parts.Length; i++) len += parts[i].Length;
            string[] outArr = new string[len];
            int k = 0;
            for (int i = 0; i < parts.Length; i++)
                for (int j = 0; j < parts[i].Length; j++) outArr[k++] = parts[i][j];
            return outArr;
        }
    }
}
