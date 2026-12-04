using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using DeadlineRush.Core;

namespace DeadlineRush.Atmosphere
{
    /// <summary>
    /// M11 — two independent axes:
    /// 1) WorldPhase drives Global Light 2D (color + intensity, flicker in Phase 3).
    /// 2) Stress drives URP Volume (Vignette / Film Grain / Chromatic Aberration).
    /// Listens only to EventBus. Never writes RunState.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class AtmosphereController : MonoBehaviour
    {
        public static AtmosphereController Instance { get; private set; }

        [SerializeField] AtmosphereConfig config;
        [SerializeField] Light2D globalLight2D;
        [SerializeField] Light fallbackLight;
        [SerializeField] Volume globalVolume;
        [SerializeField] Camera targetCamera;
        [Tooltip("Optional full-screen dimmer if the scene still uses a 3D URP renderer (Light2D needs a 2D Renderer).")]
        [SerializeField] SpriteRenderer overlayDimmer;

        WorldPhase _phase = WorldPhase.Phase1_18_20;
        int _stress = 10;
        float _baseIntensity = 1f;
        Color _baseColor = Color.white;
        float _brightness = 1f;
        bool _uses2DRenderer;
        float _glitchUntil;

        Vignette _vignette;
        FilmGrain _grain;
        ChromaticAberration _chroma;
        ColorAdjustments _colorAdj;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            RefreshSceneBindings();
        }

        void OnEnable()
        {
            if (Instance != this) return;
            EventBus.OnTimeChanged += HandleTimeChanged;
            EventBus.OnStatsChanged += HandleStatsChanged;
            EventBus.OnGameEventTriggered += HandleGameEvent;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        void OnDisable()
        {
            EventBus.OnTimeChanged -= HandleTimeChanged;
            EventBus.OnStatsChanged -= HandleStatsChanged;
            EventBus.OnGameEventTriggered -= HandleGameEvent;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        void Start()
        {
            PullBrightness();
            if (GameManager.Instance != null && GameManager.Instance.CurrentRun != null)
            {
                _phase = GameConfig.GetPhase(GameManager.Instance.CurrentRun.minute);
                _stress = GameManager.Instance.CurrentRun.stress;
            }
            ApplyPhase(_phase);
            ApplyStress(_stress);
        }

        void Update()
        {
            if (PullBrightness())
            {
                ApplyPhase(_phase);
                ApplyStress(_stress);
            }
            ApplyFlickerIfNeeded();
            ApplyGlitch();
        }

        void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshSceneBindings();
            ApplyPhase(_phase);
            ApplyStress(_stress);
        }

        void RefreshSceneBindings()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            EnsureVolumeOverrides();
            CacheLight();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        bool PullBrightness()
        {
            var mem = GameManager.Instance != null ? GameManager.Instance.Memory : null;
            float brightness = mem != null ? Mathf.Clamp(mem.brightness, 0.15f, 1.4f) : 1f;
            if (Mathf.Approximately(_brightness, brightness)) return false;
            _brightness = brightness;
            return true;
        }

        void CacheLight()
        {
            if (globalLight2D == null)
            {
                foreach (var light in FindObjectsByType<Light2D>())
                {
                    if (light.lightType != Light2D.LightType.Global) continue;
                    globalLight2D = light;
                    break;
                }
            }
        }

        void EnsureVolumeOverrides()
        {
            if (globalVolume == null)
                globalVolume = GetComponent<Volume>();
            if (globalVolume == null)
                globalVolume = gameObject.AddComponent<Volume>();

            globalVolume.isGlobal = true;
            globalVolume.priority = 10f;
            if (globalVolume.profile == null)
                globalVolume.profile = ScriptableObject.CreateInstance<VolumeProfile>();

            var profile = globalVolume.profile;
            _vignette = GetOrAdd<Vignette>(profile);
            _grain = GetOrAdd<FilmGrain>(profile);
            _chroma = GetOrAdd<ChromaticAberration>(profile);
            _colorAdj = GetOrAdd<ColorAdjustments>(profile);

            if (targetCamera != null &&
                targetCamera.TryGetComponent<UniversalAdditionalCameraData>(out var camData))
            {
                camData.renderPostProcessing = true;
                _uses2DRenderer = camData.scriptableRenderer != null && !(camData.scriptableRenderer is UniversalRenderer);
            }
        }

        static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T comp))
                comp = profile.Add<T>(true);
            return comp;
        }

        void HandleTimeChanged(int minute, WorldPhase phase)
        {
            _phase = phase;
            ApplyPhase(phase);
        }

        void HandleStatsChanged(int energy, int stress, int progress)
        {
            _stress = stress;
            ApplyStress(stress);
        }

        void HandleGameEvent(string eventId)
        {
            if (eventId == "E01" || eventId == "E06")
                _glitchUntil = Time.unscaledTime + 0.35f;
        }

        void ApplyGlitch()
        {
            var look = config != null ? config.GetStressLook(_stress) : null;
            if (look == null) return;

            float pulse = Mathf.Clamp01((_glitchUntil - Time.unscaledTime) / 0.35f);
            if (_grain != null)
                _grain.intensity.value = Mathf.Clamp01(look.filmGrain + 0.2f * pulse);
            if (_chroma != null)
                _chroma.intensity.value = Mathf.Clamp01(look.chromaticAberration + 0.15f * pulse);
        }

        void ApplyPhase(WorldPhase phase)
        {
            if (config == null) return;
            var look = config.GetPhaseLook(phase);
            if (look == null) return;

            _baseColor = look.lightColor;
            _baseIntensity = look.intensity;
            ApplyLight(_baseColor, _baseIntensity * _brightness);

            if (targetCamera != null)
                targetCamera.backgroundColor = look.cameraBackground;
        }

        void ApplyFlickerIfNeeded()
        {
            if (config == null) return;
            float intensity = _baseIntensity * _brightness;

            if (_phase == WorldPhase.Phase3_22_23)
            {
                float n = Mathf.PerlinNoise(Time.unscaledTime * config.flickerSpeed, 0.37f);
                intensity *= 1f + (n - 0.5f) * 2f * config.flickerAmplitude;
            }
            else if (_phase == WorldPhase.Phase4_23_24)
            {
                float n = Mathf.PerlinNoise(Time.unscaledTime * 2.2f, 1.1f);
                intensity *= 0.92f + n * 0.12f;
            }

            ApplyLight(_baseColor, intensity);
        }

        void ApplyLight(Color color, float intensity)
        {
            if (globalLight2D != null)
            {
                globalLight2D.color = color;
                globalLight2D.intensity = Mathf.Max(0.02f, intensity);
            }

            if (_colorAdj != null)
            {
                _colorAdj.colorFilter.Override(_uses2DRenderer ? Color.white : Color.Lerp(Color.white, color, 0.55f));
                float exposure = _uses2DRenderer
                    ? Mathf.Log(_brightness, 2f) * 0.25f
                    : Mathf.Log(Mathf.Max(0.12f, intensity), 2f) * 0.65f;
                _colorAdj.postExposure.Override(exposure);
            }

            if (fallbackLight != null && !_uses2DRenderer)
            {
                fallbackLight.color = color;
                fallbackLight.intensity = Mathf.Max(0.02f, intensity);
            }

            if (overlayDimmer != null)
            {
                float darkness = Mathf.Clamp01(1f - intensity * 0.65f);
                var c = color;
                c.a = darkness * 0.55f;
                overlayDimmer.color = c;
            }
        }

        void ApplyStress(int stress)
        {
            if (config == null) return;
            var look = config.GetStressLook(stress);
            if (look == null) return;

            if (_vignette != null)
            {
                _vignette.intensity.overrideState = true;
                _vignette.smoothness.overrideState = true;
                _vignette.color.overrideState = true;
                _vignette.rounded.overrideState = true;
                _vignette.intensity.value = look.vignette;
                _vignette.smoothness.value = 0.35f;
                _vignette.color.value = look.vignetteColor;
                _vignette.rounded.value = true;
            }

            if (_grain != null)
            {
                _grain.type.overrideState = true;
                _grain.intensity.overrideState = true;
                _grain.type.value = stress >= 81 ? FilmGrainLookup.Large01 : FilmGrainLookup.Medium1;
                _grain.intensity.value = look.filmGrain;
            }

            if (_chroma != null)
            {
                _chroma.intensity.overrideState = true;
                _chroma.intensity.value = look.chromaticAberration;
            }

            if (_colorAdj != null)
            {
                _colorAdj.saturation.overrideState = true;
                _colorAdj.contrast.overrideState = true;
                _colorAdj.saturation.value = look.saturation;
                _colorAdj.contrast.value = stress >= 81 ? 12f : (stress >= 61 ? 6f : 0f);
            }

        }
    }
}
