using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal sealed class FigmaMenu : MonoBehaviour
{
    private RectTransform _frame, _page;
    private Image _art;
    private NetworkBootstrap _network;
    private LobbyBrowserManager _browser;
    private TMP_Text _status;
    private string _screen;
    private int _players = 10, _mafia = 2;
    private bool _public = true;
    private RectTransform _lobbyRows;
    private Vector2 _lobbyScroll;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
    }

    private static void Attach(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "ConnectScene") return;
        var root = new GameObject("Figma Game Menu", typeof(RectTransform));
        SceneManager.MoveGameObjectToScene(root, scene);
        root.AddComponent<FigmaMenu>();
    }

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
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        gameObject.AddComponent<GraphicRaycaster>();
        Image matte = Rect(transform, "Matte", 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
        matte.color = new Color32(19, 20, 23, 255);
        _frame = Rect(transform, "Design Frame", 0, 0, 1920, 1080);
        var fit = _frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        _art = Rect(_frame, "Figma Artwork", 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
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
        if (_art != null && _art.sprite != null) Destroy(_art.sprite);
    }

    private void Report(string message)
    {
        if (_status != null) _status.text = message;
    }

    private void Show(string screen)
    {
        if (_screen == "Browse") _browser?.StopBrowsing();
        if (_page != null)
        {
            _page.gameObject.SetActive(false);
            Destroy(_page.gameObject);
        }
        _screen = screen;
        if (_art.sprite != null) Destroy(_art.sprite);
        _art.sprite = LoadArt(screen + "Clean") ?? LoadArt(screen);
        _page = Rect(_frame, screen, 0, 0, 1920, 1080);
        _status = Label(_page, "", 250, 978, 1420, 60, 30);

        switch (screen)
        {
            case "Main":
                ButtonAt("Play", 735, 419, 450, 105, () => Show("Lobby"));
                ButtonAt("Game Options", 625, 583, 670, 105, () => Show("Tutorial"));
                ButtonAt("Exit", 735, 751, 450, 105, Exit);
                break;
            case "Lobby":
                ButtonAt("Join Lobby", 625, 270, 670, 106, () => Show("Join"));
                ButtonAt("Create Lobby", 625, 420, 670, 106, () => Show("Create"));
                ButtonAt("Browse Lobby", 625, 570, 670, 106, () => Show("Browse"));
                ButtonAt("Exit", 740, 726, 440, 106, () => Show("Main"));
                break;
            case "Tutorial":
                BuildTutorial();
                break;
            case "Join":
                BuildJoin();
                break;
            case "Browse":
                BuildBrowse();
                break;
            case "Create":
                BuildCreate();
                break;
        }
        var first = _page.GetComponentInChildren<Selectable>();
        if (EventSystem.current != null && first != null)
            EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    private void BuildTutorial()
    {
        var backdrop = Rect(_page, "Tutorial body", 845, 363, 660, 524).gameObject.AddComponent<Image>();
        backdrop.color = new Color32(37,37,37,255);
        var body = Label(_page, "", 868, 370, 610, 497, 34);
        const string rules = "Rules\n\nSurvivors solve their tasks and vote out the Mafia. Mafia win by reducing the town to parity.";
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
        background.color = new Color32(24,25,27,255);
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
        var fewer = Label(_page, "‹", 866, 405, 92, 70, 40);
        var count = Label(_page, _players.ToString(), 970, 405, 135, 70, 38);
        var more = Label(_page, "›", 1114, 405, 92, 70, 40);
        void Change(int delta) { _players = Mathf.Clamp(_players + delta, 5, 10); count.text = _players.ToString(); }
        ButtonAt("Fewer players", 866, 405, 92, 70, () => Change(-1), fewer.rectTransform);
        ButtonAt("More players", 1114, 405, 92, 70, () => Change(1), more.rectTransform);
        var two = Label(_page, _mafia == 2 ? "✓" : "", 927, 550, 32, 32, 27);
        var three = Label(_page, _mafia == 3 ? "✓" : "", 1214, 550, 32, 32, 27);
        var pub = Label(_page, _public ? "✓" : "", 927, 680, 32, 32, 27);
        ButtonAt("Two Mafia", 904, 526, 184, 80, () => { _mafia = 2; two.text = "✓"; three.text = ""; });
        ButtonAt("Three Mafia", 1190, 526, 184, 80, () => { _mafia = 3; two.text = ""; three.text = "✓"; });
        ButtonAt("Public", 904, 658, 260, 80, () => { _public = !_public; pub.text = _public ? "✓" : ""; });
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
        var viewport = Rect(_page, "Lobby list", 185, 412, 1550, 405);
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
        Report(_browser == null ? "Public lobbies are unavailable." : "Loading public lobbies…");
        _browser?.StartBrowsing();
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

    private void ButtonAt(string name, float x, float y, float w, float h, Action action, RectTransform dynamicLabel = null)
    {
        var image = Rect(_page, name, x, y, w, h).gameObject.AddComponent<Image>();
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (dynamicLabel != null)
            FigmaLabelHover.Attach(button, dynamicLabel);
        else if (!FigmaMenuLabels.Bind(_screen, name, button, new Rect(x,y,w,h)))
        {
            button.transition = Selectable.Transition.None;
            image.color = Color.clear;
        }
        button.onClick.AddListener(() => action());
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

    private static TMP_Text Label(Transform parent, string value, float x, float y, float w, float h, int font)
    {
        var label = Rect(parent, "Text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = value;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = font;
        label.raycastTarget = false;
        return label;
    }
}
