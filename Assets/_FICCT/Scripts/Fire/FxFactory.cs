using UnityEngine;

namespace FICCT.Fire
{
    /// <summary>Configuración por código de los sistemas de partículas: llamas, humo y espuma.</summary>
    public static class FxFactory
    {
        static Gradient MakeGradient(Color c0, Color c1, Color c2, float a0, float a1, float a2, float a1Time = 0.2f)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(c0, 0f), new GradientColorKey(c1, 0.5f), new GradientColorKey(c2, 1f) },
                new[] { new GradientAlphaKey(a0, 0f), new GradientAlphaKey(a1, a1Time), new GradientAlphaKey(a2, 1f) });
            return g;
        }

        // ---------------- LLAMAS ----------------
        public static void ConfigureFlames(ParticleSystem ps, Material mat)
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startColor = Color.white;
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 80;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 28f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.35f;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // emite hacia arriba

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = MakeGradient(new Color(1f, 0.9f, 0.45f), new Color(1f, 0.4f, 0.05f), new Color(0.5f, 0.05f, 0f),
                                     0f, 1f, 0f, 0.15f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));

            Apply(ps, mat);
        }

        // ---------------- HUMO ----------------
        public static void ConfigureSmoke(ParticleSystem ps, Material mat)
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startColor = new Color(0.25f, 0.25f, 0.25f, 0.4f);
            main.gravityModifier = -0.01f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 8f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(6f, 0.2f, 6f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = MakeGradient(Color.white, Color.white, Color.white, 0f, 1f, 0f, 0.25f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.4f)));

            Apply(ps, mat);
        }

        // ---------------- ESPUMA DEL EXTINTOR ----------------
        public static void ConfigureFoam(ParticleSystem ps, Material mat)
        {
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(9f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startColor = new Color(1f, 1f, 1f, 0.8f);
            main.gravityModifier = 0.3f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 120f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.03f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = MakeGradient(Color.white, Color.white, Color.white, 1f, 0.8f, 0f, 0.1f);

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 2f)));

            Apply(ps, mat);
        }

        static void Apply(ParticleSystem ps, Material mat)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (mat != null) r.sharedMaterial = mat;
        }
    }
}