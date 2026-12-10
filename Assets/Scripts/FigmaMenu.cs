using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class FigmaMenu : MonoBehaviour
{
    private RectTransform _frame, _page;
    private NetworkBootstrap _network;
    private LobbyBrowserManager _browser;
    private TMP_Text _status;
    private string _screen;
    private int _players = 10, _mafia = 2;
    private bool _public = true;
    private FigmaBrowseMenuStyle _browseMenu;
    private FigmaMenuPageMotion _mainMotion, _lobbyMotion;
    private FigmaCreateMenuStyle _createMenu;
    private FigmaJoinMenuStyle _joinMenu;
    private Canvas _menuCanvas;
    private bool _originalSorting, _switchingPage;

    private static readonly string[] Screens = { "Main", "Lobby", "Tutorial", "Join", "Create", "Browse" };
    private readonly System.Collections.Generic.Dictionary<string, TMP_Text> _statuses = new();
    internal static Sprite LoadArt(string name)
    {
        var texture = Resources.Load<Texture2D>("FigmaUI/" + name);
        return texture == null ? null : Sprite.Create(texture,
            new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
    }

    private void Start()
    {
        _network = NetworkBootstrap.Instance;
        if (_network != null) _network.MenuResult += ReportNetworkResult;
        _browser = FindFirstObjectByType<LobbyBrowserManager>(FindObjectsInactive.Include);
        if (_browser != null)
        {
            _browser.MenuSessions += DisplaySessions;
            _browser.MenuFailure += ReportBrowseFailure;
        }
        _frame = (RectTransform)transform.Find("Design Frame");
        _menuCanvas = GetComponent<Canvas>();
        if (_menuCanvas != null)
        {
            _originalSorting = _menuCanvas.overrideSorting;
            // Keep the active Figma menu above the sibling legacy connect panel.
            _menuCanvas.overrideSorting = true;
        }
        MenuClassroomVideo.BindSurface(transform.Find("Classroom Video").GetComponent<RawImage>(), false);
        var mainStyle = FigmaMainMenuStyle.Attach((RectTransform)_frame.Find("Main"));
        _mainMotion = mainStyle.Motion;
        _lobbyMotion = FigmaLobbyMenuStyle.Configure((RectTransform)_frame.Find("Lobby"), mainStyle);
        _createMenu = new FigmaCreateMenuStyle((RectTransform)_frame.Find("Create"), mainStyle);
        _joinMenu = FigmaJoinMenuStyle.Attach((RectTransform)_frame.Find("Join"), mainStyle);
        var browse = (RectTransform)_frame.Find("Browse");
        _browseMenu = browse.gameObject.AddComponent<FigmaBrowseMenuStyle>();
        _browseMenu.Configure(browse, mainStyle, _joinMenu.CodeFont, () => StartBrowsing(), JoinFromBrowse);
        RefreshCreate();
        foreach (string screen in Screens)
        {
            _page = (RectTransform)_frame.Find(screen);
            _statuses[screen] = _page.Find("Status").GetComponent<TMP_Text>();
            if (_page.Find("Frosted Glass") is RectTransform glass)
                MenuClassroomVideo.BindSurface(glass.GetComponent<RawImage>(), true);
            BindScreen(screen);
            _page.gameObject.SetActive(false);
        }
        _page = null;
        Show("Main");
    }

    private void Update()
    {
        var game = NetworkGameManager.Instance;
        if (game != null && game.IsReady && game.Object != null && game.Object.IsValid)
        {
            if (_screen == "Browse") _browser?.StopBrowsing();
            Destroy(gameObject);
            return;
        }
        if (_switchingPage || _screen == null || _screen == "Main") return;
        bool escape = Keyboard.current?.escapeKey.wasPressedThisFrame == true || Input.GetKeyDown(KeyCode.Escape);
        bool controllerBack = Gamepad.current?.buttonEast.wasPressedThisFrame == true;
        if (escape || controllerBack) GoBack();
    }

    private void GoBack() => Show(_screen == "Lobby" || _screen == "Tutorial" ? "Main" : "Lobby");

    private void OnDestroy()
    {
        if (_menuCanvas != null) _menuCanvas.overrideSorting = _originalSorting;
        if (_network != null) _network.MenuResult -= ReportNetworkResult;
        if (_browser != null)
        {
            _browser.MenuSessions -= DisplaySessions;
            _browser.MenuFailure -= ReportBrowseFailure;
        }
    }

    private void Report(string message)
    {
        if (_screen == "Join")
        {
            _joinMenu.ShowFeedback(message, error: message != "Joining lobby…");
            return;
        }
        if (_status != null) _status.text = message;
    }

    private void ReportNetworkResult(string message)
    {
        if (_screen == "Browse")
        {
            ReportBrowseFailure(message);
            return;
        }
        if (_screen == "Join" && message == "Connection failed: GameNotFound")
            message = "Lobby not found. Check the code and try again.";
        Report(message);
    }

    private void Show(string screen)
    {
        if (_switchingPage) return;
        var outgoing = PageMotion(_screen);
        var incoming = PageMotion(screen);
        if (outgoing != null || incoming != null)
        {
            StartCoroutine(TransitionPage(screen, outgoing, incoming));
            return;
        }
        ShowImmediate(screen);
    }

    private FigmaMenuPageMotion PageMotion(string screen) => screen switch
    {
        "Main" => _mainMotion,
        "Lobby" => _lobbyMotion,
        "Create" => _createMenu.Motion,
        "Join" => _joinMenu.Motion,
        "Browse" => _browseMenu.Motion,
        _ => null
    };

    private IEnumerator TransitionPage(string screen, FigmaMenuPageMotion outgoing, FigmaMenuPageMotion incoming)
    {
        _switchingPage = true;
        if (outgoing != null) yield return outgoing.Exit();
        incoming?.PrepareEntrance();
        ShowImmediate(screen);
        if (incoming != null)
        {
            yield return incoming.Enter();
            FocusFirstControl();
        }
        _switchingPage = false;
    }

    private void ShowImmediate(string screen)
    {
        if (_screen == "Browse") _browser?.StopBrowsing();
        if (_page != null) _page.gameObject.SetActive(false);
        _screen = screen;
        _page = (RectTransform)_frame.Find(screen);
        _status = _statuses[screen];
        _status.text = "";
        _page.gameObject.SetActive(true);
        if (screen == "Browse") StartBrowsing(reset: true);
        if (PageMotion(screen) == null) FocusFirstControl();
    }

    private void FocusFirstControl()
    {
        if (EventSystem.current == null) return;
        foreach (var control in _page.GetComponentsInChildren<Selectable>())
        {
            if (!control.IsInteractable()) continue;
            EventSystem.current.SetSelectedGameObject(control.gameObject);
            return;
        }
    }

    private void RefreshCreate()
    {
        if (!FigmaCreateMenuStyle.AllowsMafia(_players, _mafia)) _mafia = 2;
        _createMenu.Refresh(_players, _mafia, _public);
    }

    private void BindScreen(string screen)
    {
        void Bind(string name, Action action)
        {
            var button = _page.Find(name).GetComponent<Button>();
            var label = (RectTransform)(button.transform.Find("Label") ?? button.transform.Find("Animated Figma label"));
            if (PageMotion(screen) == null && label != null) FigmaLabelHover.Attach(button, label);
            button.onClick.AddListener(() => action());
        }

        switch (screen)
        {
            case "Main":
                Bind("Play", () => Show("Lobby"));
                Bind("Game Options", () => Show("Tutorial"));
                Bind("Exit", Exit);
                break;
            case "Lobby":
                Bind("Join Lobby", () => Show("Join"));
                Bind("Create Lobby", () => Show("Create"));
                Bind("Browse Lobby", () => Show("Browse"));
                Bind("Exit", () => Show("Main"));
                break;
            case "Tutorial":
                var content = _page.Find("Tutorial Content").GetComponent<TMP_Text>();
                string rules = content.text;
                Bind("Rules", () => content.text = rules);
                Bind("Steps", () => content.text = "Steps\n\nCreate or join a lobby, choose a character, then read your role when the host starts.");
                Bind("Controls", () => content.text = "Controls\n\nWASD · Move\nMouse · Look\nF · Interact\nTab · Assigned tasks");
                Bind("Back", () => Show("Main"));
                break;
            case "Join":
                var input = _joinMenu.Input;
                void Join()
                {
                    if (_switchingPage || _screen != "Join") return;
                    string code = input.text.Trim().ToUpperInvariant();
                    if (!FigmaJoinMenuStyle.IsCompleteCode(code))
                    {
                        _joinMenu.ShowFeedback("Enter a five-character lobby code.", error: true);
                        return;
                    }
                    if (_network == null)
                    {
                        _joinMenu.ShowFeedback("Multiplayer is unavailable.", error: true);
                        return;
                    }
                    Report("Joining lobby…");
                    _network.JoinSpecificGame(code);
                }
                input.onSubmit.AddListener(_ => Join());
                Bind("Join", Join);
                Bind("Back", () => Show("Lobby"));
                break;
            case "Create":
                void Change(int delta)
                {
                    _players = Mathf.Clamp(_players + delta, FigmaCreateMenuStyle.MinPlayers, FigmaCreateMenuStyle.MaxPlayers);
                    RefreshCreate();
                }
                Bind("Fewer players", () => Change(-1));
                Bind("More players", () => Change(1));
                Bind("Two Mafia", () => { _mafia = 2; RefreshCreate(); });
                Bind("Three Mafia", () => { if (FigmaCreateMenuStyle.AllowsMafia(_players, 3)) _mafia = 3; RefreshCreate(); });
                Bind("Public", () => { _public = true; RefreshCreate(); });
                Bind("Private", () => { _public = false; RefreshCreate(); });
                Bind("Confirm", () =>
                {
                    if (!FigmaCreateMenuStyle.AllowsMafia(_players, _mafia)) return;
                    if (_network == null) { Report("Multiplayer is unavailable."); return; }
                    Report("Creating lobby…");
                    _network.HostGame(_players, _mafia, _public);
                });
                Bind("Cancel", () => Show("Lobby"));
                break;
            case "Browse":
                Bind("Back", () => Show("Lobby"));
                break;
        }
    }

    private void StartBrowsing(bool reset = false)
    {
        if (_screen != "Browse") return;
        _browseMenu.BeginLoading(reset);
        if (_browser == null) ReportBrowseFailure("Public lobbies are unavailable.");
        else _browser.StartBrowsing();
    }

    private void ReportBrowseFailure(string message)
    {
        if (_screen == "Browse") _browseMenu.ShowFailure(message);
    }

    private void JoinFromBrowse(string code)
    {
        if (_switchingPage || _screen != "Browse") return;
        if (_network == null)
        {
            ReportBrowseFailure("Multiplayer is unavailable.");
            return;
        }
        _browser?.StopBrowsing();
        _browseMenu.ShowJoining();
        _network.JoinSpecificGame(code);
    }

    private void DisplaySessions(System.Collections.Generic.IReadOnlyList<Fusion.SessionInfo> sessions)
    {
        if (_screen != "Browse") return;
        var rooms = new System.Collections.Generic.List<FigmaBrowseMenuStyle.Room>(sessions.Count);
        foreach (var session in sessions)
            if (session.IsVisible && (session.IsOpen || session.PlayerCount >= session.MaxPlayers))
                rooms.Add(new FigmaBrowseMenuStyle.Room(session.Name, session.PlayerCount, session.MaxPlayers, session.IsOpen));
        _browseMenu.SetRooms(rooms);
    }

    private static void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x / 1920f, 1f - (y + h) / 1080f);
        rect.anchorMax = new Vector2((x + w) / 1920f, 1f - y / 1080f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

}

