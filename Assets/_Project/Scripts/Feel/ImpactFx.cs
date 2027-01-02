// PATH: Assets/_Project/Scripts/Feel/ImpactFx.cs
//
// 2027-01-02 — أثر الإصابة. `HitEffect|Impact|Blood` كان = ٠ إشارة في المشروع كله.
// الطلقة بتضرب وبتنقص دم ومفيش أي حاجة بتظهر في مكان الإصابة — اللاعب مش شايف إنه جاب.
//
// الـhook موجود وجاهز: `NetworkWeaponFire.cs:154 RpcOnHit(point, normal, damaged)` —
// بتوصل لكل الأجهزة ومعاها نقطة الإصابة والعمودي. ناقص بس الأثر.
//
// مبني بالكود: مفيش prefab ومفيش صورة.
//
// سطور التحقق: IMPACT_READY · IMPACT_SPAWN

using System.Collections.Generic;
using UnityEngine;

namespace Awlamy.Feel
{
    public static class ImpactFx
    {
        private static Material _mat;
        private static readonly Queue<ParticleSystem> Pool = new Queue<ParticleSystem>();
        private static Transform _root;

        private const int MaxPool = 24;

        public static void Spawn(Vector3 point, Vector3 normal, bool onFlesh)
        {
            var ps = Take();
            if (ps == null) return;

            ps.transform.position = point;
            ps.transform.rotation = Quaternion.LookRotation(normal.sqrMagnitude > 0.001f ? normal : Vector3.up);

            var main = ps.main;
            main.startColor = onFlesh
                ? new Color(0.75f, 0.08f, 0.08f, 1f)     // دم
                : new Color(0.85f, 0.82f, 0.72f, 1f);    // غبار

            ps.Clear(true);
            ps.Play(true);
        }

        private static ParticleSystem Take()
        {
            while (Pool.Count > 0)
            {
                var p = Pool.Dequeue();
                if (p != null) return p;
            }
            if (Pool.Count >= MaxPool) return null;

            if (_root == null)
            {
                var go = new GameObject("ImpactFxRoot");
                Object.DontDestroyOnLoad(go);
                _root = go.transform;
            }

            var fxGo = new GameObject("Impact");
            fxGo.transform.SetParent(_root, false);

            var ps = fxGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.1f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.35f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.2f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 10) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.03f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);

            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.material = Mat();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Awlamy.Core.Mark.Line($"IMPACT_READY bursts=10 life=0.35s pool_max={MaxPool}");
            return ps;
        }

        private static Material Mat()
        {
            if (_mat != null) return _mat;
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            _mat = new Material(sh) { name = "ImpactMat" };
            return _mat;
        }
    }
}
