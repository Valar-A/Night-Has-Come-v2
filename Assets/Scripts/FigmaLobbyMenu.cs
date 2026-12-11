using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// "Enter the lobby" screen, ported from the HTML prototype (prototype.js showPlay + theme.css .menu-button).
// All positions are CSS pixels at 1440x810; C() converts them to the 1920x1080 canvas.
internal sealed class FigmaLobbyMenu : MonoBehaviour
{
    internal static readonly Color32 Ink = new(233, 244, 255, 255);
    internal static readonly Color32 Muted = new(173, 190, 208, 255);
    internal static readonly Color32 Accent = new(127, 184, 240, 255);
    internal static readonly Color32 AccentLight = new(185, 222, 255, 255);
    private static readonly string[] Names = { "Join Lobby", "Create Lobby", "Browse Lobby" };
    private static readonly string[] Titles = { "Join Lobby", "Create Lobby", "Browse Lobbies" };

    // Scene references, filled by the Editor builder.
    [SerializeField] private LobbyCard[] _cards = new LobbyCard[3];
    [SerializeField] private RectTransform _scene;
    [SerializeField] private CanvasGroup _sceneFade;

    // Runtime state.
    private LobbyCard _highlight, _pointer;
    private Coroutine _enter;

    // Build-time only.
    private TMP_FontAsset _serif, _inter;
    private Sprite _restSprite, _hoverSprite;

    internal static float C(float css) => FigmaMainMenu.Css(css);

    internal static FigmaLobbyMenu Prepare(RectTransform root) =>
        root.TryGetComponent(out FigmaLobbyMenu lobby) ? lobby : Build(root);

    // Creates the Enter the Lobby hierarchy under the page (run by the Editor builder).
    internal static FigmaLobbyMenu Build(RectTransform root)
    {
        var lobby = root.gameObject.AddComponent<FigmaLobbyMenu>();
        lobby.BuildHierarchy(root);
        return lobby;
    }

    private void BuildHierarchy(RectTransform root)
    {
        _serif = FigmaMainMenu.MakeFont("CormorantGaramond", "Enter the lobby");
        _inter = FigmaMainMenu.MakeFont("InterMenu", "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.←↑↓›");
        _restSprite = GradientSprite("Lobby Card Rest", new Color32(26, 44, 69, 245), new Color32(12, 23, 40, 245));
        _hoverSprite = GradientSprite("Lobby Card Hover", new Color32(28, 56, 91, 155), new Color32(21, 43, 69, 0));

        foreach (Transform child in root)
            if (System.Array.IndexOf(Names, child.name) < 0 && child.name != "Exit" && child.name != "Status")
                child.gameObject.SetActive(false);

        _scene = FigmaMenu.Rect(root, "Lobby Scene", 0, 0, 1920, 1080);
        _scene.SetAsFirstSibling();
        _sceneFade = _scene.gameObject.AddComponent<CanvasGroup>();
        _sceneFade.blocksRaycasts = false;
        // h1: Cormorant 400, 64px, letter-spacing -.025em, line box top 113.4px (baseline ~164.6px).
        MenuKit.Atmosphere(_scene, 140, 78, 760, 410);
        var title = FigmaMainMenu.Text(_scene, "TMP Lobby Title", "Enter the lobby", C(180), C(164.6f - .924f * 64),
            C(700), C(80), _serif, C(64), Ink);
        title.alignment = TextAlignmentOptions.TopLeft;
        title.characterSpacing = -2.5f;
        // The bundled Cormorant renders lighter than the browser's 400 weight; thicken the SDF face to match.
        var titleMaterial = new Material(title.fontSharedMaterial) { name = "Lobby Title (Dilate)" };
        titleMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, .14f);
        title.fontSharedMaterial = titleMaterial;

        for (int i = 0; i < 3; i++)
        {
            var button = root.Find(Names[i]).GetComponent<Button>();
            _cards[i] = BuildCard(button, i);
        }
        var back = root.Find("Exit").GetComponent<Button>();
        BuildFooter(root, back);

        for (int i = 0; i < 3; i++)
            Link(_cards[i].Button, i == 0 ? back : _cards[i - 1].Button, i == 2 ? back : _cards[i + 1].Button);
        Link(back, _cards[2].Button, _cards[0].Button);
    }

    private static void Link(Selectable item, Selectable up, Selectable down) =>
        item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };

    private LobbyCard BuildCard(Button button, int index)
    {
        var rect = (RectTransform)button.transform;
        foreach (Transform child in rect) child.gameObject.SetActive(false);
        FigmaMainMenu.Place(rect, C(180), C(203 + index * 77), C(620), C(77));
        rect.localScale = Vector3.one;
        if (button.targetGraphic == null) button.targetGraphic = button.gameObject.AddComponent<Image>();
        button.targetGraphic.color = Color.clear;
        button.targetGraphic.raycastTarget = true;
        button.transition = Selectable.Transition.None;

        // "Card" carries the hover lift and the press scale; the button keeps a still hit area.
        var card = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>();
        card.SetParent(rect, false);
        card.anchorMin = Vector2.zero;
        card.anchorMax = Vector2.one;
        card.offsetMin = card.offsetMax = Vector2.zero;
        card.pivot = new Vector2(.5f, .5f);

        var shadow = FigmaMainMenu.Fill(card, "Shadow 0 4px 0", 0, C(4), C(620), C(69), new Color32(7, 10, 13, 255));
        var rest = FigmaMainMenu.Fill(card, "Gradient 102deg", 0, 0, C(620), C(69), Color.white);
        rest.gameObject.SetActive(false);
        shadow.gameObject.SetActive(false);
        var hover = FigmaMainMenu.Fill(card, "Hover Gradient", 0, 0, C(620), C(69), Color.clear);
        hover.sprite = _hoverSprite;
        var edges = new[]
        {
            FigmaMainMenu.Fill(card, "Border Top", 0, 0, C(620), C(1), Color.white),
            FigmaMainMenu.Fill(card, "Border Bottom", 0, C(76), C(620), C(1), Color.white),
            FigmaMainMenu.Fill(card, "Border Left", 0, 0, C(1), C(69), Color.white),
            FigmaMainMenu.Fill(card, "Border Right", C(619), 0, C(1), C(69), Color.white),
        };
        var inset = FigmaMainMenu.Fill(card, "Inset Accent", 0, C(16), C(2), C(45), Color.clear);

        // Grid 42px | 1fr | 24px, gap 15, inside 1px border + padding 11/17/11/12.
        foreach (var edge in edges) if (edge.name != "Border Bottom") edge.gameObject.SetActive(false);
        BuildIcon(card, index);
        var name = FigmaMainMenu.Text(card, "Title", Titles[index], C(70), 0, C(480), C(77), _inter, C(18), Ink);
        name.alignment = TextAlignmentOptions.MidlineLeft;
        name.fontStyle = FontStyles.Bold;
        var arrow = FigmaMainMenu.Text(card, "Arrow", "›", C(578), 0, C(24), C(77), _inter, C(19), Accent);
        arrow.alignment = TextAlignmentOptions.MidlineRight;

        var effect = button.gameObject.AddComponent<LobbyCard>();
        effect.Configure(this, button, card, shadow, hover, edges, inset, arrow.rectTransform, name.rectTransform);
        return effect;
    }

    private static void BuildIcon(RectTransform card, int index)
    {
        Color32 light = AccentLight;
        const float cx = 29; // center of the 42px symbol column minus its 9px right padding
        switch (index)
        {
            case 0: // .door-icon: 14x18, 1.5px border, open bottom, 3px knob at right 2 / top 8
                float x = cx - 7, y = 34.5f - 9;
                FigmaMainMenu.Fill(card, "Door Top", C(x), C(y), C(14), C(1.5f), light);
                FigmaMainMenu.Fill(card, "Door Left", C(x), C(y), C(1.5f), C(18), light);
                FigmaMainMenu.Fill(card, "Door Right", C(x + 12.5f), C(y), C(1.5f), C(18), light);
                FigmaMainMenu.Fill(card, "Door Knob", C(x + 14 - 1.5f - 2 - 3), C(y + 1.5f + 8), C(3), C(3), light);
                break;
            case 1: // fullwidth plus, drawn as two 1.5px strokes
                FigmaMainMenu.Fill(card, "Plus H", C(cx - 6), C(34.5f - .75f), C(12), C(1.5f), light);
                FigmaMainMenu.Fill(card, "Plus V", C(cx - .75f), C(34.5f - 6), C(1.5f), C(12), light);
                break;
            default: // ≡
                for (int i = -1; i <= 1; i++)
                    FigmaMainMenu.Fill(card, "Bars", C(cx - 5), C(34.5f - .6f + i * 4), C(10), C(1.2f), light);
                break;
        }
    }

    private void BuildFooter(RectTransform root, Button back)
    {
        FigmaMainMenu.Fill(_scene, "Footer Rule", C(180), C(746), C(1080), C(1), new Color32(133, 173, 216, 34));
        var keys = FigmaMainMenu.Text(_scene, "Keybar", "<b>ESC / B</b><space=0.25em> Back<space=1.5em><b>ENTER</b><space=0.25em> Select"
            + "<space=1.5em><b>←↑↓→</b><space=0.25em> Navigate", C(760), C(746), C(500), C(64), _inter, C(12), Ink);
        keys.alignment = TextAlignmentOptions.MidlineRight;
        keys.alpha = .68f;

        var rect = (RectTransform)back.transform;
        foreach (Transform child in rect) child.gameObject.SetActive(false);
        FigmaMainMenu.Place(rect, C(180), C(757.7f), C(64), C(40.6f));
        rect.localScale = Vector3.one;
        if (back.targetGraphic == null) back.targetGraphic = back.gameObject.AddComponent<Image>();
        back.targetGraphic.color = Color.clear;
        back.targetGraphic.raycastTarget = true;
        back.transition = Selectable.Transition.None;
        var arrow = FigmaMainMenu.Text(rect, "Back Arrow", "←", C(4), 0, C(20), C(40.6f), _inter, C(17), AccentLight);
        var label = FigmaMainMenu.Text(rect, "Back Label", "Back", C(28), 0, C(40), C(40.6f), _inter, C(13), Muted);
        back.gameObject.AddComponent<LobbyBack>().Configure(this, back, label);
    }

    // CSS linear-gradient(102deg, from, to 78%) as a 128x1 texture.
    private static Sprite GradientSprite(string name, Color32 from, Color32 to)
    {
        const int width = 128;
        var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
        for (int x = 0; x < width; x++)
            texture.SetPixel(x, 0, Color.Lerp(from, to, Mathf.Clamp01(x / (width - 1f) / .78f)));
        texture.Apply(false, false);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, 1), Vector2.one * .5f);
        sprite.name = name;
        return sprite;
    }

    internal void Enter()
    {
        if (_enter != null) StopCoroutine(_enter);
        Highlight(null);
        _pointer = null;
        _enter = StartCoroutine(EnterRoutine());
    }

    // .scene arrive (240ms, 18px rise) and .menu-button menu-in (240ms, -16px/4px, 45ms stagger + 55ms).
    private IEnumerator EnterRoutine()
    {
        EventSystem.current?.SetSelectedGameObject(_cards[0].gameObject);
        Vector2 sceneRest = Vector2.zero;
        float start = Time.unscaledTime;
        while (true)
        {
            float elapsed = Time.unscaledTime - start;
            float t = MainMenuTween.CssEase(Mathf.Clamp01(elapsed / .24f));
            _sceneFade.alpha = t;
            _scene.anchoredPosition = sceneRest + Vector2.down * C(18) * (1 - t);
            bool done = elapsed >= .24f;
            for (int i = 0; i < _cards.Length; i++)
            {
                float local = Mathf.Clamp01((elapsed - (.055f + i * .045f)) / .24f);
                _cards[i].Arrive(MainMenuTween.CssEase(local));
                done &= local >= 1;
            }
            if (done) break;
            yield return null;
        }
        _enter = null;
    }

    internal void PointAt(LobbyCard card)
    {
        _pointer = card;
        Highlight(card);
    }

    internal void PointerLeft(LobbyCard card)
    {
        if (_pointer != card) return;
        _pointer = null;
        if (_highlight == card) Highlight(null);
    }

    internal void NavigateTo(LobbyCard card)
    {
        _pointer = null;
        Highlight(card);
    }

    internal void Deselect(LobbyCard card)
    {
        if (_highlight == card && _pointer != card) Highlight(null);
    }

    internal void Highlight(LobbyCard card)
    {
        if (_highlight == card) return;
        _highlight?.SetHot(false);
        _highlight = card;
        card?.SetHot(true);
    }

    private void OnDisable()
    {
        Highlight(null);
        _pointer = null;
    }
}
