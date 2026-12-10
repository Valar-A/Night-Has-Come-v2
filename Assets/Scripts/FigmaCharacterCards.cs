using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static FigmaMenuLayout;

internal sealed class FigmaCharacterCards
{
    private const int PageSize = 3;
    private const float CardWidth = 420, CardHeight = 490, CardTop = 264;
    private readonly GameObject _root;
    private readonly Button[] _original;
    private readonly RawImage[] _sources;
    private readonly Texture2D _atlas;
    private readonly TMP_FontAsset _inter, _serif;
    private readonly FigmaMenuFocus _focus = new();
    private readonly Card[] _cards = new Card[PageSize];
    private readonly bool[] _taken, _available;
    private readonly Button _previous, _next, _confirm, _back;
    private readonly TMP_Text _pageLabel, _feedback;
    private int _page, _selected = -1;
    private readonly FigmaLeaveDialog _leaveDialog;
    private readonly Material _takenPortrait;

    private sealed class Card
    {
        internal Button Button;
        internal Image Edge, Fill, Badge, SelectedEdge, TakenOutline;
        internal RawImage Portrait;
        internal TMP_Text Name, Tag;
    }

    internal FigmaCharacterCards(Button[] original, RawImage[] portraits)
    {
        _original = original;
        _sources = portraits;
        _taken = new bool[original.Length];
        _available = Array.ConvertAll(original, button => button.interactable);
        var grayscale = Resources.Load<Shader>("FigmaUI/TakenPortrait");
        if (grayscale != null) _takenPortrait = new Material(grayscale);
        _atlas = Resources.Load<Texture2D>("FigmaUI/CharacterPortraits");
        _serif = Resources.Load<TMP_FontAsset>("FigmaUI/Menu Serif");
        var font = Resources.Load<Font>("FigmaUI/InterMenu");
        if (font != null) _inter = TMP_FontAsset.CreateFontAsset(font);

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
        Fill(frame, "Character Shade", 0, 0, 1920, 1080, new Color32(7, 16, 32, 145));
        var title = Heading(frame, "Character Heading", "Character Selection");

        for (int slot = 0; slot < PageSize; slot++) _cards[slot] = BuildCard(frame, slot);
        _previous = ActionButton(frame, "Previous page", "←", 805, 782, 56, 56, () => ChangePage(-1));
        _next = ActionButton(frame, "Next page", "→", 964, 782, 56, 56, () => ChangePage(1));
        _pageLabel = Text(frame, "Page Number", "", 865, 782, 95, 56, 15, _inter, Muted, TextAlignmentOptions.Center);
        _confirm = ActionButton(frame, "Confirm", "Confirm  →", 1419, 782, 167, 56, Confirm);
        _feedback = Text(frame, "Character Feedback", "", 240, 861, 1346, 48, 18, _inter, Muted);
        _back = ActionButton(frame, "Back", "Back", 240, 1010, 145, 53, Back, style: false);
        Footer(frame, _back, _inter, _focus);
        var hints = frame.Find("Input Hints").GetComponent<TMP_Text>();
        hints.text = "ESC / B  Back      ENTER  Select      ←→  Navigate";

        var motion = new FigmaMenuPageMotion(frame, new Transform[] { title.transform, _cards[0].Edge.transform,
            _cards[1].Edge.transform, _cards[2].Edge.transform });
        var input = _root.AddComponent<FigmaCharacterInput>();
        input.Motion = motion;
        input.FocusFirst = FocusFirst;
        input.Back = Back;
        _leaveDialog = new FigmaLeaveDialog(frame, _inter, ActionButton, FocusFirst);
        RefreshPage();
    }

    private Card BuildCard(Transform parent, int slot)
    {
        float x = 240 + slot * 463;
        var hit = Fill(parent, "Character Card " + (slot + 1), x, CardTop, CardWidth, CardHeight, Color.clear);
        hit.raycastTarget = true;
        var button = hit.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        var edge = Fill(hit.transform, "Edge", 0, 0, CardWidth, CardHeight, Divider);
        var fill = Fill(edge.transform, "Card Fill", 1, 1, CardWidth - 2, CardHeight - 2, PanelFill);
        var portrait = Child(edge.transform, "Portrait", 1, 1, CardWidth - 2, 390).gameObject.AddComponent<RawImage>();
        portrait.raycastTarget = false;
        var badge = Fill(edge.transform, "Badge", 260, 17, 144, 36, ActionFill);
        var selectedEdge = Fill(edge.transform, "Selected Border", 0, 0, CardWidth, CardHeight, Color.clear);
        var ice = new Color32(127, 184, 240, 255);
        const float stroke = 8f / 3f;
        Fill(selectedEdge.transform, "Top", 0, 0, CardWidth, stroke, ice);
        Fill(selectedEdge.transform, "Bottom", 0, CardHeight - stroke, CardWidth, stroke, ice);
        Fill(selectedEdge.transform, "Left", 0, 0, stroke, CardHeight, ice);
        Fill(selectedEdge.transform, "Right", CardWidth - stroke, 0, stroke, CardHeight, ice);
        var takenOutline = Fill(badge.transform, "Taken Outline", 0, 0, 144, 36, Color.clear);
        var grey = new Color32(159, 168, 179, 220);
        Fill(takenOutline.transform, "Top", 0, 0, 144, 1, grey);
        Fill(takenOutline.transform, "Bottom", 0, 35, 144, 1, grey);
        Fill(takenOutline.transform, "Left", 0, 0, 1, 36, grey);
        Fill(takenOutline.transform, "Right", 143, 0, 1, 36, grey);
        var card = new Card
        {
            Button = button, Edge = edge, Fill = fill, Portrait = portrait, Badge = badge,
            SelectedEdge = selectedEdge, TakenOutline = takenOutline,
            Name = Text(edge.transform, "Name", "", 19, 397, 382, 55, 39, _serif, FigmaMainMenuStyle.Ink),
            Tag = Text(badge.transform, "Badge Text", "", 0, 0, 144, 36, 17, _inter,
                FigmaMainMenuStyle.Ink, TextAlignmentOptions.Center)
        };
        Text(edge.transform, "Role", "Role revealed at game start", 20, 447, 382, 29, 16, _inter, Muted);
        button.onClick.AddListener(() => SelectCard(slot));
        FigmaMenuButtonMotion.Attach(button, _focus, highlight =>
        {
            var position = edge.rectTransform.anchoredPosition;
            position.y = 8 * highlight;
            edge.rectTransform.anchoredPosition = position;
            edge.color = Color.Lerp(Divider, new Color32(127, 184, 240, 170), highlight);
        });
        return card;
    }

    private Button ActionButton(Transform parent, string name, string value, float x, float y,
        float width, float height, Action onClick, bool style = true)
    {
        var edge = Fill(parent, name, x, y, width, height, Divider);
        edge.raycastTarget = true;
        var button = edge.gameObject.AddComponent<Button>();
        button.targetGraphic = edge;
        button.onClick.AddListener(() => onClick());
        var label = Text(edge.transform, "Label", value, 0, 0, width, height, 19, _inter, FigmaMainMenuStyle.Ink,
            TextAlignmentOptions.Center);
        if (style)
        {
            Fill(edge.transform, "Button Fill", 1, 1, width - 2, height - 2, ActionFill).transform.SetAsFirstSibling();
            FigmaMenuButtonMotion.Attach(button, _focus, highlight =>
                edge.color = Color.Lerp(Divider, FigmaMainMenuStyle.Ice, highlight));
        }
        return button;
    }

    private void ChangePage(int amount)
    {
        int newPage = Mathf.Clamp(_page + amount, 0, (_original.Length - 1) / PageSize);
        if (newPage == _page) return;
        _page = newPage;
        RefreshPage();
        FocusFirst();
    }

    private void SelectCard(int slot)
    {
        int index = _page * PageSize + slot;
        if (index >= _original.Length || !_available[index] || _taken[index]) return;
        _selected = index;
        RefreshSelection();
    }

    private void Confirm()
    {
        if (_confirm.interactable && _original[_selected].interactable)
            _original[_selected].onClick.Invoke();
    }

    internal void SetAvailability(int index, bool available, bool taken)
    {
        if (_available[index] == available && _taken[index] == taken) return;
        _available[index] = available;
        _taken[index] = taken;
        if (taken && _selected == index) _selected = -1;
        RefreshSelection();
    }

    internal void SetFeedback(string message)
    {
        if (_feedback.text != message) _feedback.text = message;
    }

    private void RefreshPage()
    {
        _pageLabel.text = $"{_page + 1:00} / {(_original.Length + PageSize - 1) / PageSize:00}";
        _previous.interactable = _page > 0;
        _next.interactable = (_page + 1) * PageSize < _original.Length;
        PaintActionState(_previous);
        PaintActionState(_next);
        for (int slot = 0; slot < PageSize; slot++)
        {
            var card = _cards[slot];
            int index = _page * PageSize + slot;
            card.Button.gameObject.SetActive(index < _original.Length);
            if (index >= _original.Length) continue;
            card.Name.text = CharacterSelectionCatalog.GetName(index);
            var source = _sources[index];
            card.Portrait.texture = index < 6 && _atlas != null ? _atlas : source?.texture;
            card.Portrait.uvRect = index < 6 && _atlas != null
                ? new Rect(index % 3 / 3f, (1 - index / 3) / 2f, 1f / 3f, .5f) : source != null ? source.uvRect : new Rect(0, 0, 1, 1);
        }
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        var navigable = new System.Collections.Generic.List<Selectable>(PageSize + 4);
        var focused = EventSystem.current?.currentSelectedGameObject;
        for (int slot = 0; slot < PageSize; slot++)
        {
            int index = _page * PageSize + slot;
            if (index >= _original.Length) continue;
            var card = _cards[slot];
            bool selected = index == _selected;
            card.Button.interactable = _available[index] && !_taken[index];
            card.Fill.color = selected ? ActionFill : PanelFill;
            card.SelectedEdge.gameObject.SetActive(selected);
            card.Portrait.material = _taken[index] ? _takenPortrait : null;
            card.Portrait.color = _taken[index] && _takenPortrait == null ? new Color(.4f, .4f, .4f, 1) : Color.white;
            card.Name.color = _taken[index] ? Muted : FigmaMainMenuStyle.Ink;
            card.Badge.color = selected ? ActionFill : Color.clear;
            card.TakenOutline.gameObject.SetActive(_taken[index]);
            card.Tag.color = _taken[index] ? Muted : FigmaMainMenuStyle.Ink;
            card.Badge.gameObject.SetActive(selected || _taken[index]);
            card.Tag.text = selected ? "✓  Selected" : _taken[index] ? "Taken" : "";
            if (card.Button.interactable) navigable.Add(card.Button);
        }
        _confirm.interactable = _selected >= 0 && _available[_selected] && !_taken[_selected];
        PaintActionState(_confirm);
        if (_previous.interactable) navigable.Add(_previous);
        if (_next.interactable) navigable.Add(_next);
        if (_confirm.interactable) navigable.Add(_confirm);
        navigable.Add(_back);
        for (int i = 0; i < navigable.Count; i++)
        {
            var prev = navigable[(i + navigable.Count - 1) % navigable.Count];
            var next = navigable[(i + 1) % navigable.Count];
            bool card = Array.Exists(_cards, item => item.Button == navigable[i]);
            navigable[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = prev,
                selectOnRight = next, selectOnDown = card ? (_confirm.interactable ? _confirm : _back) : next,
                selectOnUp = card ? _back : navigable[0] };
        }
        if (!_leaveDialog.IsOpen && focused != null && focused.transform.IsChildOf(_root.transform) &&
            !navigable.Exists(item => item.gameObject == focused)) FocusFirst();
    }

    private void FocusFirst()
    {
        var card = Array.Find(_cards, item => item.Button.gameObject.activeSelf && item.Button.interactable);
        EventSystem.current?.SetSelectedGameObject((card?.Button ?? _back).gameObject);
    }

    private static void PaintActionState(Button button)
    {
        FigmaMenuPageMotion.Group(button.transform).alpha = button.interactable ? 1 : .4f;
    }

    private void Back() => _leaveDialog.Toggle();

    internal void SetVisible(bool visible)
    {
        if (_root != null) _root.SetActive(visible);
    }

    internal void Dispose()
    {
        if (_root != null) UnityEngine.Object.Destroy(_root);
        if (_takenPortrait != null) UnityEngine.Object.Destroy(_takenPortrait);
        if (_inter == null) return;
        foreach (var atlas in _inter.atlasTextures) UnityEngine.Object.Destroy(atlas);
        UnityEngine.Object.Destroy(_inter.material);
        UnityEngine.Object.Destroy(_inter);
    }
}

internal sealed class FigmaCharacterInput : MonoBehaviour
{
    internal FigmaMenuPageMotion Motion;
    internal Action FocusFirst, Back;

    private System.Collections.IEnumerator Start()
    {
        Motion.PrepareEntrance();
        yield return Motion.Enter();
        FocusFirst?.Invoke();
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true)
            Back?.Invoke();
    }
}
