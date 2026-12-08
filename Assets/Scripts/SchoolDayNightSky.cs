using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

using Phase = NetworkGameManager.GamePhase;

[RequireComponent(typeof(Light))]
public sealed class SchoolDayNightSky : MonoBehaviour
{
    private static readonly int SunDirection = Shader.PropertyToID("_SunDirection");
    private static readonly int MoonDirection = Shader.PropertyToID("_MoonDirection");
    private static readonly int Zenith = Shader.PropertyToID("_Zenith");
    private static readonly int Horizon = Shader.PropertyToID("_Horizon");
    private static readonly int Night = Shader.PropertyToID("_Night");

    private static readonly Color DayZenith = new(0.12f, 0.39f, 0.78f);
    private static readonly Color DayHorizon = new(0.62f, 0.83f, 0.98f);
    private static readonly Color TwilightZenith = new(0.25f, 0.22f, 0.47f);
    private static readonly Color TwilightHorizon = new(0.96f, 0.43f, 0.22f);
    private static readonly Color NightZenith = new(0.025f, 0.045f, 0.13f);
    private static readonly Color NightHorizon = new(0.12f, 0.18f, 0.32f);
    private static readonly Color Moonlight = new(0.49f, 0.66f, 1f);
    private static readonly Vector3 FixedMoonDirection = new Vector3(-0.62f, 0.56f, 0.55f).normalized;

    private Light _light;
    private Material _sky;
    private Material _previousSky;
    private Light _previousSun;
    private AmbientMode _previousAmbientMode;
    private Color _previousSkyColor, _previousEquatorColor, _previousGroundColor;
    private Scene _lightingScene;
    private Light _connectLight;
    private Vector3 _initialRotation;
    private Color _initialLightColor;
    private float _initialLightIntensity;
    private bool _initialColorTemperature;
    private bool _hasSample;

    private void Awake()
    {
        _light = GetComponent<Light>();
        _initialRotation = transform.eulerAngles;
        _initialLightColor = _light.color;
        _initialLightIntensity = _light.intensity;
        _initialColorTemperature = _light.useColorTemperature;

        Shader shader = Resources.Load<Shader>("SchoolDayNightSky");
        if (shader != null && shader.isSupported)
            _sky = new Material(shader);
    }

    private void LateUpdate()
    {
        var game = NetworkGameManager.Instance;
        if (_sky == null || game == null || !game.IsReady || game.Object == null || !game.Object.IsValid)
            return;

        if (!game.TryGetSkyClock(out Phase phase, out float progress))
        {
            // Retain the last frame of the sky when the match ends.
            if (_hasSample && game.CurrentPhase == Phase.GameOver)
                ApplyLightingSettings();
            return;
        }

        if (!_hasSample)
        {
            // ConnectScene stays loaded underneath the school in Fusion's simulation scene.
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light != _light && light.enabled && light.type == LightType.Directional
                    && light.name == "Directional Light"
                    && (light.gameObject.scene == gameObject.scene || light.gameObject.scene.name == "ConnectScene"))
                {
                    _connectLight = light;
                    _connectLight.enabled = false;
                    break;
                }
            }
            _hasSample = true;
        }

        float sunAngle;
        float darkness;
        float twilight;
        switch (phase)
        {
            case Phase.Sunset:
                sunAngle = Mathf.Lerp(161f, 184f, progress);
                darkness = Mathf.SmoothStep(0f, 1f, progress);
                twilight = 1f - darkness * 0.65f;
                break;
            case Phase.Night:
                sunAngle = Mathf.Lerp(-20f, -2f, Mathf.SmoothStep(0f, 1f, progress));
                darkness = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, progress));
                twilight = Mathf.Max(0.35f * (1f - Mathf.Clamp01(progress * 8f)), 1f - darkness);
                break;
            default:
                sunAngle = Mathf.Lerp(-2f, 161f, progress);
                darkness = 0f;
                twilight = Mathf.Max(1f - Mathf.Clamp01(progress * 6f), Mathf.InverseLerp(0.78f, 1f, progress));
                break;
        }

        Vector3 sun = Orbit(sunAngle);
        Vector3 moon = FixedMoonDirection;
        Color top = Color.Lerp(Color.Lerp(DayZenith, NightZenith, darkness), TwilightZenith, twilight * 0.55f);
        Color horizon = Color.Lerp(Color.Lerp(DayHorizon, NightHorizon, darkness), TwilightHorizon, twilight * 0.82f);
        _sky.SetVector(SunDirection, sun);
        _sky.SetVector(MoonDirection, moon);
        _sky.SetColor(Zenith, top);
        _sky.SetColor(Horizon, horizon);
        _sky.SetFloat(Night, darkness);

        float sunHeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.06f, 0.5f, sun.y));
        float moonHeight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.05f, 0.5f, moon.y));
        Vector3 lightDirection = darkness >= 0.65f ? moon : sun;
        lightDirection.y = Mathf.Max(0.12f, lightDirection.y);
        transform.rotation = Quaternion.LookRotation(-lightDirection, Vector3.up);
        _light.useColorTemperature = false;
        _light.color = Color.Lerp(Color.Lerp(new Color(1f, 0.56f, 0.29f), Color.white, sunHeight), Moonlight, darkness);
        _light.intensity = Mathf.Lerp(0.18f + 0.98f * sunHeight, 0.06f + 0.18f * moonHeight, darkness);

        ApplyLightingSettings();
    }

    private static Vector3 Orbit(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return Vector3.up * Mathf.Sin(radians) + new Vector3(0.82f, 0f, 0.57f).normalized * Mathf.Cos(radians);
    }

    private void ApplyLightingSettings()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (_lightingScene != activeScene)
        {
            _lightingScene = activeScene;
            _previousSky = RenderSettings.skybox;
            _previousSun = RenderSettings.sun;
            _previousAmbientMode = RenderSettings.ambientMode;
            _previousSkyColor = RenderSettings.ambientSkyColor;
            _previousEquatorColor = RenderSettings.ambientEquatorColor;
            _previousGroundColor = RenderSettings.ambientGroundColor;
        }

        if (RenderSettings.skybox != _sky) RenderSettings.skybox = _sky;
        if (RenderSettings.sun != _light) RenderSettings.sun = _light;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        float daylight = 1f - _sky.GetFloat(Night);
        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.15f, 0.19f, 0.32f), new Color(0.53f, 0.62f, 0.75f), daylight);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.10f, 0.12f, 0.22f), new Color(0.34f, 0.39f, 0.47f), daylight);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.07f, 0.08f, 0.14f), new Color(0.22f, 0.23f, 0.27f), daylight);
    }

    private void OnDisable()
    {
        if (!_hasSample) return;

        if (_lightingScene == SceneManager.GetActiveScene() && RenderSettings.skybox == _sky)
        {
            RenderSettings.skybox = _previousSky;
            RenderSettings.sun = _previousSun;
            RenderSettings.ambientMode = _previousAmbientMode;
            RenderSettings.ambientSkyColor = _previousSkyColor;
            RenderSettings.ambientEquatorColor = _previousEquatorColor;
            RenderSettings.ambientGroundColor = _previousGroundColor;
        }

        if (_connectLight != null) _connectLight.enabled = true;
        transform.eulerAngles = _initialRotation;
        _light.color = _initialLightColor;
        _light.intensity = _initialLightIntensity;
        _light.useColorTemperature = _initialColorTemperature;
        _lightingScene = default;
        _hasSample = false;
    }

    private void OnDestroy()
    {
        if (_sky != null) Destroy(_sky);
    }
}
