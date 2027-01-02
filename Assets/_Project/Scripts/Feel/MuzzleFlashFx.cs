// PATH: Assets/_Project/Scripts/Feel/MuzzleFlashFx.cs
//
// 2027-01-02 — وميض الفوهة. `Muzzle` كان = ٠ إشارة في المشروع كله.
// `WeaponBase.cs:52` فيه `_muzzleFlash` و`:122` بينده `.Play()` — بس مفيش حاجة بتعمله،
// فالحقل فاضي دايمًا والـPlay() مش بتتنفّذ. الفلاش مش ناقص كود، كان ناقص **الأثر نفسه**.
//
// الملف ده بيبني الـParticleSystem بالكود: مفيش prefab ومفيش صورة ومفيش شغل فني.
//
// سطور التحقق: MUZZLE_READY · MUZZLE_PLAY

using UnityEngine;

namespace Awlamy.Feel
{
    public static class MuzzleFlashFx
    {
        private static Material _mat;

        /// <summary>بيبني فلاش فوهة جاهز ويرجّعه. بينده مرة واحدة من WeaponBase.</summary>
        public static ParticleSystem Build(Transform parent)
        {
            if (parent == null) return null;

            var go = new GameObject("MuzzleFlash");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.06f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.055f;
            main.startSpeed = 0f;
            main.startSize = 0.22f;
            main.startColor = new Color(1f, 0.86f, 0.45f, 1f);
            main.maxParticles = 12;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 6) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.02f;

            // الفلاش بيتسحب للأمام وبيختفي — مش جزيئات طايرة
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.z = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.05f));

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.95f, 0.7f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.material = Mat();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Awlamy.Core.Mark.Line($"MUZZLE_READY parent={parent.name} bursts=6 size=0.22 life=0.055s");
            return ps;
        }

        private static Material Mat()
        {
            if (_mat != null) return _mat;
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            _mat = new Material(sh) { name = "MuzzleMat" };
            return _mat;
        }
    }
}
