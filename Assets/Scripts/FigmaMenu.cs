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
    private FigmaMainMenu _main;
    private FigmaLobbyMenu _lobby;
    private FigmaJoinLobby _join;
    private FigmaCreateLobby _create;
    private FigmaBrowseLobbies _browse;
    private RawImage _liveClassroom;
    private RawImage _classroomVideo;
    private bool _transitioning, _videoBound;
    private Canvas _canvas;
    private bool _previousSorting;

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
        if (_network != null) _network.MenuResult += Report;
        _browser = FindFirstObjectByType<LobbyBrowserManager>(FindObjectsInactive.Include);
        if (_browser != null)
        {
            _browser.MenuSessions += DisplaySessions;
            _browser.MenuFailure += Report;
        }
        _frame = (RectTransform)transform.Find("Design Frame");
        _classroomVideo = transform.Find("Classroom Video").GetComponent<RawImage>();
        _canvas = GetComponent<Canvas>();
        if (_canvas != null)
        {
            _previousSorting = _canvas.overrideSorting;
            _canvas.overrideSorting = true;
        }
        // The ported screens live in the scene hierarchy (built by Night Has Come > Build Menu Hierarchy).
        // Prepare only builds them at runtime if the scene has not been baked yet.
        _main = FigmaMainMenu.Prepare((RectTransform)_frame.Find("Main"), gameObject);
        _main.Init(Exit);
        _liveClassroom = _main.Background;
        _lobby = FigmaLobbyMenu.Prepare((RectTransform)_frame.Find("Lobby"));
        _join = FigmaJoinLobby.Prepare((RectTransform)_frame.Find("Join"));
        _join.Init();
        _create = FigmaCreateLobby.Prepare((RectTransform)_frame.Find("Create"));
        _create.Init(Host);
        _browse = FigmaBrowseLobbies.Prepare((RectTransform)_frame.Find("Browse"));
        _browse.Init(JoinListed, Refresh);
        foreach (string screen in Screens)
        {
            _page = (RectTransform)_frame.Find(screen);
            _statuses[screen] = _page.Find("Status").GetComponent<TMP_Text>();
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
        if (_transitioning) return;
        bool back = Keyboard.current?.escapeKey.wasPressedThisFrame == true
            || Gamepad.current?.buttonEast.wasPressedThisFrame == true
            || Input.GetKeyDown(KeyCode.Escape);
        if (!back) return;
        if (_screen == "Main")
        {
            if (_main.DialogOpen) _main.CloseDialog();
            return;
        }
        Show(_screen == "Lobby" || _screen == "Tutorial" ? "Main" : "Lobby");
    }

    private void OnDestroy()
    {
        if (_canvas != null) _canvas.overrideSorting = _previousSorting;
        if (_network != null) _network.MenuResult -= Report;
        if (_browser != null)
        {
            _browser.MenuSessions -= DisplaySessions;
            _browser.MenuFailure -= Report;
        }
    }

    private void Report(string message)
    {
        if (_screen == "Join")
        {
            bool pending = message == "Joining lobby…";
            if (message == "Connection failed: GameNotFound")
                message = "Lobby not found. Check the code and try again.";
            _join.Feedback(message, error: !pending && !string.IsNullOrEmpty(message), pending: pending);
        }
        else if (_screen == "Create") _create.Feedback(message);
        else if (_screen == "Browse")
        {
            if (message.StartsWith("Could not load")) _browse.Failure(message);
            else _browse.Message(message);
        }
        else if (_status != null) _status.text = message;
    }

    private void Show(string screen)
    {
        if (_transitioning) return;
        if (screen == "Main" || _screen == "Main") StartCoroutine(MainTransition(screen));
        else ShowImmediate(screen);
    }

    private IEnumerator MainTransition(string screen)
    {
        _transitioning = true;
        if (_screen == "Main") yield return _main.Leave();
        ShowImmediate(screen);
        if (screen == "Main") yield return _main.Enter();
        _transitioning = false;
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
        bool live = screen != "Tutorial";
        _liveClassroom.gameObject.SetActive(live);
        _main.Weather.Home = screen == "Main";
        _classroomVideo.gameObject.SetActive(!live);
        if (screen == "Lobby") _lobby.Enter();
        if (screen == "Join") _join.Enter();
        if (screen == "Create") _create.Enter();
        if (screen == "Browse") _browse.Enter();
        if (!live)
        {
            if (!_videoBound)
            {
                MenuClassroomVideo.BindSurface(_classroomVideo, false);
                _videoBound = true;
            }
            if (_page.Find("Frosted Glass") is RectTransform glass)
                MenuClassroomVideo.BindSurface(glass.GetComponent<RawImage>(), true);
        }
        if (screen == "Browse")
        {
            if (_browser == null) _browse.Failure("Public lobbies are unavailable.");
            else Refresh();
        }
        var first = screen == "Join" ? _join.Input : _page.GetComponentInChildren<Selectable>();
        if (screen != "Main" && screen != "Lobby" && EventSystem.current != null && first != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    private void BindScreen(string screen)
    {
        void Bind(string name, Action action)
        {
            var button = _page.Find(screen == "Main" ? "Home Frame/" + name : name).GetComponent<Button>();
            var label = (RectTransform)(button.transform.Find("Label") ?? button.transform.Find("Animated Figma label"));
            if (screen == "Tutorial" && label != null) FigmaLabelHover.Attach(button, label);
            button.onClick.AddListener(() => action());
        }

        switch (screen)
        {
            case "Main":
                Bind("Play", () => Show("Lobby"));
                Bind("Game Options", () => Show("Tutorial"));
                Bind("Exit", _main.OpenDialog);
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
                var input = _join.Input;
                void Join()
                {
                    if (_screen != "Join" || input.readOnly) return;
                    string code = input.text.Trim().ToUpperInvariant();
                    if (!System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9]{5}$"))
                    {
                        Report("Enter a five-character lobby code.");
                        return;
                    }
                    if (_network == null) { Report("Multiplayer is unavailable."); return; }
                    Report("Joining lobby…");
                    _network.JoinSpecificGame(code);
                }
                input.onSubmit.AddListener(_ => Join());
                Bind("Join", Join);
                Bind("Back", () => Show("Lobby"));
                break;
            case "Create":
                _create.Back.onClick.AddListener(() => Show("Lobby"));
                break;
            case "Browse":
                _browse.Back.onClick.AddListener(() => Show("Lobby"));
                break;
        }
    }

    private void Host(int players, int mafia, bool isPublic)
    {
        if (_network == null) { Report("Multiplayer is unavailable."); return; }
        _network.HostGame(players, mafia, isPublic);
    }

    private void Refresh()
    {
        if (_browser == null) return;
        _browse.Loading();
        _browser.StartBrowsing();
    }

    private void JoinListed(string code)
    {
        if (_network == null) { Report("Multiplayer is unavailable."); return; }
        _browser?.StopBrowsing();
        Report("Joining lobby…");
        _network.JoinSpecificGame(code);
    }

    private void DisplaySessions(System.Collections.Generic.IReadOnlyList<Fusion.SessionInfo> sessions)
    {
        if (_screen != "Browse") return;
        var rooms = new System.Collections.Generic.List<FigmaBrowseLobbies.Room>();
        foreach (var session in sessions)
            if (session.IsVisible)
                rooms.Add(new FigmaBrowseLobbies.Room(session.Name, session.PlayerCount, session.MaxPlayers, session.IsOpen));
        _browse.Show(rooms);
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

    private static TMP_Text Label(Transform parent, string value, float x, float y, float w, float h, int font) =>
        MenuClassroomVideo.Label(parent, value, x, y, w, h, font);
}
