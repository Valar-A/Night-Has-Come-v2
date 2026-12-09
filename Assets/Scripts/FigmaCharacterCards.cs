using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class FigmaCharacterCards
{
    private readonly GameObject _root;
    private readonly Button[] _original;
    private readonly RawImage[] _sourcePortraits;
    private readonly Texture2D _figmaPortraits;
    private readonly Button[] _cards = new Button[3];
    private readonly RawImage[] _portraits = new RawImage[3];
    private readonly Outline[] _outlines = new Outline[3];
    private readonly TMP_Text[] _names = new TMP_Text[3];
    private readonly TMP_Text[] _status = new TMP_Text[3];
    private readonly Button _previous, _next, _confirm;
    private int _page, _selected = -1;

    internal FigmaCharacterCards(Button[] original, RawImage[] sourcePortraits)
    {
        _original = original;
        _sourcePortraits = sourcePortraits;
        _figmaPortraits = Resources.Load<Texture2D>("FigmaUI/Character");
        _root = new GameObject("Figma Character Selection", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = _root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        var scaler = _root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        MenuClassroomVideo.Background(_root.transform);
        var frame = FigmaMenu.Rect(_root.transform, "Design Frame", 0, 0, 1920, 1080);
        var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio = 16f / 9f;
        MenuClassroomVideo.Glass(frame, 125, 74, 1670, 925);
        MenuClassroomVideo.Header(frame, "CHARACTER SELECTION");

        for (int i = 0; i < _cards.Length; i++)
        {
            int slot = i;
            _cards[i] = ActionButton(frame, "Character Card", 352 + i * 463, 350, 298, 430, () =>
            {
                _selected = _page * 3 + slot;
                Refresh();
            });
            Transform card = _cards[i].transform;
            var plate = FigmaMenu.Rect(card, "Charcoal Card", 0, 0, 1920, 1080).gameObject.AddComponent<Image>();
            plate.color = new Color32(19, 22, 26, 240);
            plate.raycastTarget = false;
            _outlines[i] = plate.gameObject.AddComponent<Outline>();
            _outlines[i].effectDistance = new Vector2(2, 2);
            _outlines[i].useGraphicAlpha = false;
            _portraits[i] = FigmaMenu.Rect(card, "Portrait", 180, 145, 1560, 605).gameObject.AddComponent<RawImage>();
            FigmaLabelHover.Attach(_cards[i], _portraits[i].rectTransform);
            _names[i] = MenuClassroomVideo.Label(card, "", 0, 805, 1920, 170, 31);
            _status[i] = MenuClassroomVideo.Label(card, "", 0, 26, 1920, 104, 19);
            _status[i].characterSpacing = 5;
        }

        _previous = ActionButton(frame, "Previous page", 186, 445, 125, 180, () => ChangePage(-1));
        _next = ActionButton(frame, "Next page", 1660, 445, 105, 180, () => ChangePage(1));
        BindText(_previous, "‹", 70);
        BindText(_next, "›", 70);

        var back = ActionButton(frame, "Back", 224, 870, 320, 75, () => NetworkBootstrap.Instance?.LeaveToMainMenu());
        BindText(back, "BACK", 30);
        _confirm = ActionButton(frame, "Confirm", 1360, 870, 320, 75, () =>
        {
            if (_selected >= 0 && _original[_selected].interactable) _original[_selected].onClick.Invoke();
        });
        BindText(_confirm, "NEXT", 30);
        _root.AddComponent<FigmaCharacterCardUpdater>().Refresh = Refresh;
        Refresh();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_cards[0].gameObject);
    }

    private void ChangePage(int direction)
    {
        _page = Mathf.Clamp(_page + direction, 0, (_original.Length - 1) / 3);
        Refresh();
    }

    private void Refresh()
    {
        _previous.interactable = _page > 0;
        _next.interactable = (_page + 1) * 3 < _original.Length;
        _previous.GetComponentInChildren<TMP_Text>().alpha = _previous.interactable ? 1f : .35f;
        _next.GetComponentInChildren<TMP_Text>().alpha = _next.interactable ? 1f : .35f;
        for (int i = 0; i < _cards.Length; i++)
        {
            int index = _page * 3 + i;
            bool exists = index < _original.Length;
            _cards[i].gameObject.SetActive(exists);
            if (!exists) continue;

            bool available = _original[index].interactable;
            bool selected = index == _selected && available;
            bool focused = _portraits[i].rectTransform.localScale.x > 1.001f;
            _cards[i].interactable = available;
            _names[i].text = CharacterSelectionCatalog.GetName(index);
            _outlines[i].effectColor = selected ? new Color32(236, 218, 178, 255)
                : focused ? new Color32(221, 226, 233, 255) : new Color32(131, 143, 155, 120);
            _status[i].text = selected ? "SELECTED" : available ? "" : "UNAVAILABLE";
            var source = _sourcePortraits != null && index < _sourcePortraits.Length ? _sourcePortraits[index] : null;
            if (index < 2 && _figmaPortraits != null)
            {
                _portraits[i].enabled = true;
                _portraits[i].texture = _figmaPortraits;
                _portraits[i].uvRect = new Rect((403f + index * 461f) / 1920f, 452f / 1080f, 194f / 1920f, 190f / 1080f);
                _portraits[i].color = available ? Color.white : new Color(1f, 1f, 1f, .45f);
                continue;
            }
            _portraits[i].enabled = source != null && source.texture != null;
            if (source != null)
            {
                _portraits[i].texture = source.texture;
                _portraits[i].uvRect = source.uvRect;
                _portraits[i].color = source.color;
            }
        }

        _confirm.interactable = _selected >= 0 && _original[_selected].interactable;
        _confirm.GetComponentInChildren<TMP_Text>().alpha = _confirm.interactable ? 1f : .45f;
    }

    internal void SetVisible(bool visible) { if (_root != null) _root.SetActive(visible); }

    internal void Dispose() { if (_root != null) UnityEngine.Object.Destroy(_root); }

    private static void BindText(Button button, string text, int size)
    {
        FigmaLabelHover.Attach(button, MenuClassroomVideo.Label(button.transform, text, 0, 0, 1920, 1080, size).rectTransform);
    }

    private static Button ActionButton(Transform parent, string name, float x, float y, float w, float h, Action action)
    {
        var image = FigmaMenu.Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action());
        return button;
    }
}

internal sealed class FigmaCharacterCardUpdater : MonoBehaviour
{
    internal Action Refresh;
    private void LateUpdate() => Refresh?.Invoke();
}
