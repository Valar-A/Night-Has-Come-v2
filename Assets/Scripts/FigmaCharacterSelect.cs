using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Character Selection screen from the HTML prototype (under ConnectScene/Lobby). Three cards per page, four pages,
// page marks, "Selected: <name>" and Confirm. It sits on top of CharacterSelectionUIManager's original slot
// buttons: Confirm presses the original button, so the networking (RPC_RequestCharacter) is unchanged.
internal sealed class FigmaCharacterSelect : MonoBehaviour
{
    private static int _openCount;
    internal static bool IsOpen => _openCount > 0;

    private void OnEnable() => _openCount++;
    private void OnDisable() => _openCount--;

    private const int PerPage = 3;

    [SerializeField] private RectTransform _content;
    [SerializeField] private CanvasGroup _fade;
    [SerializeField] private RawImage _background;
    [SerializeField] private FigmaMainWeather _weather;
    [SerializeField] private MenuLeaveDialog _leave;
    [SerializeField] private CastCard[] _cards = new CastCard[PerPage];
    [SerializeField] private MenuControl _previous, _next, _confirm, _back;
    [SerializeField] private TMP_Text _page, _selection;
    [SerializeField] private TMP_Text[] _marks = new TMP_Text[4];
    [SerializeField] private Image[] _markFills = new Image[4], _markLines = new Image[4];

    private Button[] _original;
    private GameObject[] _taken;
    private int _pageIndex, _selected = -1, _shownPage = -1;
    private bool _begun, _lastConfirm;
    private int _lastTaken;
    private Material _takenMaterial;

    private int Count => _original?.Length ?? CharacterSelectionCatalog.CharacterCount;
    private int Pages => (Count + PerPage - 1) / PerPage;

    // Run once by the Editor builder (Night Has Come > Build Menu Hierarchy); inactive until shown.
    internal static FigmaCharacterSelect Build(Transform canvas)
    {
        // A panel under ConnectScene's main Canvas, next to the menu panels (like Figma Game Menu).
        // Its own nested Canvas only keeps it drawn above the menu; scaling comes from the main Canvas.
        var root = new GameObject("Figma Character Selection", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var rect = (RectTransform)root.transform;
        rect.SetParent(canvas, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var nested = root.GetComponent<Canvas>();
        nested.overrideSorting = true;
        nested.sortingOrder = 120;
        var view = root.AddComponent<FigmaCharacterSelect>();
        view.BuildHierarchy(root);
        root.SetActive(false);
        return view;
    }

    private void BuildHierarchy(GameObject root)
    {
        _background = new GameObject("Live Classroom", typeof(RectTransform)).AddComponent<RawImage>();
        _background.transform.SetParent(root.transform, false);
        MenuKit.Stretch(_background.rectTransform);
        _background.raycastTarget = false;
        _weather = FigmaMainWeather.Build(root, _background);

        var frame = FigmaMenu.Rect(root.transform, "Design Frame", 0, 0, 1920, 1080);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        _content = FigmaMenu.Rect(frame, "Character Scene", 0, 0, 1920, 1080);
        _fade = _content.gameObject.AddComponent<CanvasGroup>();
        MenuKit.Atmosphere(_content,140,88,1120,590);
        MenuKit.Title(_content, "Character Selection");

        var grayscale=Resources.Load<Shader>("FigmaUI/AtmosphericTakenPortrait");
        if(grayscale!=null)_takenMaterial=new Material(grayscale){name="Atmospheric Taken Portrait"};
        for (int i = 0; i < PerPage; i++) _cards[i] = Card(i);

        _previous = MenuKit.Button(_content, "Previous characters", "←", 597, 610.9f, 42, 42, MenuKit.Style.Paging, 23);
        _next = MenuKit.Button(_content, "Next characters", "→", 731, 610.9f, 42, 42, MenuKit.Style.Paging, 23);
        _page = MenuKit.Text(_content, "Page Position", "01 / 04", 656.5f, 613.9f, 57, 15, MenuKit.Inter, 12, MenuKit.Blue, FontWeight.SemiBold);
        _page.alignment = TextAlignmentOptions.Center;
        _page.characterSpacing = 12;
        for (int i = 0; i < _marks.Length; i++)
        {
            float x = 649 + i * 19;
            _markFills[i] = MenuKit.Fill(_content, "Page Mark Fill " + (i + 1), x, 632.9f, 15, 17, Color.clear);
            _marks[i] = MenuKit.Text(_content, "Page Mark " + (i + 1), (i + 1).ToString(), x, 632.9f, 15, 17, MenuKit.Inter, 12, MenuKit.Muted);
            _marks[i].alignment = TextAlignmentOptions.Center;
            _markLines[i] = MenuKit.Fill(_content, "Page Mark Line " + (i + 1), x, 648.9f, 15, 1, Color.clear);
        }
        _selection = MenuKit.Text(_content, "Selection", "", 800, 621.4f, 274.2f, 21, MenuKit.Inter, 14, MenuKit.AccentLight);
        _selection.alignment = TextAlignmentOptions.MidlineRight;
        _confirm = MenuKit.Button(_content, "Confirm", "Confirm  →", 1086.2f, 610.9f, 103.8f, 42, MenuKit.Style.Primary);
        _back = MenuKit.Footer(_content);
        _leave = MenuLeaveDialog.Build(frame,_fade);
    }

    private CastCard Card(int slot)
    {
        float x = 180 + slot * 347;
        var root = MenuKit.Box(_content, "Character Card " + (slot + 1), x, 198.8f, 316, 375);
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;
        var fade = root.gameObject.AddComponent<CanvasGroup>();

        var lift = MenuKit.Box(root, "Card", 0, 0, 316, 375);
        var shadow = MenuKit.Layer(lift, "Card Shadow", new Color32(8, 12, 16, 80));
        shadow.rectTransform.offsetMin += Vector2.down * MenuKit.C(5);
        shadow.rectTransform.offsetMax += Vector2.down * MenuKit.C(5);
        var ring = MenuKit.Layer(lift, "Selected Ring", Color.clear, true, 1);
        MenuKit.Layer(lift, "Card Fill", new Color32(13, 26, 45, 255));
        var portrait = new GameObject("Portrait", typeof(RectTransform)).AddComponent<RawImage>();
        portrait.transform.SetParent(lift, false);
        FigmaMainMenu.Place(portrait.rectTransform, MenuKit.C(1), MenuKit.C(1), MenuKit.C(314), MenuKit.C(314));
        portrait.texture = Resources.Load<Texture2D>("FigmaUI/CharacterPortraits");
        portrait.raycastTarget = false;
        MenuKit.Fill(lift, "Portrait Divider", 1, 314, 314, 1, MenuKit.Line);
        var meta = MenuKit.Fill(lift, "Name Strip", 1, 284, 314, 90, Color.clear);
        meta.sprite=MenuKit.Wash;
        var name = MenuKit.Text(lift, "Name", "Aiden", 14, 307.1f, 290, 37, MenuKit.Serif, 30, MenuKit.Ink, FontWeight.Medium);
        MenuKit.Text(lift, "Role Hint", "Role revealed at game start", 14, 346.1f, 290, 17, MenuKit.Inter, 14, MenuKit.Muted);
        var edge = MenuKit.Layer(lift, "Card Border", Color.white, true);

        var badge = MenuKit.Box(lift, "Badge", 216, 12, 88, 30);
        var badgeFill = MenuKit.Layer(badge, "Badge Fill", MenuKit.Primary);
        var badgeEdge = MenuKit.Layer(badge, "Badge Border", Color.clear, true);
        var badgeText = MenuKit.Text(badge, "Badge Label", "Selected", 0, 0, 88, 30, MenuKit.Inter, 12, MenuKit.AccentLight);
        MenuKit.Stretch(badgeText.rectTransform);
        badgeText.alignment = TextAlignmentOptions.Center;
        var check = MenuKit.Box(badge, "Selected Check", 13, 10, 12, 10);
        var shortStroke = MenuKit.Fill(check, "Short Stroke", 0, 4, 5, 1.5f, MenuKit.AccentLight);
        shortStroke.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
        var longStroke = MenuKit.Fill(check, "Long Stroke", 3, 6, 9, 1.5f, MenuKit.AccentLight);
        longStroke.rectTransform.localRotation = Quaternion.Euler(0, 0, 46);
        badge.gameObject.SetActive(false);

        var card = root.gameObject.AddComponent<CastCard>();
        card.Configure(button, lift, fade, portrait, edge, ring, meta, badgeFill, badgeEdge, name, badgeText, check.gameObject, _takenMaterial);
        return card;
    }

    // Runtime wiring. originals are CharacterSelectionUIManager's ten scene buttons and taken its TakenOverlay objects.
    internal void Init(Button[] originals, GameObject[] taken)
    {
        _original = originals;
        _taken = taken;
        for (int i = 0; i < PerPage; i++)
        {
            int slot = i;
            _cards[i].Button.onClick.AddListener(() => { _selected = _pageIndex * PerPage + slot; Refresh(); });
        }
        _previous.Button.onClick.AddListener(() => ChangePage(-1));
        _next.Button.onClick.AddListener(() => ChangePage(1));
        _confirm.Button.onClick.AddListener(() =>
        {
            if (_selected >= 0 && _original[_selected].interactable) _original[_selected].onClick.Invoke();
        });
        _leave.Init(() => NetworkBootstrap.Instance?.LeaveToMainMenu());
        _back.Button.onClick.AddListener(() => _leave.Toggle());
    }

    internal void SetVisible(bool visible)
    {
        if (gameObject.activeSelf == visible) return;
        gameObject.SetActive(visible);
        if (!visible) return;
        if (!_begun) { _weather.Begin(); _weather.Home = false; _begun = true; }
        _shownPage = -1;
        Refresh();
        StartCoroutine(MenuKit.Arrive(_fade, _content));
        FocusFirstAvailable();
    }

    private void ChangePage(int direction)
    {
        _pageIndex = Mathf.Clamp(_pageIndex + direction, 0, Pages - 1);
        Refresh();
        FocusFirstAvailable();
    }

    private void FocusFirstAvailable()
    {
        var first = System.Array.Find(_cards, card => card.gameObject.activeSelf && card.Button.interactable);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first != null ? first.gameObject : _back.gameObject);
    }

    private bool Taken(int index) => _taken != null && index < _taken.Length && _taken[index] != null && _taken[index].activeSelf;

    private void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true || UnityEngine.InputSystem.Gamepad.current?.buttonEast.wasPressedThisFrame == true) _leave.Toggle();
    }

    private void LateUpdate()
    {
        if (_original != null && (_lastTaken != TakenMask() || _lastConfirm != CanConfirm())) Refresh();
    }

    private int TakenMask()
    {
        int mask=0;
        for(int i=0;i<Count;i++)if(Taken(i))mask|=1<<i;
        return mask;
    }

    private bool CanConfirm()=>_selected>=0 && _original[_selected].interactable;

    private void Refresh()
    {
        if (_original == null) return;
        if (_selected >= 0 && Taken(_selected)) _selected = -1;
        for (int i = 0; i < PerPage; i++)
        {
            int index = _pageIndex * PerPage + i;
            bool exists = index < Count;
            _cards[i].gameObject.SetActive(exists);
            if (exists) _cards[i].Show(index, CharacterSelectionCatalog.GetName(index), index == _selected, Taken(index));
        }
        if (_shownPage != _pageIndex)
        {
            _shownPage = _pageIndex;
            StartCoroutine(Deal());
        }
        _previous.Interactable = _pageIndex > 0;
        _next.Interactable = _pageIndex < Pages - 1;
        _page.text = $"{_pageIndex + 1:00} / {Pages:00}";
        int selectedPage = _selected < 0 ? -1 : _selected / PerPage;
        for (int i = 0; i < _marks.Length; i++)
        {
            bool exists = i < Pages;
            _marks[i].gameObject.SetActive(exists);
            _markFills[i].color = i == selectedPage ? (Color)MenuKit.Primary : Color.clear;
            _marks[i].color = i == selectedPage ? MenuKit.AccentLight : MenuKit.Muted;
            _markLines[i].color = i == _pageIndex ? (Color)MenuKit.Accent : Color.clear;
        }
        _selection.text = _selected < 0 ? "" : "Selected: " + CharacterSelectionCatalog.GetName(_selected);
        _lastTaken=TakenMask();
        _lastConfirm=CanConfirm();
        _confirm.Interactable=_lastConfirm;
    }

    // .card-deal: each card slides in from 12px right / 10px down over 240ms, 45ms apart.
    private IEnumerator Deal()
    {
        for (int i = 0; i < PerPage; i++)
        {
            var fade = _cards[i].Fade;
            var rect = (RectTransform)_cards[i].transform;
            Vector2 rest = new(MenuKit.C(180 + i * 347), -MenuKit.C(198.8f));
            fade.alpha = 0;
            StartCoroutine(Run(i * .045f, t =>
            {
                fade.alpha = t;
                rect.anchoredPosition = rest + new Vector2(MenuKit.C(12), -MenuKit.C(10)) * (1 - t);
            }));
        }
        yield break;
    }

    private static IEnumerator Run(float delay, System.Action<float> update)
    {
        update(0);
        if (delay > 0) yield return new WaitForSecondsRealtime(delay);
        yield return MainMenuTween.Run(.24f, update);
    }
}

