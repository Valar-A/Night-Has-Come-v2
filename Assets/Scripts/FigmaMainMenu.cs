using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class FigmaMainMenu : MonoBehaviour
{
    private static readonly Color32 Ink = new(233, 244, 255, 255);
    private static readonly Color32 TitleInk = new(227, 241, 255, 255);
    private static readonly Color32 RestInk = new(197, 216, 233, 255);
    private static readonly Color32 Rose = new(242, 168, 172, 255);
    private static readonly Color32 Ice = new(127, 184, 240, 255);
    private static readonly Color32 Muted = new(173, 190, 208, 255);
    // Scene references, filled once by the Editor builder (Night Has Come > Build Menu Hierarchy).
    [SerializeField] private Button[] _buttons = new Button[3];
    [SerializeField] private RectTransform _homeFrame;
    [SerializeField] private CanvasGroup _homeFade;
    [SerializeField] private FigmaMainWeather _weather;
    [SerializeField] private CanvasGroup _group;
    [SerializeField] private GameObject _dialog;
    [SerializeField] private Button _cancel, _confirm;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private Vector2 _rest;
    [SerializeField] private RawImage _background;

    // Runtime state.
    private GameObject _previousFocus;
    private MainMenuAction _highlight, _pointer;
    private bool _transitioning;

    // Build-time only.
    private TMP_FontAsset _serif, _inter;
    private Sprite _borderSprite;

    internal RawImage Background => _background;
    internal FigmaMainWeather Weather => _weather;
    internal bool DialogOpen => _dialog != null && _dialog.activeSelf;

    // Returns the baked view if the scene already has one; otherwise builds it (fallback for an unbaked scene).
    internal static FigmaMainMenu Prepare(RectTransform root, GameObject owner) =>
        root.TryGetComponent(out FigmaMainMenu main) ? main : Build(root, owner);

    // Creates the Main Menu hierarchy under the page. Run by the Editor builder, so no runtime wiring here.
    internal static FigmaMainMenu Build(RectTransform root, GameObject owner)
    {
        var main = root.gameObject.AddComponent<FigmaMainMenu>();
        main.BuildHierarchy(root, owner);
        return main;
    }

    // Runtime wiring: listeners and delegates cannot be stored in the scene.
    internal void Init(Action exit)
    {
        _cancel.onClick.AddListener(CloseDialog);
        _confirm.onClick.AddListener(() => exit());
        _weather.Begin();
    }

    private void BuildHierarchy(RectTransform root, GameObject owner)
    {
        if (!root.TryGetComponent(out _group)) _group = root.gameObject.AddComponent<CanvasGroup>();
        _serif = MakeFont("CormorantGaramond", "THE NIGASCOMExit Gm?");
        _inter = MakeFont("InterMenu", "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz? .");
        _borderSprite = BuildBorder();
        string[] names = { "Play", "Game Options", "Exit" };
        foreach (Transform child in root)
            if (child.name != "Play" && child.name != "Game Options" && child.name != "Exit" && child.name != "Status")
                child.gameObject.SetActive(false);

        // The live rain/lightning room is shared by every ported screen, so it sits behind all pages.
        var background = FigmaMenu.Rect(root.parent, "Live Classroom", 0, 0, 1920, 1080).gameObject.AddComponent<RawImage>();
        background.raycastTarget = false;
        background.transform.SetAsFirstSibling();
        _background = background;
        _weather = FigmaMainWeather.Build(owner, background);

        _homeFrame = FigmaMenu.Rect(root, "Home Frame", 0, 0, 1920, 1080);
        _homeFade = _homeFrame.gameObject.AddComponent<CanvasGroup>();
        _rest = _homeFrame.anchoredPosition;
        _title = Text(_homeFrame, "TMP Main Title", "THE NIGHT\nHAS COME", Css(180), Css(113.4f),
            Css(742), Css(173.58f), _serif, Css(88.56f), TitleInk);
        _title.characterSpacing = 9;
        _title.lineSpacing = -22;
        ApplyFontWeight(_title);
        if (_serif != null)
            Underlay(_title, new Color32(143, 202, 255, 28), 1f, 0f);
        Fill(_homeFrame, "Title Rule", Css(180), Css(810 * .507f - 24), Css(72), Css(1),
            new Color32(128, 187, 245, 117));

        float[] widths = { 90.453125f, 250.0625f, 82.4375f };
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i];
            var button = root.Find(name).GetComponent<Button>();
            _buttons[i] = button;
            button.transform.SetParent(_homeFrame, false);
            var rect = (RectTransform)button.transform;
            float width = widths[i];
            Place(rect, Css(180), Css(810 * .507f + i * (52 + 13)), Css(width), Css(52));
            // CSS scales around the center. Adjust the anchor position when switching pivots.
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition += new Vector2(Css(width / 2), -Css(26));
            foreach (Transform child in button.transform) child.gameObject.SetActive(false);
            button.targetGraphic.color = Color.clear;
            var backplate = Fill(button.transform, "Hover Navy", 0, 0, Css(width), Css(52), Color.clear);
            var label = Text(button.transform, "TMP Menu Label", name.ToUpperInvariant(), 0, 0,
                Css(width), Css(52), _inter, Css(26), i == 2 ? Rose : RestInk);
            ApplyFontWeight(label);
            label.characterSpacing = 12;
            var marker = Fill(button.transform, "Focus Marker", -Css(10), Css(26), 0, Css(1), Color.clear);
            marker.rectTransform.pivot = new Vector2(1, .5f);
            AttachAction(button, label, backplate, marker, i == 2 ? Rose : RestInk);
        }

        for (int i = 0; i < _buttons.Length; i++)
            Link(_buttons[i], _buttons[(i + 2) % 3], _buttons[(i + 1) % 3]);
        BuildDialog(root);
    }

    // The Canvas scales a 1920×1080 reference frame to the 1440×810 comparison view.
    internal static float Css(float pixel) => pixel * 4f / 3f;

    private static void ApplyFontWeight(TMP_Text text) => text.fontWeight = FontWeight.Medium;

    internal static Material Underlay(TMP_Text text, Color color, float softness, float dilate)
    {
        if (text.font == null || text.fontSharedMaterial == null) return null;
        var material = new Material(text.fontSharedMaterial);
        material.name = text.name + " Underlay";
        material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        material.SetColor(ShaderUtilities.ID_UnderlayColor, color);
        material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, softness);
        material.SetFloat(ShaderUtilities.ID_UnderlayDilate, dilate);
        text.fontSharedMaterial = material;
        text.UpdateMeshPadding();
        return material;
    }

    // One TMP font asset per font file, shared by every screen (the builder saves each one as an asset).
    private static readonly System.Collections.Generic.Dictionary<string, TMP_FontAsset> Fonts = new();

    // Lets the Editor builder reuse the font assets it saved earlier instead of creating duplicates.
    internal static void UseFont(string name, TMP_FontAsset asset) => Fonts[name] = asset;

    internal static TMP_FontAsset MakeFont(string name, string characters)
    {
        if (!Fonts.TryGetValue(name, out var asset) || asset == null)
        {
            var source = Resources.Load<Font>("FigmaUI/" + name);
            if (source == null) return null;
            asset = TMP_FontAsset.CreateFontAsset(source);
            asset.name = name + " SDF";
            Fonts[name] = asset;
        }
        asset.TryAddCharacters(characters);
        return asset;
    }

    private static Sprite BuildBorder()
    {
        const int size = 8;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Menu Border" };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = x == 0 || y == 0 || x == size - 1 || y == size - 1
                    ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100,
            0, SpriteMeshType.FullRect, Vector4.one * 2, false);
        sprite.name = "Menu Border";
        return sprite;
    }

    private void BuildDialog(RectTransform root)
    {
        var backdrop = Fill(root, "Exit Confirmation", 0, 0, 1920, 1080, new Color32(1, 4, 9, 175));
        backdrop.raycastTarget = true;
        _dialog = backdrop.gameObject;
        _dialog.AddComponent<CanvasGroup>().ignoreParentGroups = true;
        var panel = Fill(backdrop.transform, "Exit Panel", 692, 408, 536, 264, new Color32(19, 36, 56, 255));
        Slice(panel.transform, 536, 264, new Color32(107, 157, 206, 255));
        Text(panel.transform, "Exit Title", "Exit Game?", 36, 35, 464, 61, _serif, 51, Ink);
        Text(panel.transform, "Exit Message", "End this session and close the game.", 36, 103, 464, 38,
            _inter, 18.7f, Muted);
        _cancel = DialogButton(panel.transform, "Cancel", 225, false);
        _confirm = DialogButton(panel.transform, "Exit Game", 372, true);
        Link(_cancel, _confirm, _confirm);
        Link(_confirm, _cancel, _cancel);
        _dialog.SetActive(false);
    }

    private Button DialogButton(Transform parent, string name, float x, bool danger)
    {
        var image = Fill(parent, name, x, 169, 128, 56,
            danger ? new Color32(52, 32, 43, 255) : new Color32(16, 30, 49, 255));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var emphasis = Slice(image.transform, 128, 56, Color.clear);
        var label = Text(image.transform, "Label", danger ? "Exit" : "Cancel", 0, 0, 128, 56,
            _inter, 18.7f, danger ? Rose : Ink);
        label.alignment = TextAlignmentOptions.Center;
        AttachAction(button, label, emphasis, null, danger ? Rose : Ink);
        return button;
    }

    private Image Slice(Transform parent, float width, float height, Color color)
    {
        var edge = Fill(parent, "Sliced Border", 0, 0, width, height, color);
        edge.sprite = _borderSprite;
        edge.type = Image.Type.Sliced;
        return edge;
    }

    private void AttachAction(Button button, TMP_Text label, Image surface, Image marker, Color rest)
    {
        button.transition = Selectable.Transition.None;
        var effect = button.gameObject.AddComponent<MainMenuAction>();
        effect.Configure(this, button, label, surface, marker, rest);
    }

    private static void Link(Button button, Selectable previous, Selectable next) =>
        button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous,
            selectOnDown = next, selectOnLeft = previous, selectOnRight = next };

    internal void OpenDialog()
    {
        if (_transitioning || DialogOpen) return;
        _previousFocus = EventSystem.current?.currentSelectedGameObject;
        Highlight(null);
        _pointer = null;
        foreach (var button in _buttons) button.interactable = false;
        _dialog.SetActive(true);
        Focus(_cancel, true);
    }

    internal void CloseDialog()
    {
        if (!DialogOpen) return;
        Highlight(null);
        _pointer = null;
        _dialog.SetActive(false);
        foreach (var button in _buttons) button.interactable = true;
        if (_previousFocus != null && _previousFocus.TryGetComponent<Button>(out var previous))
            Focus(previous, false);
        else
            Focus(_buttons[0], false);
        _previousFocus = null;
    }

    private static void Focus(Button button, bool visible)
    {
        var events = EventSystem.current;
        if (events == null) return;
        events.SetSelectedGameObject(button.gameObject, visible ? new AxisEventData(events) : null);
    }

    internal IEnumerator Enter()
    {
        _transitioning = true;
        _group.interactable = _group.blocksRaycasts = false;
        if (_weather.ReducedMotion)
        {
            _homeFade.alpha = 1;
        }
        else
        {
            StartCoroutine(Breathe());
            yield return MainMenuTween.Run(.24f, value =>
            {
                _homeFade.alpha = value;
                _homeFrame.anchoredPosition = _rest + Vector2.down * (Css(18) * (1 - value));
                _homeFrame.localRotation = Quaternion.Euler(-2.5f * (1 - value), 0, 0);
            });
        }
        _group.interactable = _group.blocksRaycasts = true;
        _transitioning = false;
        Focus(_buttons[0], false);
    }

    internal IEnumerator Leave()
    {
        _transitioning = true;
        Highlight(null);
        _pointer = null;
        _group.interactable = _group.blocksRaycasts = false;
        EventSystem.current?.SetSelectedGameObject(null);
        yield return MainMenuTween.Run(.16f, value =>
        {
            _homeFade.alpha = 1 - value;
            _homeFrame.anchoredPosition = _rest + Vector2.up * (Css(12) * value);
        });
        _homeFrame.anchoredPosition = _rest;
        _transitioning = false;
    }

    private IEnumerator Breathe()
    {
        float time = 0;
        while (true)
        {
            _title.alpha = Mathf.Lerp(.85f, 1, MainMenuTween.Curve(Mathf.PingPong(time / 2.5f, 1), .42f, 0, .58f, 1));
            time += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    internal void PointAt(MainMenuAction item, PointerEventData data)
    {
        _pointer = item;
        EventSystem.current?.SetSelectedGameObject(item.gameObject, data);
        Highlight(item);
    }

    internal void PointerLeft(MainMenuAction item)
    {
        if (_pointer != item) return;
        _pointer = null;
        if (_highlight == item) Highlight(null);
    }

    internal void NavigateTo(MainMenuAction item)
    {
        _pointer = null;
        Highlight(item);
    }

    internal void Deselect(MainMenuAction item)
    {
        if (_highlight == item && _pointer != item) Highlight(null);
    }

    private void Highlight(MainMenuAction item)
    {
        if (_highlight == item) { item?.SetFocus(true); return; }
        _highlight?.Clear();
        _highlight = item;
        item?.SetFocus(true);
    }

    internal static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    internal static TMP_Text Text(Transform parent, string name, string content, float x, float y,
        float width, float height, TMP_FontAsset font, float size, Color color)
    {
        var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        Place(label.rectTransform, x, y, width, height);
        if (font != null) label.font = font;
        label.text = content;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    internal static Image Fill(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        Place(image.rectTransform, x, y, width, height);
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}

internal static class MainMenuTween
{
    internal static float Ease(float value)
    {
        float remaining = 1 - Mathf.Clamp01(value);
        return 1 - remaining * remaining * remaining;
    }

    internal static float CssEase(float value) => Curve(value, .215f, .61f, .355f, 1);

    internal static float Curve(float x, float x1, float y1, float x2, float y2)
    {
        if (x <= 0 || x >= 1) return Mathf.Clamp01(x);
        static float Bezier(float t, float a, float b)
        {
            float u = 1 - t;
            return 3 * u * u * t * a + 3 * u * t * t * b + t * t * t;
        }
        float lo = 0, hi = 1;
        for (int i = 0; i < 14; i++)
        {
            float mid = (lo + hi) * .5f;
            if (Bezier(mid, x1, x2) < x) lo = mid;
            else hi = mid;
        }
        return Bezier((lo + hi) * .5f, y1, y2);
    }

    internal static IEnumerator Run(float duration, Action<float> update)
    {
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            update(CssEase(elapsed / duration));
            yield return null;
        }
        update(1);
    }
}
