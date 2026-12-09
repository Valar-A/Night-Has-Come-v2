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

        MenuClassroomVideo.Background(_root.transform);
        var frame = FigmaMenu.Rect(_root.transform, "Role Frame", 0, 0, 1920, 1080);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        MenuClassroomVideo.Glass(frame, 550, 75, 820, 925);
        var heading = MenuClassroomVideo.Label(frame, "YOUR ROLE", 540, 130, 840, 130, 59);
        heading.characterSpacing = 10;

        _title = (TextMeshProUGUI)MenuClassroomVideo.Label(frame, "Assigning role…", 550, 420, 820, 155, 76);
        _accent = FigmaMenu.Rect(frame, "Accent", 882, 603, 156, 3).gameObject.AddComponent<Image>();
        _accent.raycastTarget = false;
        _figmaArt = FigmaMenu.Rect(frame, "Role Artwork", 755, 287, 410, 645).gameObject.AddComponent<Image>();
        _figmaArt.preserveAspect = true;
        _figmaArt.raycastTarget = false;
        _figmaArt.enabled = false;
        _root.SetActive(false);
    }

    public void Show(PlayerRole? role)
    {
        if (!_root.activeSelf) _root.SetActive(true);
        if (role.HasValue && role == _shownRole) return;
        _shownRole = role;
        if (_figmaArt.sprite != null) Object.Destroy(_figmaArt.sprite);
        string asset = role switch
        {
            PlayerRole.Civilian => "Survivor",
            PlayerRole.Mafia => "Mafia",
            PlayerRole.Sheriff => "Sheriff",
            _ => null
        };
        _figmaArt.sprite = LoadCard(asset);
        _figmaArt.enabled = _figmaArt.sprite != null;
        _title.enabled = !_figmaArt.enabled;
        _accent.enabled = !_figmaArt.enabled;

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

    private static Sprite LoadCard(string asset)
    {
        if (asset == null) return null;
        var texture = Resources.Load<Texture2D>("FigmaUI/" + asset);
        if (texture == null) return null;

        var bounds = new Rect(texture.width * .394f, texture.height * .138f,
            texture.width * .212f, texture.height * .588f);
        return Sprite.Create(texture, bounds, new Vector2(.5f, .5f));
    }
}