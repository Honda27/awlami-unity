#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Awlamy.EditorTools
{
    /// <summary>
    /// استيراد الـ١١ كليب بتوع FARIS: Humanoid + Avatar من شخصية فارس، وLoop Time
    /// على Idle/Walk/Run/Aim/Crouch/Prone. الرقم بيطلع من الاستيراد نفسه (GATE_FARIS_CLIPS).
    /// </summary>
    public static class FarisAnimsSetup
    {
        public const string CLIP_DIR = "Assets/Awlamy/Faris/Anims";
        public const string CHAR_FBX = "Assets/_Project/Characters/FARIS/FARIS_tex31.fbx";

        // الاسم → المدة المتوقعة بالثانية (من مانيفست الحزمة)
        static readonly (string name, float dur, bool loop)[] Expected =
        {
            ("FARIS_Idle",   10.633f, true),
            ("FARIS_Walk",    1.300f, true),
            ("FARIS_Run",     0.667f, true),
            ("FARIS_Jump",    2.267f, false),
            ("FARIS_Land",    0.900f, false),
            ("FARIS_Fire",    1.367f, false),
            ("FARIS_Reload",  3.667f, false),
            ("FARIS_Aim",     3.100f, true),
            ("FARIS_Crouch",  1.667f, true),
            ("FARIS_Prone",   4.933f, true),
            ("FARIS_Death",   3.033f, false),
        };

        [MenuItem("Awlamy/Characters/Import FARIS Animations")]
        public static void Run()
        {
            // ١) الشخصية Humanoid عشان الـAvatar يبقى موجود
            Avatar avatar = null;
            var charMi = AssetImporter.GetAtPath(CHAR_FBX) as ModelImporter;
            if (charMi != null && charMi.animationType != ModelImporterAnimationType.Humanoid)
            {
                charMi.animationType = ModelImporterAnimationType.Humanoid;
                charMi.SaveAndReimport();
            }
            avatar = AssetDatabase.LoadAllAssetsAtPath(CHAR_FBX).OfType<Avatar>().FirstOrDefault();
            if (avatar == null)
            {
                Debug.LogError("GATE_FARIS_CLIPS ok=0 total=11 reason=no_avatar source=" + CHAR_FBX);
                return;
            }

            // ٢) كل كليب: Humanoid + نفس الـAvatar + Import Animation + Loop Time
            int configured = 0;
            foreach (var (name, _, loop) in Expected)
            {
                var path = CLIP_DIR + "/" + name + ".fbx";
                var mi = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi == null) continue;
                bool dirty = false;
                if (mi.animationType != ModelImporterAnimationType.Humanoid) { mi.animationType = ModelImporterAnimationType.Humanoid; dirty = true; }
                if (mi.sourceAvatar != avatar) { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = avatar; dirty = true; }
                if (!mi.importAnimation) { mi.importAnimation = true; dirty = true; }
                if (dirty) { mi.SaveAndReimport(); configured++; }

                // Loop Time على الكليب جوه الـFBX
                var mi2 = AssetImporter.GetAtPath(path) as ModelImporter;
                if (mi2 != null)
                {
                    var clips = mi2.defaultClipAnimations;
                    bool changed = false;
                    foreach (var c in clips)
                        if (c.loopTime != loop) { c.loopTime = loop; changed = true; }
                    if (changed && clips.Length > 0) { mi2.clipAnimations = clips; mi2.SaveAndReimport(); }
                }
            }

            // ٣) القياس: كل كليب موجود ومدة مطابقة
            int ok = 0; var bad = new List<string>();
            var found = new Dictionary<string, float>();
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { CLIP_DIR }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                foreach (var c in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>())
                    if (!c.name.StartsWith("__preview__") && !found.ContainsKey(c.name)) found[c.name] = c.length;
            }
            foreach (var (name, dur, _) in Expected)
            {
                if (!found.TryGetValue(name, out float len)) { bad.Add(name + "(missing)"); continue; }
                if (Mathf.Abs(len - dur) > 0.05f) { bad.Add(name + "(len=" + len.ToString("0.###") + " want=" + dur.ToString("0.###") + ")"); continue; }
                ok++;
            }
            string firstBad = bad.Count > 0 ? bad[0] : "-";
            Debug.Log($"GATE_FARIS_CLIPS ok={ok} total={Expected.Length} bad={bad.Count} configured={configured} " +
                      $"clips_found={found.Count} first_bad={firstBad}");
            foreach (var b in bad) Debug.Log("GATE_FARIS_CLIPS_BAD " + b);

            MeasureRetarget();
        }

        /// <summary>
        /// القياس الحقيقي للـretargeting: نشغّل كليب على الشخصية ونقيس فرق زاوية عظمة
        /// بين كادرين. صفر = الـretargeting فاشل مهما كانت الإعدادات.
        /// وكمان: كام عظمة من الـ١٥ الأساسية مربوطة في الـAvatar.
        /// </summary>
        public static void MeasureRetarget()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(CHAR_FBX);
            if (src == null) { Debug.LogError("GATE_FARIS_RETARGET ok=0 reason=no_character"); return; }
            var go = Object.Instantiate(src);
            try
            {
                var anim = go.GetComponent<Animator>();
                if (anim == null) anim = go.AddComponent<Animator>();
                anim.applyRootMotion = false;
                bool human = anim.avatar != null && anim.avatar.isHuman;

                var required = new[]
                {
                    HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Head,
                    HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
                    HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
                    HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
                    HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                    HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg,
                    HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
                };
                int mapped = 0; var missingBones = new List<string>();
                foreach (var b in required)
                {
                    var t = anim.isHuman ? anim.GetBoneTransform(b) : null;
                    if (t != null) mapped++; else missingBones.Add(b.ToString());
                }

                var hips = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Hips) : null;
                Transform probe = hips != null ? hips : go.transform;

                int measured = 0;
                foreach (var name in new[] { "FARIS_Idle", "FARIS_Walk", "FARIS_Run" })
                {
                    var path = CLIP_DIR + "/" + name + ".fbx";
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                                   .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                    if (clip == null) { Debug.Log("GATE_FARIS_RETARGET clip=" + name + " deg=none"); continue; }
                    clip.SampleAnimation(go, 0f);
                    var q1 = probe.localRotation;
                    clip.SampleAnimation(go, Mathf.Max(0.05f, clip.length * 0.5f));
                    var q2 = probe.localRotation;
                    float deg = Quaternion.Angle(q1, q2);
                    measured++;
                    Debug.Log($"GATE_FARIS_RETARGET clip={name} bone={probe.name} deg={deg.ToString("0.###")} len={clip.length.ToString("0.###")}");
                }
                Debug.Log($"GATE_FARIS_RETARGET_SUMMARY human={human} bones_mapped={mapped}/15 " +
                          $"missing={(missingBones.Count == 0 ? "-" : string.Join(",", missingBones))} clips_measured={measured}");
            }
            catch (System.Exception e)
            {
                Debug.LogError("GATE_FARIS_RETARGET ok=0 reason=threw_" + e.GetType().Name + " " + e.Message);
            }
            finally { Object.DestroyImmediate(go); }
        }
        }
    }
}
