using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

internal sealed class MenuClassroomVideo : MonoBehaviour
{
    private static MenuClassroomVideo _shared;
    private Material _clear, _glass;
    private RenderTexture _frame;
    private VideoPlayer _player;
    private TMP_FontAsset _serif;

    private static MenuClassroomVideo Shared
    {
        get
        {
            if (_shared != null) return _shared;
            var root = new GameObject("Shared Classroom Video");
            DontDestroyOnLoad(root);
            _shared = root.AddComponent<MenuClassroomVideo>();
            return _shared;
        }
    }

    private void Awake()
    {
        var clip = Resources.Load<VideoClip>("FigmaUI/ClassroomLoop");
        var shader = Resources.Load<Shader>("FigmaUI/MenuVideoGlass");
        if (clip == null || shader == null)
        {
            Debug.LogError("Classroom video or menu glass shader is missing.");
            return;
        }

        int width = (int)clip.width;
        int height = (int)clip.height;
        _frame = new RenderTexture(width, height, 0)
        {
            name = "Shared Classroom Frames",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        _frame.Create();
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = _frame;
        GL.Clear(false, true, new Color(.025f, .028f, .034f));
        RenderTexture.active = previous;
        _clear = new Material(shader);
        _glass = new Material(shader);
        _clear.SetFloat("_VideoAspect", (float)width / height);
        _glass.SetFloat("_VideoAspect", (float)width / height);
        _glass.SetFloat("_Glass", 1f);
        _player = gameObject.AddComponent<VideoPlayer>();
        _player.playOnAwake = false;
        _player.clip = clip;
        _player.isLooping = true;
        _player.waitForFirstFrame = true;
        _player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        _player.audioOutputMode = VideoAudioOutputMode.None;
        _player.renderMode = VideoRenderMode.RenderTexture;
        _player.targetTexture = _frame;
        _player.aspectRatio = VideoAspectRatio.Stretch;
        _player.Play();
    }

    internal static RawImage Background(Transform parent) => Surface(parent, "Classroom Video", 0, 0, 1920, 1080, false);

    internal static RawImage Glass(Transform parent, float x, float y, float w, float h) =>
        Surface(parent, "Frosted Glass", x, y, w, h, true);

    private static RawImage Surface(Transform parent, string name, float x, float y, float w, float h, bool glass)
    {
        var video = Shared;
        var image = FigmaMenu.Rect(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
        image.texture = video._frame;
        image.material = glass ? video._glass : video._clear;
        image.color = video._frame != null ? Color.white : new Color(.04f, .045f, .05f);
        image.raycastTarget = !glass;
        return image;
    }

    internal static TMP_Text Label(Transform parent, string text, float x, float y, float w, float h, float size)
    {
        var label = FigmaMenu.Rect(parent, "Text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        var video = Shared;
        if (video._serif == null)
        {
            var font = Resources.Load<Font>("FigmaUI/CormorantGaramond");
            if (font != null) video._serif = TMP_FontAsset.CreateFontAsset(font);
        }
        if (video._serif != null) label.font = video._serif;
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(212, 215, 221, 255);
        label.raycastTarget = false;
        return label;
    }

    internal static void Header(Transform parent, string title)
    {
        var label = Label(parent, title, 260, 103, 1400, 125, 58);
        label.characterSpacing = 10;
        var rule = FigmaMenu.Rect(parent, "Silver Rule", 285, 256, 1350, 2).gameObject.AddComponent<Image>();
        rule.color = new Color(1f, 1f, 1f, .28f);
        rule.raycastTarget = false;
    }

    private void OnDestroy()
    {
        if (_player != null) _player.targetTexture = null;
        if (_frame != null)
        {
            _frame.Release();
            Destroy(_frame);
        }
        if (_clear != null) Destroy(_clear);
        if (_glass != null) Destroy(_glass);
        if (_serif != null) Destroy(_serif);
        if (_shared == this) _shared = null;
    }
}
