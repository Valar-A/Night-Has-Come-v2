using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class FigmaMainWeather : MonoBehaviour
{
    internal const string ReduceFlashingKey = "NightHasCome.ReduceFlashing";
    private static readonly int Crop = Shader.PropertyToID("_Crop");
    private static readonly int Parallax = Shader.PropertyToID("_Parallax");
    private static readonly int WeatherTime = Shader.PropertyToID("_WeatherTime");
    private static readonly int Flash = Shader.PropertyToID("_Flash");
    private static readonly int NearFlash = Shader.PropertyToID("_NearFlash");
    private static readonly int HomeShade = Shader.PropertyToID("_Home");
    private bool _home = true;
    private readonly List<PendingThunder> _pending = new();
    private readonly List<PlayingThunder> _playing = new();
    // Scene references, filled by the Editor builder.
    [SerializeField] private RawImage _surface;
    [SerializeField] private Texture2D _image;
    private Material _material;
    private bool _begun;
    private static bool _sessionAudioUnlocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAudioUnlock() => _sessionAudioUnlocked = false;

    private AudioSource _rain, _thunder;
    private AudioClip _rainClip;
    private float _origin, _nextStrike, _lastStrike = float.NegativeInfinity, _fade;
    private bool _close, _quiet, _hasStruck, _unlocked, _paused, _systemReducedMotion;
    private float _pauseStarted;
    private Vector2 _offset, _from, _target;
    private float _parallaxStart;
    private int _width, _height;
    private const int SampleRate = 44100;

    private readonly struct PendingThunder
    {
        internal readonly float Due;
        internal readonly Task<float[]> Samples;
        internal PendingThunder(float due, Task<float[]> samples) { Due = due; Samples = samples; }
    }
    private readonly struct PlayingThunder
    {
        internal readonly AudioClip Clip;
        internal readonly float End;
        internal PlayingThunder(AudioClip clip, float end) { Clip = clip; End = end; }
    }

    internal float FlashStrength { get; private set; }

    // weather.js: strikes are close only on the main menu, and other screens get 28% of the light.
    internal bool Home
    {
        get => _home;
        set { _home = value; if (_material != null) _material.SetFloat(HomeShade, value ? 1 : 0); }
    }
    internal bool ReduceFlashing
    {
        get => PlayerPrefs.GetInt(ReduceFlashingKey, 0) != 0;
        set => PlayerPrefs.SetInt(ReduceFlashingKey, value ? 1 : 0);
    }
    internal bool ReducedMotion => _systemReducedMotion || PlayerPrefs.GetInt("NightHasCome.ReduceMotion", 0) != 0;

    // Build time: wire the classroom image and the LiveClassroom shader material onto the background.
    internal static FigmaMainWeather Build(GameObject owner, RawImage surface)
    {
        var weather = owner.AddComponent<FigmaMainWeather>();
        weather._surface = surface;
        weather._image = Resources.Load<Texture2D>("FigmaUI/PrototypeClassroom");
        var shader = Resources.Load<Shader>("FigmaUI/LiveClassroom");
        surface.texture = weather._image;
        surface.color = weather._image == null ? new Color32(7, 15, 28, 255) : Color.white;
        if (shader != null) surface.material = new Material(shader) { name = "Live Classroom" };
        return weather;
    }

    // Runtime: work on a copy of the saved material so Play mode never edits the asset, then start the clock.
    internal void Begin()
    {
        if (_surface.material != null && _surface.material.shader.name == "FigmaUI/LiveClassroom")
        {
            _material = new Material(_surface.material);
            _surface.material = _material;
            _material.SetFloat(HomeShade, _home ? 1 : 0);
        }
        _systemReducedMotion = SystemReducedMotion();
        _origin = Time.unscaledTime;
        _nextStrike = _origin + UnityEngine.Random.Range(3f, 6f);
        _begun = true;
    }

    private void Update()
    {
        if (!_begun) return;
        if (_surface == null || _paused) return;
        float now = Time.unscaledTime;
        if (!_unlocked && (_sessionAudioUnlocked || FirstInput())) UnlockAudio();
        if (now >= _nextStrike) Trigger(now);
        UpdateAudio(now);
        if (_surface.isActiveAndEnabled && _material != null) Render(now);
    }

    private bool FirstInput() => Keyboard.current?.anyKey.wasPressedThisFrame == true
        || Mouse.current?.leftButton.wasPressedThisFrame == true
        || Mouse.current?.rightButton.wasPressedThisFrame == true
        || Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true
        || Gamepad.current?.buttonSouth.wasPressedThisFrame == true
        || Gamepad.current?.buttonEast.wasPressedThisFrame == true
        || Gamepad.current?.dpad.up.wasPressedThisFrame == true
        || Gamepad.current?.dpad.down.wasPressedThisFrame == true;

    private void Trigger(float now)
    {
        _close = _home && _surface.isActiveAndEnabled && (!_hasStruck || UnityEngine.Random.value < .68f);
        _quiet = ReduceFlashing || ReducedMotion;
        _lastStrike = now;
        _hasStruck = true;
        _fade = UnityEngine.Random.Range(.44f, .73f);
        _nextStrike = now + UnityEngine.Random.Range(5f, 7f);
        float delay = _close ? UnityEngine.Random.Range(1f, 1.9f) : UnityEngine.Random.Range(2.4f, 4f);
        bool close = _close;
        uint seed = unchecked((uint)UnityEngine.Random.Range(int.MinValue, int.MaxValue));
        _pending.Add(new PendingThunder(now + delay, Task.Run(() => MakeThunder(SampleRate, close, seed))));
    }

    private float Strength(float now) => RawStrength(now) * (_home ? 1 : .28f);

    private float RawStrength(float now)
    {
        float elapsed = now - _lastStrike;
        if (_quiet || ReduceFlashing || ReducedMotion)
            return .075f * (elapsed < .170f ? MainMenuTween.Ease(elapsed / .170f)
                : Mathf.Pow(Mathf.Max(0, 1 - (elapsed - .170f) / .680f), 2));
        float first = elapsed < .094f ? Mathf.Pow(Mathf.Sin(Mathf.PI * elapsed / .094f), 1.25f) * .72f : 0;
        float second = elapsed < .124f ? 0 : elapsed < .173f ? MainMenuTween.Ease((elapsed - .124f) / .049f)
            : Mathf.Pow(Mathf.Max(0, 1 - (elapsed - .173f) / _fade), 2);
        return (_close ? .62f : .31f) * Mathf.Max(first, second);
    }

    private void Render(float now)
    {
        if (_width != Screen.width || _height != Screen.height)
        {
            _width = Screen.width;
            _height = Screen.height;
            if (_image != null && _width > 0 && _height > 0)
            {
                float cover = Mathf.Max((float)_width / _image.width, (float)_height / _image.height);
                float x = _width / (cover * _image.width);
                float y = _height / (cover * _image.height);
                _material.SetVector(Crop, new Vector4((1 - x) * .52f, (1 - y) * .46f, x, y));
            }
        }

        Vector2 target = Vector2.zero;
        if (!ReducedMotion && Mouse.current != null && _width > 0 && _height > 0)
        {
            Vector2 mouse = Mouse.current.position.ReadValue();
            target = new Vector2((Mathf.Clamp01(mouse.x / _width) - .5f) * -15 / _width,
                ((1 - Mathf.Clamp01(mouse.y / _height)) - .5f) * -10 / _height);
        }
        if (target != _target)
        {
            _from = _offset;
            _target = target;
            _parallaxStart = now;
        }
        _offset = Vector2.LerpUnclamped(_from, _target, MainMenuTween.CssEase((now - _parallaxStart) / .76f));
        FlashStrength = Strength(now);
        _material.SetVector(Parallax, new Vector4(_offset.x, _offset.y, 0, 0));
        _material.SetFloat(WeatherTime, ReducedMotion ? 8.4f : now - _origin);
        _material.SetFloat(Flash, FlashStrength);
        _material.SetFloat(NearFlash, _close ? 1 : 0);
    }

    private static float WeatherGain => PlayerPrefs.GetInt("NightHasCome.WeatherMuted", 0) != 0 ? 0
        : Mathf.Clamp01(PlayerPrefs.GetFloat("NightHasCome.WeatherVolume", .38f));

    private void UnlockAudio()
    {
        _unlocked = true;
        _sessionAudioUnlocked = true;
        _rain = gameObject.AddComponent<AudioSource>();
        _thunder = gameObject.AddComponent<AudioSource>();
        _rain.playOnAwake = _thunder.playOnAwake = false;
        _rain.spatialBlend = _thunder.spatialBlend = 0;
        _rain.loop = true;
        _rainClip = NewClip("Classroom rain", MakeRain(SampleRate));
        _rain.clip = _rainClip;
        _rain.volume = WeatherGain * .18f;
        _rain.Play();
    }

    private void UpdateAudio(float now)
    {
        if (_rain != null) _rain.volume = WeatherGain * .18f;
        if (_thunder != null) _thunder.volume = WeatherGain;
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            var entry = _pending[i];
            if (now < entry.Due || !entry.Samples.IsCompleted) continue;
            _pending.RemoveAt(i);
            if (!_unlocked || entry.Samples.Status != TaskStatus.RanToCompletion) continue;
            var clip = NewClip("Classroom thunder", entry.Samples.Result);
            _thunder.PlayOneShot(clip);
            _playing.Add(new PlayingThunder(clip, now + clip.length + .1f));
        }
        for (int i = _playing.Count - 1; i >= 0; i--)
        {
            if (now < _playing[i].End) continue;
            Destroy(_playing[i].Clip);
            _playing.RemoveAt(i);
        }
    }

    private static AudioClip NewClip(string name, float[] samples)
    {
        var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float[] MakeRain(int rate)
    {
        var samples = new float[rate * 4];
        var random = new System.Random();
        float low = 0, mid = 0, filtered = 0;
        float cutoff = (float)(1 - Math.Exp(-2 * Math.PI * 3200 / rate));
        for (int i = 0; i < samples.Length; i++)
        {
            float noise = (float)(random.NextDouble() * 2 - 1);
            low += (noise - low) * .038f;
            mid += (noise - mid) * .19f;
            filtered += ((mid - low) * .58f + noise * .14f - filtered) * cutoff;
            samples[i] = filtered;
        }
        int seam = (int)Math.Round(rate * .012);
        for (int i = 0; i < seam; i++)
        {
            float fade = (float)i / seam;
            samples[i] *= fade;
            samples[samples.Length - 1 - i] *= fade;
        }
        return samples;
    }

    internal static float[] MakeThunder(int rate, bool close, uint seed)
    {
        double duration = close ? 4.3 : 3.6;
        var samples = new float[(int)Math.Round(rate * duration)];
        var cutoffs = new double[] { 60, 600, 1050, 1900, 3800 };
        for (int i = 0; i < cutoffs.Length; i++) cutoffs[i] = 1 - Math.Exp(-2 * Math.PI * cutoffs[i] / rate);
        var first = new float[cutoffs.Length];
        var second = new float[cutoffs.Length];
        var crack = close ? new float[samples.Length] : null;
        int block = (int)Math.Round(rate * .10);
        var blocks = new double[(samples.Length + block - 1) / block];
        double Noise()
        {
            seed = unchecked(seed * 1664525 + 1013904223);
            return seed / 2147483648.0 - 1;
        }
        var knots = new List<(double time, double volume)> { (0, 1 + Noise() * .08) };
        while (knots[^1].time < duration) knots.Add((knots[^1].time + 1.25 + (Noise() + 1) * .9, 1 + Noise() * .08));
        for (int i = 0; i < samples.Length; i++)
        {
            double value = Noise();
            for (int band = 0; band < cutoffs.Length; band++)
            {
                first[band] = (float)(first[band] + (value - first[band]) * cutoffs[band]);
                second[band] = (float)(second[band] + (first[band] - second[band]) * cutoffs[band]);
            }
            samples[i] = (float)(second[1] - second[0] + (second[3] - second[2]) * (close ? .12 : .07));
            blocks[i / block] += (double)samples[i] * samples[i];
            if (crack != null && i < rate * .23)
            {
                double t = (double)i / rate;
                double transient = (1 - Math.Exp(-t / .004)) * Math.Exp(-t / .053) * (1 - t / .23);
                crack[i] = (float)((first[4] - first[1]) * transient * .98);
            }
        }

        for (int i = 0; i < blocks.Length; i++)
            blocks[i] = .14 / Math.Max(.025, Math.Sqrt(blocks[i] / Math.Min(block, samples.Length - i * block)));
        static double Smooth(double x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        int segment = 0;
        double peak = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double t = (double)i / rate;
            while (t >= knots[segment + 1].time) segment++;
            var a = knots[segment];
            var b = knots[segment + 1];
            double drift = a.volume + (b.volume - a.volume) * Smooth((t - a.time) / (b.time - a.time));
            double position = Math.Max(0, (double)i / block - .5);
            int index = (int)position;
            double correction = blocks[index] + (blocks[Math.Min(index + 1, blocks.Length - 1)] - blocks[index]) * (position - index);
            double shape = close ? Smooth((t - .03) / .32) * Math.Exp(-Math.Max(0, t - .35) / .96)
                : Smooth(t / .78) * Math.Exp(-Math.Max(0, t - .78) / .88);
            double tail = Smooth((duration - t) / (close ? .70 : 1));
            double value = Math.Tanh(samples[i] * correction * drift * shape * tail * (close ? 1.8 : 1.25)
                + (crack == null ? 0 : crack[i]));
            samples[i] = (float)value;
            peak = Math.Max(peak, Math.Abs(value));
        }
        double gain = (close ? .96 : .50) / Math.Max(.01, peak);
        for (int i = 0; i < samples.Length; i++) samples[i] = (float)(samples[i] * gain);
        return samples;
    }

    private static bool SystemReducedMotion()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        int enabled = 1;
        return SystemParametersInfo(0x1042, 0, ref enabled, 0) && enabled == 0;
#else
        return false;
#endif
    }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, ref int value, uint flags);
#endif

    private void OnApplicationPause(bool pause)
    {
        float now = Time.unscaledTime;
        if (pause)
        {
            _pauseStarted = now;
            if (_rain != null) _rain.Pause();
            if (_thunder != null) _thunder.Pause();
        }
        else if (_paused)
        {
            float elapsed = now - _pauseStarted;
            _origin += elapsed;
            _lastStrike += elapsed;
            _nextStrike += elapsed;
            for (int i = 0; i < _pending.Count; i++)
                _pending[i] = new PendingThunder(_pending[i].Due + elapsed, _pending[i].Samples);
            for (int i = 0; i < _playing.Count; i++)
                _playing[i] = new PlayingThunder(_playing[i].Clip, _playing[i].End + elapsed);
            if (_rain != null) _rain.UnPause();
            if (_thunder != null) _thunder.UnPause();
        }
        _paused = pause;
    }

    private void OnDestroy()
    {
        Destroy(_material);
        if (_rain != null) { _rain.Stop(); Destroy(_rain); }
        if (_thunder != null) { _thunder.Stop(); Destroy(_thunder); }
        Destroy(_rainClip);
        foreach (var item in _playing) Destroy(item.Clip);
    }
}

