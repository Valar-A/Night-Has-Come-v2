using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class FigmaTargetCards
{
    private readonly GameObject _root;
    private readonly CursorLockMode _lock;
    private readonly bool _cursorVisible;
    private readonly string[] _names;
    private readonly Button[] _cards = new Button[3];
    private readonly TMP_Text[] _labels = new TMP_Text[3];
    private readonly Button _previous, _next, _confirm;
    private int _page, _selected = -1;
    internal static bool IsOpen { get; private set; }

    internal FigmaTargetCards(string[] names, Action<int> confirm, Action close)
    {
        _names = names;
        IsOpen = true;
        _lock = Cursor.lockState;
        _cursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _root = new GameObject("Figma Target Selection", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = _root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 160;
        var scaler = _root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        MenuClassroomVideo.Background(_root.transform);
        var frame = FigmaMenu.Rect(_root.transform, "Design Frame", 0,0,1920,1080);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = 16f/9f;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        MenuClassroomVideo.Glass(frame, 150, 72, 1620, 925);
        MenuClassroomVideo.Header(frame, "CHOOSE TO KILL");
        for (int card = 0; card < 3; card++)
        {
            int index = card;
            _cards[card] = MakeButton(frame, "Target", 474 + card * 370, 338, 251, 399,
                () => { _selected = _page * 3 + index; Refresh(); });
            var panel = FigmaMenu.Rect(_cards[card].transform, "Target Card", 35, 16, 1850, 1048).gameObject.AddComponent<Image>();
            panel.color = new Color32(23, 26, 31, 240);
            panel.raycastTarget = false;
            panel.transform.SetAsFirstSibling();
            _labels[card] = MenuClassroomVideo.Label(_cards[card].transform, "", 90, 80, 1740, 920, 32);
            FigmaLabelHover.Attach(_cards[card], _labels[card].rectTransform);
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(2, 2);
            outline.effectColor = new Color32(134, 144, 158, 150);
        }
        _previous = MakeButton(frame, "Previous", 280, 460, 140, 140, () => { _page--; _selected = -1; Refresh(); });
        FigmaLabelHover.Attach(_previous, MakeLabel(_previous.transform, "‹", 72, Color.white).rectTransform);
        _next = MakeButton(frame, "Next", 1615, 460, 140, 140, () => { _page++; _selected = -1; Refresh(); });
        FigmaLabelHover.Attach(_next, MakeLabel(_next.transform, "›", 72, Color.white).rectTransform);
        _confirm = MakeButton(frame, "Confirm target", 798, 899, 321, 72, () => { if (_selected >= 0) confirm(_selected); });
        var plate = FigmaMenu.Rect(_confirm.transform, "Confirm Plate", 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
        plate.raycastTarget = false;
        plate.color = new Color32(42, 42, 45, 255);
        FigmaLabelHover.Attach(_confirm, MakeLabel(_confirm.transform, "CONFIRM", 27, Color.white).rectTransform);
        var back = MakeButton(frame, "Back", 225, 899, 250, 72, close);
        FigmaLabelHover.Attach(back, MakeLabel(back.transform, "BACK", 27, Color.white).rectTransform);
        Refresh();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_cards[0].gameObject);
    }

    private void Refresh()
    {
        _previous.gameObject.SetActive(_page > 0);
        _next.gameObject.SetActive((_page + 1) * 3 < _names.Length);
        _confirm.interactable = _selected >= 0;
        for (int i = 0; i < _cards.Length; i++)
        {
            int index = _page * 3 + i;
            bool available = index < _names.Length;
            _cards[i].interactable = available;
            _labels[i].text = available ? _names[index] : "—";
            _cards[i].GetComponentInChildren<Outline>().effectColor = index == _selected
                ? new Color32(238, 144, 150, 255) : new Color32(134, 144, 158, 150);
        }
    }

    internal void Dispose()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _root.SetActive(false);
        UnityEngine.Object.Destroy(_root);
        Cursor.lockState = _lock;
        Cursor.visible = _cursorVisible;
    }

    private static TMP_Text MakeLabel(Transform parent, string text, int size, Color color)
    {
        var label = MenuClassroomVideo.Label(parent, text, 0, 0, 1920, 1080, size);
        label.color = color;
        return label;
    }

    private static Button MakeButton(Transform parent, string title, float x, float y, float w, float h, Action action)
    {
        var image = FigmaMenu.Rect(parent, title, x,y,w,h).gameObject.AddComponent<Image>();
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action());
        return button;
    }
}
