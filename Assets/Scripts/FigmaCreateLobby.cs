using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Create Lobby screen from the HTML prototype: players stepper (5-10), Mafia 2/3 (3 needs 7+ players),
// Public/Private, Confirm. The hierarchy is built once by the Editor builder; Init wires the buttons.
internal sealed class FigmaCreateLobby : MonoBehaviour
{
    private const int MinimumSeats = 5, MaximumSeats = 10;

    [SerializeField] private RectTransform _content;
    [SerializeField] private CanvasGroup _fade;
    [SerializeField] private MenuControl _fewer, _more, _two, _three, _public, _private, _confirm, _back;
    [SerializeField] private TMP_Text _count, _mafiaHint, _status;

    private int _players = 10, _mafia = 2;
    private bool _isPublic = true, _pending;
    private Action<int, int, bool> _host;

    internal Button Back => _back.Button;

    internal static FigmaCreateLobby Prepare(RectTransform page) =>
        page.TryGetComponent(out FigmaCreateLobby view) ? view : Build(page);

    internal static FigmaCreateLobby Build(RectTransform page)
    {
        var view = page.gameObject.AddComponent<FigmaCreateLobby>();
        view.BuildHierarchy(page);
        return view;
    }

    private void BuildHierarchy(RectTransform page)
    {
        _content = MenuKit.Content(page, "Create Scene", child => child.name == "Status");
        _fade = _content.GetComponent<CanvasGroup>();
        MenuKit.Title(_content, "Create Lobby");

        MenuKit.Plate(_content, "Configuration Plate", 180, 198.8f, 620, 311.4f, flat: true);
        // Rows are laid out in page coordinates to match the measured prototype exactly.
        Row("Players", "", 198, 69, out _);
        Row("Mafia", "", 267, 69, out _mafiaHint);
        Row("Visibility", "", 336, 69, out _);

        _fewer = MenuKit.Button(_content, "Fewer players", "−", 660, 212, 42, 42, MenuKit.Style.Icon, 18);
        _count = MenuKit.Text(_content, "Player Count", "10", 708, 222, 42, 23, MenuKit.Inter, 19, MenuKit.AccentLight);
        _count.alignment = TextAlignmentOptions.Center;
        _more = MenuKit.Button(_content, "More players", "+", 756, 212, 42, 42, MenuKit.Style.Icon, 18);
        _two = MenuKit.Button(_content, "Two Mafia", "2", 707, 285, 43, 36, MenuKit.Style.Choice);
        _three = MenuKit.Button(_content, "Three Mafia", "3", 755, 285, 43, 36, MenuKit.Style.Choice);
        _public = MenuKit.Button(_content, "Public", "Public", 658, 354, 64.6f, 36, MenuKit.Style.Choice);
        _private = MenuKit.Button(_content, "Private", "Private", 728, 354, 69.8f, 36, MenuKit.Style.Choice);
        _confirm = MenuKit.Button(_content, "Confirm", "Confirm  →", 696, 426, 103.8f, 42, MenuKit.Style.Primary);

        _status = page.Find("Status").GetComponent<TMP_Text>();
        FigmaMainMenu.Place(_status.rectTransform, MenuKit.C(214.8f), MenuKit.C(440), MenuKit.C(430), MenuKit.C(30));
        _status.font = MenuKit.Inter;
        _status.fontSize = MenuKit.C(14);
        _status.enableAutoSizing = false;
        _status.alignment = TextAlignmentOptions.MidlineLeft;
        _status.color = MenuKit.Muted;
        _status.raycastTarget = false;
        _status.text = "";

        _back = MenuKit.Footer(_content);
        Paint();
    }

    private void Row(string name, string hint, float y, float height, out TMP_Text small)
    {
        float top = y + (name == "Mafia" ? 23 : (height - 17) * .5f);
        MenuKit.Text(_content, name + " Label", name, 182, top, 300, 17, MenuKit.Inter, 14, MenuKit.Ink, FontWeight.SemiBold);
        small = MenuKit.Text(_content, name + " Hint", hint, 182, top + 21, 360, 19, MenuKit.Inter, 14, MenuKit.Muted);
        MenuKit.Fill(_content, name + " Divider", 180, y + height - 1, 620, 1, MenuKit.Line);
    }

    internal void Init(Action<int, int, bool> host)
    {
        _host = host;
        _fewer.Button.onClick.AddListener(() => ChangePlayers(-1));
        _more.Button.onClick.AddListener(() => ChangePlayers(1));
        _two.Button.onClick.AddListener(() => { _mafia = 2; Paint(); });
        _three.Button.onClick.AddListener(() => { _mafia = 3; Paint(); });
        _public.Button.onClick.AddListener(() => { _isPublic = true; Paint(); });
        _private.Button.onClick.AddListener(() => { _isPublic = false; Paint(); });
        _confirm.Button.onClick.AddListener(Submit);
        MenuKit.Link(_fewer.Button, null, _more.Button, _back.Button, _two.Button);
        MenuKit.Link(_more.Button, _fewer.Button, null, _back.Button, _three.Button);
        MenuKit.Link(_two.Button, null, _three.Button, _fewer.Button, _public.Button);
        MenuKit.Link(_three.Button, _two.Button, null, _more.Button, _private.Button);
        MenuKit.Link(_public.Button, null, _private.Button, _two.Button, _confirm.Button);
        MenuKit.Link(_private.Button, _public.Button, null, _three.Button, _confirm.Button);
        MenuKit.Link(_confirm.Button, _back.Button, null, _private.Button, _back.Button);
        MenuKit.Link(_back.Button, null, _confirm.Button, _confirm.Button, _fewer.Button);
    }

    internal void Enter()
    {
        _fewer.SuppressNextFocus();
        _pending = false;
        _status.text = "";
        _confirm.Label.text = "Confirm  →";
        Paint();
        StartCoroutine(MenuKit.Arrive(_fade, _content));
    }

    internal void Feedback(string message)
    {
        _status.text = message;
        bool creating = message == "Creating lobby…";
        bool failed = !creating && !string.IsNullOrEmpty(message);
        _status.color = failed ? MenuKit.DangerText : MenuKit.Muted;
        if (failed) _pending = false;
        _confirm.Label.text = _pending ? "Creating…" : "Confirm  →";
        Paint();
    }

    private void ChangePlayers(int delta)
    {
        int next = Mathf.Clamp(_players + delta, MinimumSeats, MaximumSeats);
        if (next == _players) return;
        _players = next;
        Paint();
        StartCoroutine(Bump());
    }

    // .bump: the number drops in from 3px above while fading from .55 (160ms).
    private IEnumerator Bump()
    {
        var rect = _count.rectTransform;
        Vector2 rest = new(MenuKit.C(708), -MenuKit.C(222));
        yield return MainMenuTween.Run(.16f, t =>
        {
            _count.alpha = Mathf.Lerp(.55f, 1, t);
            rect.anchoredPosition = rest + Vector2.up * MenuKit.C(3) * (1 - t);
        });
    }

    private void Submit()
    {
        if (_pending) return;
        _pending = true;
        Feedback("Creating lobby…");
        _host?.Invoke(_players, _mafia, _isPublic);
    }

    private void Paint()
    {
        bool threeAllowed = 3 * 2 < _players;
        if (!threeAllowed && _mafia == 3) _mafia = 2;
        _count.text = _players.ToString();
        _mafiaHint.text = threeAllowed ? "" : "3 Mafia requires at least 7 players.";
        _mafiaHint.color = threeAllowed ? MenuKit.Muted : MenuKit.DangerText;
        _fewer.Interactable = !_pending && _players > MinimumSeats;
        _more.Interactable = !_pending && _players < MaximumSeats;
        _two.Interactable = !_pending;
        _three.Interactable = !_pending && threeAllowed;
        _public.Interactable = _private.Interactable = !_pending;
        _confirm.Interactable = !_pending;
        _two.On = _mafia == 2;
        _three.On = _mafia == 3;
        _public.On = _isPublic;
        _private.On = !_isPublic;
    }
}
