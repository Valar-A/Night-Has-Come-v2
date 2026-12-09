using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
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
    private Vector2 _lobbyScroll;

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
        MenuClassroomVideo.Background(transform);
        foreach (string screen in Screens)
        {
            _page = (RectTransform)_frame.Find(screen);
            _statuses[screen] = _page.Find("Status").GetComponent<TMP_Text>();
            if (_page.Find("Frosted Glass") is RectTransform glass)
                MenuClassroomVideo.Glass(_page, 0, 0, 0, 0);
            BindScreen(screen);
            _page.gameObject.SetActive(false);
        }
        _page = null;
        Show("Main");
    }

#if UNITY_EDITOR
    internal void AuthorSceneLayout()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        gameObject.AddComponent<GraphicRaycaster>();
        MenuClassroomVideo.Background(transform);
        _frame = Rect(transform, "Design Frame", 0, 0, 1920, 1080);
        var fit = _frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        foreach (string screen in Screens)
        {
            AuthorScreen(screen);
            _page.gameObject.SetActive(screen == "Main");
        }
    }

#endif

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

#if UNITY_EDITOR
    private void AuthorScreen(string screen)
    {
        _screen = screen;
        _page = Rect(_frame, screen, 0, 0, 1920, 1080);
        if (screen == "Lobby")
            MenuClassroomVideo.Glass(_page, 548, 213, 824, 670);
        else if (screen != "Main")
            MenuClassroomVideo.Glass(_page, 150, 72, 1620, 918);
        _status = Label(_page, "", 250, 978, 1420, 60, 30);
        _status.name = "Status";

        switch (screen)
        {
            case "Main":
                BuildMain();
                break;
            case "Lobby":
                ButtonAt("Join Lobby", 625, 270, 670, 106, () => Show("Join"));
                ButtonAt("Create Lobby", 625, 420, 670, 106, () => Show("Create"));
                ButtonAt("Browse Lobby", 625, 570, 670, 106, () => Show("Browse"));
                ButtonAt("Exit", 740, 726, 440, 106, () => Show("Main"));
                break;
            case "Tutorial":
                MenuClassroomVideo.Header(_page, "TUTORIAL");
                BuildTutorial();
                break;
            case "Join":
                MenuClassroomVideo.Header(_page, "JOIN LOBBY");
                BuildJoin();
                break;
            case "Browse":
                MenuClassroomVideo.Header(_page, "AVAILABLE PUBLIC LOBBIES");
                BuildBrowse();
                break;
            case "Create":
                MenuClassroomVideo.Header(_page, "CREATE LOBBY");
                BuildCreate();
                break;
        }
    }

    private void BuildMain()
    {
        var title = Label(_page, "THE NIGHT\nHAS COME", 188, 220, 845, 248, 120);
        title.name = "Game Title";
        title.alignment = TextAlignmentOptions.MidlineLeft;
        title.lineSpacing = -19;
        title.characterSpacing = 3;
        title.color = Color.white;
        title.enableVertexGradient = true;
        title.colorGradient = new VertexGradient(
            new Color32(227, 231, 237, 255), new Color32(220, 225, 233, 255),
            new Color32(146, 151, 162, 255), new Color32(168, 174, 186, 255));

        var rule = Rect(_page, "Title Rule", 198, 508, 145, 2).gameObject.AddComponent<Image>();
        rule.color = new Color32(190, 198, 209, 165);
        rule.raycastTarget = false;

        MainAction("Play", "PLAY", 548, 48, () => Show("Lobby"));
        MainAction("Game Options", "GAME OPTIONS", 625, 32, () => Show("Tutorial"));
        MainAction("Exit", "EXIT", 696, 36, Exit);
    }

    private void MainAction(string name, string text, float y, int size, Action action)
    {
        var label = Label(_page, text, 198, y, 390, 64, size);
        label.characterSpacing = 12;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        float width = label.preferredWidth + 6f;
        label.rectTransform.anchorMax = new Vector2((198f + width) / 1920f, label.rectTransform.anchorMax.y);
        ButtonAt(name, 187, y, 395, 64, action, label.rectTransform);
    }

    private void BuildTutorial()
    {
        var backdrop = Rect(_page, "Tutorial body", 845, 363, 660, 524).gameObject.AddComponent<Image>();
        backdrop.color = new Color32(12,15,20,115);
        backdrop.raycastTarget = false;
        var body = Label(_page, "", 868, 370, 610, 497, 34);
        const string rules = "Rules\n\nSurvivors solve their tasks and vote out the Mafia. Mafia win by reducing the town to parity.";
        body.name = "Tutorial Content";
        body.text = rules;
        ButtonAt("Rules", 300, 447, 450, 127, () => body.text = rules);
        ButtonAt("Steps", 300, 575, 450, 127, () => body.text = "Steps\n\nCreate or join a lobby, choose a character, then read your role when the host starts.");
        ButtonAt("Controls", 300, 704, 450, 127, () => body.text = "Controls\n\nWASD · Move\nMouse · Look\nF · Interact\nTab · Assigned tasks");
        var backLabel = Label(_page, "BACK", 115, 911, 240, 72, 28);
        ButtonAt("Back", 115, 911, 240, 72, () => Show("Main"), backLabel.rectTransform);
    }

    private void BuildJoin()
    {
        var region = Rect(_page, "Lobby code input", 605, 476, 710, 125);
        var background = region.gameObject.AddComponent<Image>();
        background.color = new Color32(12,15,20,140);
        var input = region.gameObject.AddComponent<TMP_InputField>();
        input.textComponent = Label(region, "", 0, 0, 1920, 1080, 58);
        input.placeholder = Label(region, "[ — — — — — ]", 0, 0, 1920, 1080, 58);
        input.textViewport = region;
        input.targetGraphic = background;
        input.characterLimit = 5;
        input.characterValidation = TMP_InputField.CharacterValidation.Alphanumeric;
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
        ButtonAt("Back", 225, 870, 320, 75, () => Show("Lobby"));
        ButtonAt("Join", 1365, 870, 320, 75, Join);
    }

    private void BuildCreate()
    {
        Label(_page, "PLAYERS", 420, 405, 260, 70, 40).alignment = TextAlignmentOptions.MidlineLeft;
        Label(_page, "MAFIA", 420, 535, 260, 70, 40).alignment = TextAlignmentOptions.MidlineLeft;
        Label(_page, "PUBLIC", 420, 664, 260, 70, 40).alignment = TextAlignmentOptions.MidlineLeft;
        var fewer = Label(_page, "‹", 866, 405, 92, 70, 40);
        var count = Label(_page, _players.ToString(), 970, 405, 135, 70, 38);
        var more = Label(_page, "›", 1114, 405, 92, 70, 40);
        count.name = "Player Count";
        void Change(int delta) { _players = Mathf.Clamp(_players + delta, 5, 10); count.text = _players.ToString(); }
        ButtonAt("Fewer players", 866, 405, 92, 70, () => Change(-1), fewer.rectTransform);
        ButtonAt("More players", 1114, 405, 92, 70, () => Change(1), more.rectTransform);
        var two = Label(_page, _mafia == 2 ? "▣" : "□", 927, 550, 32, 32, 27);
        var three = Label(_page, _mafia == 3 ? "▣" : "□", 1214, 550, 32, 32, 27);
        var pub = Label(_page, _public ? "▣" : "□", 927, 680, 32, 32, 27);
        two.name = "Two Mafia Checkbox";
        three.name = "Three Mafia Checkbox";
        pub.name = "Public Checkbox";
        ButtonAt("Two Mafia", 904, 526, 184, 80, () => { _mafia = 2; two.text = "▣"; three.text = "□"; });
        ButtonAt("Three Mafia", 1190, 526, 184, 80, () => { _mafia = 3; two.text = "□"; three.text = "▣"; });
        ButtonAt("Public", 904, 658, 260, 80, () => { _public = !_public; pub.text = _public ? "▣" : "□"; });
        ButtonAt("Confirm", 224, 875, 317, 70, () =>
        {
            if (_network == null) { Report("Multiplayer is unavailable."); return; }
            Report("Creating lobby…");
            _network.HostGame(_players, _mafia, _public);
        });
        ButtonAt("Cancel", 1365, 875, 320, 70, () => Show("Lobby"));
    }

    private void BuildBrowse()
    {
        ButtonAt("Back", 797, 852, 326, 78, () => Show("Lobby"));
        var tableHeader = Rect(_page, "Column Header", 185, 324, 1550, 58).gameObject.AddComponent<Image>();
        tableHeader.color = new Color32(14,17,22,153);
        tableHeader.raycastTarget = false;
        Label(tableHeader.transform, "CODE", 40, 0, 500, 1080, 26);
        Label(tableHeader.transform, "PLAYER COUNT", 562, 0, 525, 1080, 26);
        Label(tableHeader.transform, "JOIN", 1510, 0, 350, 1080, 26);
        var viewport = Rect(_page, "Lobby list", 185, 412, 1550, 405);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.horizontal = false;
        _lobbyRows = Rect(viewport, "Rows", 0, 0, 1920, 1080);
        _lobbyRows.anchorMin = new Vector2(0f, 1f);
        _lobbyRows.anchorMax = Vector2.one;
        _lobbyRows.pivot = new Vector2(.5f, 1f);
        _lobbyRows.anchoredPosition = Vector2.zero;
        scroll.content = _lobbyRows;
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

#if UNITY_EDITOR
    private void ButtonAt(string name, float x, float y, float w, float h, Action action, RectTransform dynamicLabel = null)
    {
        var image = Rect(_page, name, x, y, w, h).gameObject.AddComponent<Image>();
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (dynamicLabel != null)
        {
            dynamicLabel.SetParent(button.transform, true);
            dynamicLabel.name = "Label";
        }
        else if (!FigmaMenuLabels.Bind(_screen, name, button, new Rect(x,y,w,h)))
        {
            button.transition = Selectable.Transition.None;
            image.color = Color.clear;
        }
        button.transition = Selectable.Transition.None;
        image.color = Color.clear;
    }
#endif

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
