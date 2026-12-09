using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
    private RectTransform _lobbyRows;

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
        MenuClassroomVideo.BindSurface(transform.Find("Classroom Video").GetComponent<RawImage>(), false);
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
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        if (_screen == "Main") return;
        Show(_screen == "Lobby" || _screen == "Tutorial" ? "Main" : "Lobby");
    }

    private void OnDestroy()
    {
        if (_network != null) _network.MenuResult -= Report;
        if (_browser != null)
        {
            _browser.MenuSessions -= DisplaySessions;
            _browser.MenuFailure -= Report;
        }
    }

    private void Report(string message)
    {
        if (_status != null) _status.text = message;
    }

    private void Show(string screen)
    {
        if (_screen == "Browse") _browser?.StopBrowsing();
        if (_page != null) _page.gameObject.SetActive(false);
        _screen = screen;
        _page = (RectTransform)_frame.Find(screen);
        _status = _statuses[screen];
        _status.text = "";
        _page.gameObject.SetActive(true);
        if (screen == "Browse")
        {
            Report(_browser == null ? "Public lobbies are unavailable." : "Loading public lobbies…");
            _browser?.StartBrowsing();
        }
        var first = _page.GetComponentInChildren<Selectable>();
        if (EventSystem.current != null && first != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    private void BindScreen(string screen)
    {
        void Bind(string name, Action action)
        {
            var button = _page.Find(name).GetComponent<Button>();
            var label = (RectTransform)(button.transform.Find("Label") ?? button.transform.Find("Animated Figma label"));
            if (label != null) FigmaLabelHover.Attach(button, label);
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
                var input = _page.Find("Lobby code input").GetComponent<TMP_InputField>();
                void Join()
                {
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
                var count = _page.Find("Player Count").GetComponent<TMP_Text>();
                var two = _page.Find("Two Mafia Checkbox").GetComponent<TMP_Text>();
                var three = _page.Find("Three Mafia Checkbox").GetComponent<TMP_Text>();
                var pub = _page.Find("Public Checkbox").GetComponent<TMP_Text>();
                void Change(int delta)
                {
                    _players = Mathf.Clamp(_players + delta, 5, 10);
                    count.text = _players.ToString();
                }
                Bind("Fewer players", () => Change(-1));
                Bind("More players", () => Change(1));
                Bind("Two Mafia", () => { _mafia = 2; two.text = "▣"; three.text = "□"; });
                Bind("Three Mafia", () => { _mafia = 3; two.text = "□"; three.text = "▣"; });
                Bind("Public", () => { _public = !_public; pub.text = _public ? "▣" : "□"; });
                Bind("Confirm", () =>
                {
                    if (_network == null) { Report("Multiplayer is unavailable."); return; }
                    Report("Creating lobby…");
                    _network.HostGame(_players, _mafia, _public);
                });
                Bind("Cancel", () => Show("Lobby"));
                break;
            case "Browse":
                _lobbyRows = (RectTransform)_page.Find("Lobby list/Rows");
                Bind("Back", () => Show("Lobby"));
                break;
        }
    }

    private void DisplaySessions(System.Collections.Generic.IReadOnlyList<Fusion.SessionInfo> sessions)
    {
        if (_screen != "Browse" || _lobbyRows == null) return;
        foreach (Transform child in _lobbyRows)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        int count = 0;
        foreach (var session in sessions)
            if (session.IsVisible && session.IsOpen && session.PlayerCount < session.MaxPlayers) count++;
        _lobbyRows.sizeDelta = new Vector2(0, Mathf.Max(1, count) * 66f);
        int row = 0;
        foreach (var session in sessions)
        {
            if (!session.IsVisible || !session.IsOpen || session.PlayerCount >= session.MaxPlayers) continue;
            float y = row++ * 1080f / count;
            float height = 1080f / count;
            Label(_lobbyRows, session.Name, 50, y, 480, height, 28);
            Label(_lobbyRows, $"{session.PlayerCount}/{session.MaxPlayers}", 565, y, 480, height, 28);
            var hitArea = Rect(_lobbyRows, "Join Lobby Row", 1510, y, 350, height);
            var background = hitArea.gameObject.AddComponent<Image>();
            var hit = hitArea.gameObject.AddComponent<Button>();
            hit.targetGraphic = background;
            var joinLabel = Label(hitArea, "JOIN", 0, 0, 1920, 1080, 27);
            FigmaLabelHover.Attach(hit, joinLabel.rectTransform);
            string code = session.Name;
            hit.onClick.AddListener(() =>
            {
                if (_network == null) { Report("Multiplayer is unavailable."); return; }
                _browser.StopBrowsing();
                Report("Joining lobby…");
                _network.JoinSpecificGame(code);
            });
        }
        Report(count == 0 ? "No public lobbies available." : "");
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
