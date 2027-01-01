// PATH: Assets/_Project/Scripts/World/EnvironmentRig.cs
// بيتحقق منه: إضاءة وضباب وشمس مضبوطين للموبايل، وكل رقم متسجل في اللوج عشان يتقارن بالأداء.
using UnityEngine;
using Awlamy.BattleRoyale.Weather;

/// <summary>
/// البيئة والإضاءة — بيظبط الشمس والضباب والإضاءة المحيطة وإعدادات الجودة لمستوى موبايل.
/// مش بيعمل خبز إضاءة ولا ظل لحظي متعدد — كله محسوب على ميزانية جهاز متوسط.
/// سطور التحقق: ENV_APPLIED · ENV_SUN · ENV_SKY · ENV_FOG
/// </summary>
[DefaultExecutionOrder(-50)]
public class EnvironmentRig : MonoBehaviour
{
    public static EnvironmentRig Instance { get; private set; }

    [Header("الشمس")]
    [SerializeField] private Light _sun;
    [SerializeField] private float _sunIntensity = 1.15f;
    [SerializeField] private Color _sunColor = new Color(1f, 0.96f, 0.88f);
    [SerializeField] private Vector3 _sunAngles = new Vector3(48f, 130f, 0f);

    [Header("الظل — ميزانية الموبايل")]
    [Tooltip("أقصى مسافة ظل. ٣٥ متر كافية للعب القريب وبتوفر كتير")]
    [SerializeField] private float _shadowDistance = 35f;
    [SerializeField] private int _shadowCascades = 1;
    [SerializeField] private float _shadowStrength = 0.75f;
    [SerializeField] private LightShadows _shadowType = LightShadows.Soft;

    [Header("الضباب")]
    [SerializeField] private bool _fogEnabled = true;
    [SerializeField] private Color _fogColor = new Color(0.62f, 0.72f, 0.82f);
    [SerializeField] private float _fogStart = 60f;
    [SerializeField] private float _fogEnd = 320f;

    [Header("الإضاءة المحيطة")]
    [SerializeField] private Color _ambientColor = new Color(0.52f, 0.56f, 0.62f);
    [SerializeField] private float _ambientIntensity = 1f;

    [Header("ميزانية الجودة")]
    [SerializeField] private int _pixelLightCount = 2;
    [SerializeField] private int _antiAliasing = 0;
    [SerializeField] private int _targetFrameRate = 45;
    [Tooltip("لو WeatherSystem شغال، الضباب بيتساب له")]
    [SerializeField] private bool _deferFogToWeather = true;

    private void Awake() { Instance = this; }

    private void Start()
    {
        ApplySun();
        ApplyFog();
        ApplyAmbient();
        ApplyBudget();
        Debug.Log($"ENV_APPLIED shadowDist={_shadowDistance:F0} cascades={_shadowCascades} pixelLights={_pixelLightCount} aa={_antiAliasing} fps={_targetFrameRate}");
    }

    private void ApplySun()
    {
        if (_sun == null)
        {
            var found = FindObjectOfType<Light>();
            if (found != null && found.type == LightType.Directional) _sun = found;
        }
        if (_sun == null) { Debug.Log("ENV_SUN none"); return; }

        _sun.type = LightType.Directional;
        _sun.intensity = _sunIntensity;
        _sun.color = _sunColor;
        _sun.transform.rotation = Quaternion.Euler(_sunAngles);
        _sun.shadows = _shadowType;
        _sun.shadowStrength = _shadowStrength;
        Debug.Log($"ENV_SUN intensity={_sunIntensity:F2} shadow={_shadowType} angles={_sunAngles.x:F0},{_sunAngles.y:F0}");
    }

    private void ApplyFog()
    {
        bool weatherOwns = _deferFogToWeather && FindObjectOfType<WeatherSystem>() != null;
        RenderSettings.fog = _fogEnabled && !weatherOwns;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = _fogColor;
        RenderSettings.fogStartDistance = _fogStart;
        RenderSettings.fogEndDistance = _fogEnd;
        Debug.Log($"ENV_FOG enabled={RenderSettings.fog} start={_fogStart:F0} end={_fogEnd:F0} weatherOwns={weatherOwns}");
    }

    private void ApplyAmbient()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = _ambientColor * _ambientIntensity;
        RenderSettings.reflectionIntensity = 0.6f;
        Debug.Log("ENV_SKY ambient=flat");
    }

    private void ApplyBudget()
    {
        QualitySettings.shadowDistance = _shadowDistance;
        QualitySettings.shadowCascades = _shadowCascades;
        QualitySettings.pixelLightCount = _pixelLightCount;
        QualitySettings.antiAliasing = _antiAliasing;
        QualitySettings.vSyncCount = 0;
        QualitySettings.softParticles = false;
        QualitySettings.realtimeReflectionProbes = false;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;

        // لو DeviceTier شغال، سيبله معدل الإطارات
        if (!DeviceTier.Applied) Application.targetFrameRate = _targetFrameRate;
    }
}
