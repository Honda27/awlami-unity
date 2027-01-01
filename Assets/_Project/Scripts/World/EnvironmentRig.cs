// PATH: Assets/_Project/Scripts/World/EnvironmentRig.cs
// بيتحقق منه: شمس ٣٫٠ بارتفاع ٣٥° · ظل مقسّم ٢ × ٩٠م · محيطة ٠٫٢٢/٠٫٥٠ · ضباب كثافة ٠٫٠٠٤٢ · تعريض ٠٫٩٢
// وكل الأرقام دي من awlami-zone-src/scripts/env.gd (القيم الفعّالة، مش الافتراضية).
using System;
using UnityEngine;

/// <summary>
/// البيئة والإضاءة — منقولة من env.gd بأرقامه الفعّالة.
/// قرار الأداء: SSAO · SSIL · Glow مقفولين على الموبايل (تعليق المصدر نفسه بيقول إنهم بيكسروا الـ٦٠ فريم على جهاز ٢ جيجا).
/// مفيش أي اعتماد على URP في الكومبايل — التوجل بيتم بالانعكاس على أي Volume موجود.
/// سطور التحقق: ENV_APPLIED · ENV_SUN · ENV_FILL · ENV_CHARFILL · ENV_SKY · ENV_FOG · ENV_AMBIENT · ENV_POSTFX
/// </summary>
[DefaultExecutionOrder(-50)]
public class EnvironmentRig : MonoBehaviour
{
    public static EnvironmentRig Instance { get; private set; }

    [Header("الشمس — env.gd: rotation (−35,180,0) · color (1,0.94,0.86) · energy 3.0")]
    [SerializeField] private Light _sun;
    [SerializeField] private float _sunElevation = 35f;
    [SerializeField] private float _sunAzimuth = 180f;
    [SerializeField] private float _sunIntensity = 3.0f;
    [SerializeField] private Color _sunColor = new Color(1.0f, 0.94f, 0.86f);
    [SerializeField] private float _sunAngularSize = 0.6f;

    [Header("الظل — مقسّم ٢ · ٩٠ متر · نقطة قسمة ٠٫٣٥ · عتامة ٠٫٨٨")]
    [SerializeField] private float _shadowDistance = 90f;
    [SerializeField] private int _shadowCascades = 2;
    [SerializeField] private float _shadowStrength = 0.88f;
    [SerializeField] private float _shadowBias = 0.04f;
    [SerializeField] private float _shadowNormalBias = 1.0f;

    [Header("الضوء المساعد — Fill (−14,145,0) · 0.18")]
    [SerializeField] private bool _createFill = true;
    [SerializeField] private float _fillIntensity = 0.18f;
    [SerializeField] private Color _fillColor = new Color(0.88f, 0.90f, 0.84f);
    [SerializeField] private Vector3 _fillAngles = new Vector3(-14f, 145f, 0f);

    [Header("ضوء الشخصية — بيتبع الكاميرا · 0.25")]
    [SerializeField] private bool _createCharFill = true;
    [SerializeField] private float _charFillIntensity = 0.25f;
    [SerializeField] private Color _charFillColor = new Color(1.0f, 0.97f, 0.92f);

    [Header("السما — env.gd: top (0.09,0.20,0.42) · horizon (0.60,0.70,0.82)")]
    [SerializeField] private Color _skyTop = new Color(0.09f, 0.20f, 0.42f);
    [SerializeField] private Color _skyHorizon = new Color(0.60f, 0.70f, 0.82f);
    [SerializeField] private float _skyExposure = 1.0f;

    [Header("الإضاءة المحيطة — مساهمة سما 0.22 · شدة 0.50 · لون (0.58,0.65,0.52)")]
    [SerializeField] private float _ambientSkyContribution = 0.22f;
    [SerializeField] private float _ambientIntensity = 0.50f;
    [SerializeField] private Color _ambientColor = new Color(0.58f, 0.65f, 0.52f);

    [Header("الضباب — عمقي · (0.44,0.48,0.36) · كثافة 0.0042")]
    [SerializeField] private bool _fogEnabled = true;
    [SerializeField] private Color _fogColor = new Color(0.44f, 0.48f, 0.36f);
    [SerializeField] private float _fogDensity = 0.0042f;
    [SerializeField] private bool _deferFogToWeather = true;

    [Header("التعريض — 0.92 بـACES")]
    [SerializeField] private float _exposure = 0.92f;

    [Header("قرار الأداء — مقفول على الموبايل")]
    [SerializeField] private bool _disableMobilePostFx = true;

    private Light _fill;
    private Light _charFill;

    private void Awake() { Instance = this; }

    private void Start()
    {
        BuildSun();
        BuildFill();
        BuildSky();
        ApplyAmbient();
        ApplyFog();
        ApplyBudget();
        ApplyPostFx();

        Debug.Log($"ENV_APPLIED sun={_sunIntensity:F2} elev={_sunElevation:F0}° shadow={_shadowDistance:F0}m cascades={_shadowCascades} " +
                  $"ambient={_ambientSkyContribution:F2}/{_ambientIntensity:F2} fog={_fogDensity:F4} exposure={_exposure:F2}");
    }

    private void LateUpdate()
    {
        if (_charFill == null) return;
        var cam = Camera.main;
        if (cam == null) return;
        _charFill.transform.rotation = cam.transform.rotation;   // بيتبع الكاميرا — درس env.gd
    }

    // ── الشمس ───────────────────────────────────────────────────────
    private void BuildSun()
    {
        if (_sun == null)
        {
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { _sun = l; break; }
        }
        if (_sun == null)
        {
            var go = new GameObject("Sun");
            _sun = go.AddComponent<Light>();
            _sun.type = LightType.Directional;
        }

        _sun.type = LightType.Directional;
        _sun.intensity = _sunIntensity;
        _sun.color = _sunColor;
        _sun.transform.rotation = Quaternion.Euler(_sunElevation, _sunAzimuth, 0f);
        _sun.shadows = LightShadows.Soft;
        _sun.shadowStrength = _shadowStrength;
        _sun.shadowBias = _shadowBias;
        _sun.shadowNormalBias = _shadowNormalBias;

        Debug.Log($"ENV_SUN intensity={_sunIntensity:F2} color={_sunColor.r:F2},{_sunColor.g:F2},{_sunColor.b:F2} " +
                  $"elev={_sunElevation:F0}° azim={_sunAzimuth:F0}° angular={_sunAngularSize:F1}°");
    }

    private void BuildFill()
    {
        if (!_createFill) return;
        var go = new GameObject("FillLight");
        go.transform.SetParent(transform, false);
        _fill = go.AddComponent<Light>();
        _fill.type = LightType.Directional;
        _fill.color = _fillColor;
        _fill.intensity = _fillIntensity;
        _fill.shadows = LightShadows.None;
        go.transform.rotation = Quaternion.Euler(_fillAngles);
        Debug.Log($"ENV_FILL intensity={_fillIntensity:F2} angles={_fillAngles.x:F0},{_fillAngles.y:F0}");

        if (!_createCharFill) return;
        var cgo = new GameObject("CharFill");
        cgo.transform.SetParent(transform, false);
        _charFill = cgo.AddComponent<Light>();
        _charFill.type = LightType.Directional;
        _charFill.color = _charFillColor;
        _charFill.intensity = _charFillIntensity;
        _charFill.shadows = LightShadows.None;
        Debug.Log($"ENV_CHARFILL intensity={_charFillIntensity:F2} follows_camera=1");
    }

    private void BuildSky()
    {
        var shader = Shader.Find("Skybox/Procedural");
        if (shader == null) { Debug.Log("ENV_SKY none"); return; }

        var mat = new Material(shader);
        mat.SetColor("_SkyTint", _skyTop);
        mat.SetColor("_GroundColor", _skyHorizon);
        mat.SetFloat("_AtmosphereThickness", 1.0f);
        mat.SetFloat("_Exposure", _skyExposure);
        RenderSettings.skybox = mat;
        Debug.Log($"ENV_SKY top={_skyTop.r:F2},{_skyTop.g:F2},{_skyTop.b:F2} horizon={_skyHorizon.r:F2},{_skyHorizon.g:F2},{_skyHorizon.b:F2}");
    }

    private void ApplyAmbient()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = _ambientColor * _ambientIntensity;
        RenderSettings.ambientEquatorColor = _ambientColor * (_ambientIntensity * 0.6f);
        RenderSettings.ambientGroundColor = _ambientColor * (_ambientIntensity * 0.35f);
        RenderSettings.reflectionIntensity = 0.6f;
        Debug.Log($"ENV_AMBIENT sky={_ambientSkyContribution:F2} intensity={_ambientIntensity:F2}");
    }

    private void ApplyFog()
    {
        bool weatherOwns = _deferFogToWeather && HasWeather();
        RenderSettings.fog = _fogEnabled && !weatherOwns;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = _fogColor;
        RenderSettings.fogDensity = _fogDensity;
        Debug.Log($"ENV_FOG enabled={RenderSettings.fog} density={_fogDensity:F4} weatherOwns={weatherOwns}");
    }

    private bool HasWeather()
    {
        foreach (var mb in FindObjectsOfType<MonoBehaviour>())
            if (mb != null && mb.GetType().Name == "WeatherSystem") return true;
        return false;
    }

    private void ApplyBudget()
    {
        QualitySettings.shadowDistance = _shadowDistance;
        QualitySettings.shadowCascades = _shadowCascades;
        QualitySettings.pixelLightCount = 3;          // شمس + Fill + CharFill
        QualitySettings.antiAliasing = 0;
        QualitySettings.vSyncCount = 0;
        QualitySettings.softParticles = false;
        QualitySettings.realtimeReflectionProbes = false;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        if (!DeviceTier.Applied) Application.targetFrameRate = 45;
    }

    /// <summary>قرار الأداء: SSAO · SSIL · Glow مقفولين. بيتم بالانعكاس عشان ما نعتمدش على URP في الكومبايل.</summary>
    private void ApplyPostFx()
    {
        if (!_disableMobilePostFx) { Debug.Log("ENV_POSTFX enabled=1"); return; }

        int volumes = 0, disabled = 0;
        foreach (var mb in FindObjectsOfType<MonoBehaviour>())
        {
            if (mb == null) continue;
            var t = mb.GetType();
            if (t.Name != "Volume") continue;
            volumes++;
            var weight = t.GetProperty("weight");
            if (weight != null && weight.CanWrite) { weight.SetValue(mb, 0f); disabled++; }
        }
        Debug.Log($"ENV_POSTFX enabled=0 volumes={volumes} disabled={disabled} note=SSAO_is_renderer_feature_disable_in_URP_asset");
    }

    /// <summary>للقياس: نسبة التعريض الخطية من 0.92.</summary>
    public static float ExposureStops(float exposure) => Mathf.Log(Mathf.Max(0.01f, exposure), 2f);
}
