using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class FigmaCharacterCards
{
    private readonly GameObject _root;
    private readonly Button[] _original;
    private readonly Button[] _cards = new Button[3];
    private readonly TMP_Text[] _names = new TMP_Text[3];
    private readonly Image _art;
    private readonly Sprite _first, _later;
    private readonly Button _previous, _next, _confirm;
    private int _page, _selected = -1;

    internal FigmaCharacterCards(Transform owner, Button[] original)
    {
        _original = original;
        _first = FigmaMenu.LoadArt("CharacterClean") ?? FigmaMenu.LoadArt("Character");
        _later = FigmaMenu.LoadArt("Character2Clean") ?? FigmaMenu.LoadArt("Character2");
        _root = new GameObject("Figma Character Selection", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = _root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 120;
        var scaler = _root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        var frame = FigmaMenu.Rect(_root.transform, "Design Frame", 0, 0, 1920, 1080);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        _art = FigmaMenu.Rect(frame, "Character Artwork", 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
        for (int i = 0; i < _cards.Length; i++)
        {
            int slot = i;
            _cards[i] = ActionButton(frame, "Character Card", 352 + i * 463, 350, 298, 430, () =>
            {
                _selected = _page * 3 + slot;
                Refresh();
            });
            var name = FigmaMenu.Rect(_cards[i].transform, "Character Name", 40, 810, 1840, 170);
            name.gameObject.AddComponent<Image>().color = new Color32(5, 13, 25, 255);
            _names[i] = FigmaMenu.Rect(name, "Name", 0,0,1920,1080).gameObject.AddComponent<TextMeshProUGUI>();
            _names[i].alignment = TextAlignmentOptions.Center;
            _names[i].fontSize = 23;
            _names[i].raycastTarget = false;
        }
        _previous = ActionButton(frame, "Previous page", 70, 445, 125, 180, () => ChangePage(-1));
        _next = ActionButton(frame, "Next page", 1660, 445, 145, 180, () => ChangePage(1));
        var back = ActionButton(frame, "Back", 224, 870, 320, 75, () => NetworkBootstrap.Instance?.LeaveToMainMenu());
        FigmaMenuLabels.Bind("Character", "Back", back, new Rect(224, 870, 320, 75));
        _confirm = ActionButton(frame, "Confirm", 1360, 870, 320, 75, () =>
        {
            if (_selected >= 0 && _original[_selected].interactable) _original[_selected].onClick.Invoke();
        });
        FigmaMenuLabels.Bind("Character", "Confirm", _confirm, new Rect(1360, 870, 320, 75));
        _root.AddComponent<FigmaCharacterCardUpdater>().Refresh = Refresh;
        Refresh();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_cards[0].gameObject);
    }

    private void ChangePage(int direction)
    {
        _page = Mathf.Clamp(_page + direction, 0, (_original.Length - 1) / 3);
        _selected = -1;
        Refresh();
    }

    private void Refresh()
    {
        _art.sprite = _page == 0 || _later == null ? _first : _later;
        _previous.interactable = _page > 0;
        _next.interactable = (_page + 1) * 3 < _original.Length;
        for (int i = 0; i < _cards.Length; i++)
        {
            int index = _page * 3 + i;
            bool exists = index < _original.Length;
            _cards[i].interactable = exists && _original[index].interactable;
            _names[i].text = exists ? CharacterSelectionCatalog.GetName(index) : "";
            var colors = _cards[i].colors;
            Color normal = index == _selected ? new Color(.2f,.55f,1,.35f) : new Color(1,1,1,0);
            if (colors.normalColor != normal)
            {
                colors.normalColor = normal;
                _cards[i].colors = colors;
            }
        }
        _confirm.interactable = _selected >= 0 && _original[_selected].interactable;
    }

    internal void SetVisible(bool visible) { if (_root != null) _root.SetActive(visible); }

    internal void Dispose()
    {
        if (_root != null) UnityEngine.Object.Destroy(_root);
        if (_first != null) UnityEngine.Object.Destroy(_first);
        if (_later != null) UnityEngine.Object.Destroy(_later);
    }

    private static Button ActionButton(Transform parent, string name, float x, float y, float w, float h, Action action)
    {
        var image = FigmaMenu.Rect(parent, name, x,y,w,h).gameObject.AddComponent<Image>();
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(1,1,1,0);
        colors.highlightedColor = new Color(.55f,.77f,1,.25f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(.55f,.77f,1,.45f);
        colors.disabledColor = new Color(0,0,0,.44f);
        button.colors = colors;
        button.onClick.AddListener(() => action());
        return button;
    }
}

internal sealed class FigmaCharacterCardUpdater : MonoBehaviour
{
    internal Action Refresh;
    private void LateUpdate() => Refresh?.Invoke();
}
