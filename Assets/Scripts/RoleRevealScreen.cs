using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class RoleRevealScreen
{
    private readonly GameObject _root;
    private readonly TextMeshProUGUI _title;
    private readonly UnityEngine.UI.Image _accent;
    private PlayerRole? _shownRole;
    private readonly Image _figmaArt;

    public RoleRevealScreen()
    {
        _root = new GameObject("Role Reveal", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Object.DontDestroyOnLoad(_root);

        Canvas canvas = _root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = _root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        AddImage("Backdrop", _root.transform, Vector2.zero, Vector2.one,
            new Color32(9, 12, 18, 255)).raycastTarget = true;

        RectTransform panel = AddImage("Role Card", _root.transform,
            new Vector2(0.15f, 0.26f), new Vector2(0.85f, 0.74f),
            new Color32(20, 26, 36, 255)).rectTransform;

        _accent = AddImage("Accent", panel, new Vector2(0.44f, 0.16f),
            new Vector2(0.56f, 0.171f), new Color32(145, 160, 181, 255));

        TextMeshProUGUI heading = AddText("Heading", panel, new Vector2(0.08f, 0.64f),
            new Vector2(0.92f, 0.83f), 36);
        heading.text = "YOUR ROLE";
        heading.characterSpacing = 8;
        heading.color = new Color32(185, 196, 213, 255);

        _title = AddText("Role Name", panel, new Vector2(0.08f, 0.25f),
            new Vector2(0.92f, 0.65f), 106);
        _title.fontStyle = FontStyles.Bold;
        _title.text = "Assigning role…";
        _title.color = new Color32(222, 229, 240, 255);

        var frame = FigmaMenu.Rect(_root.transform, "Figma Role Frame", 0, 0, 1920, 1080);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        _figmaArt = FigmaMenu.Rect(frame, "Role Artwork", 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
        frame.gameObject.SetActive(false);
    }

    public void Show(PlayerRole? role)
    {
        if (!_root.activeSelf) _root.SetActive(true);
        if (role == _shownRole) return;
        _shownRole = role;
        if (_figmaArt.sprite != null) Object.Destroy(_figmaArt.sprite);
        string asset = role switch
        {
            PlayerRole.Civilian => "Survivor",
            PlayerRole.Mafia => "Mafia",
            PlayerRole.Sheriff => "Sheriff",
            _ => null
        };
        _figmaArt.sprite = asset != null ? FigmaMenu.LoadArt(asset) : null;
        _figmaArt.transform.parent.gameObject.SetActive(_figmaArt.sprite != null);

        (string name, Color32 color) = role switch
        {
            PlayerRole.Mafia => ("MAFIA", new Color32(255, 113, 125, 255)),
            PlayerRole.Civilian => ("SURVIVOR", new Color32(169, 232, 178, 255)),
            PlayerRole.Doctor => ("DOCTOR", new Color32(124, 225, 235, 255)),
            PlayerRole.Sheriff => ("SHERIFF", new Color32(255, 210, 129, 255)),
            _ => ("Assigning role…", new Color32(222, 229, 240, 255))
        };

        _title.text = name;
        _title.color = color;
        _accent.color = color;
    }

    public void Hide() => _root.SetActive(false);

    public void Destroy()
    {
        Hide();
        if (_figmaArt.sprite != null) Object.Destroy(_figmaArt.sprite);
        Object.Destroy(_root);
    }

    private static UnityEngine.UI.Image AddImage(string name, Transform parent,
        Vector2 min, Vector2 max, Color32 color)
    {
        RectTransform rect = AddRect(name, parent, min, max);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI AddText(string name, Transform parent,
        Vector2 min, Vector2 max, float maxSize)
    {
        RectTransform rect = AddRect(name, parent, min, max);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 12;
        text.fontSizeMax = maxSize;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform AddRect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }
}
