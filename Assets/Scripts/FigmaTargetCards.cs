using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class FigmaTargetCards
{
    private readonly GameObject _root;
    private readonly Sprite _sprite;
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
        var frame = FigmaMenu.Rect(_root.transform, "Design Frame", 0,0,1920,1080);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectRatio = 16f/9f;
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        _sprite = FigmaMenu.LoadArt("Targets");
        var image = FigmaMenu.Rect(frame, "Figma artwork", 0,0,1920,1080).gameObject.AddComponent<Image>();
        image.sprite = _sprite;
        for (int card = 0; card < 3; card++)
        {
            int index = card;
            _cards[card] = MakeButton(frame, "Target", 474 + card * 370, 338, 251, 399,
                () => { _selected = _page * 3 + index; Refresh(); });
            _labels[card] = MakeLabel(_cards[card].transform, "", 41, Color.black);
        }
        _previous = MakeButton(frame, "Previous", 280, 460, 140, 140, () => { _page--; _selected = -1; Refresh(); });
        MakeLabel(_previous.transform, "‹", 72, Color.white);
        _next = MakeButton(frame, "Next", 1615, 460, 140, 140, () => { _page++; _selected = -1; Refresh(); });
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
            var colors = _cards[i].colors;
            colors.normalColor = index == _selected ? new Color(1f,.16f,.2f,.42f) : new Color(1,1,1,0);
            _cards[i].colors = colors;
        }
    }

    internal void Dispose()
    {
        if (!IsOpen) return;
        IsOpen = false;
        _root.SetActive(false);
        UnityEngine.Object.Destroy(_root);
        if (_sprite != null) UnityEngine.Object.Destroy(_sprite);
        Cursor.lockState = _lock;
        Cursor.visible = _cursorVisible;
    }

    private static TMP_Text MakeLabel(Transform parent, string text, int size, Color color)
    {
        var label = FigmaMenu.Rect(parent, "Label", 0,0,1920,1080).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.color = color;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static Button MakeButton(Transform parent, string title, float x, float y, float w, float h, Action action)
    {
        var image = FigmaMenu.Rect(parent, title, x,y,w,h).gameObject.AddComponent<Image>();
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(1,1,1,0);
        colors.highlightedColor = new Color(1,.45f,.48f,.35f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(1,.2f,.23f,.56f);
        colors.disabledColor = new Color(0,0,0,.36f);
        button.colors = colors;
        button.onClick.AddListener(() => action());
        return button;
    }
}
