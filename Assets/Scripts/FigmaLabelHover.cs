using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class FigmaLabelHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    private RectTransform _label;
    private Button _button;
    private Sprite _ownedSprite;
    private bool _pointer, _keyboard;
    private static FigmaLabelHover _keyboardOwner;
    private const float Duration = .12f;
    private const float Scale = 1.08f;

    internal static void Attach(Button button, RectTransform label, Sprite ownedSprite = null)
    {
        button.transition = Selectable.Transition.None;
        if (button.targetGraphic != null)
            button.targetGraphic.color = Color.clear;
        label.gameObject.GetComponent<Graphic>().raycastTarget = false;
        var effect = button.gameObject.AddComponent<FigmaLabelHover>();
        effect._label = label;
        effect._button = button;
        effect._ownedSprite = ownedSprite;
    }

    public void OnPointerEnter(PointerEventData data)
    {
        _keyboardOwner?.OnDeselect(data);
        _pointer = true;
    }
    public void OnPointerExit(PointerEventData data) { _pointer = false; }
    public void OnSelect(BaseEventData data)
    {
        _keyboard = data is AxisEventData || Input.GetKey(KeyCode.Tab)
            || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow)
            || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow);
        if (_keyboard) _keyboardOwner = this;
    }

    public void OnDeselect(BaseEventData data)
    {
        _keyboard = false;
        if (_keyboardOwner == this) _keyboardOwner = null;
    }

    private void Update()
    {
        if (_label == null) return;
        float target = (_pointer || _keyboard) && _button.IsInteractable() ? Scale : 1f;
        float size = Mathf.MoveTowards(_label.localScale.x, target, (Scale - 1f) * Time.unscaledDeltaTime / Duration);
        _label.localScale = new Vector3(size, size, 1f);
    }

    private void OnDisable()
    {
        _pointer = false;
        OnDeselect(null);
        if (_label != null) _label.localScale = Vector3.one;
    }

    private void OnDestroy()
    {
        if (_ownedSprite != null) Destroy(_ownedSprite);
    }
}

internal static class FigmaMenuLabels
{
    private readonly struct Label
    {
        internal readonly string Asset;
        internal readonly Rect Bounds;
        internal Label(string asset, float x, float y, float w, float h)
        {
            Asset = asset;
            Bounds = new Rect(x, y, w, h);
        }
    }

    private static readonly Dictionary<string, Label> Labels = new()
    {
        ["Main/Play"] = new("MainPlay", 869, 448, 200, 55),
        ["Main/Game Options"] = new("MainGameOptions", 696, 616, 583, 55),
        ["Main/Exit"] = new("MainExit", 881, 784, 187, 55),
        ["Lobby/Join Lobby"] = new("LobbyJoinLobby", 740, 298, 446, 54),
        ["Lobby/Create Lobby"] = new("LobbyCreateLobby", 663, 451, 577, 54),
        ["Lobby/Browse Lobby"] = new("LobbyBrowseLobby", 665, 605, 585, 53),
        ["Lobby/Exit"] = new("LobbyExit", 867, 758, 181, 53),
        ["Tutorial/Rules"] = new("TutorialRules", 372, 495, 191, 48),
        ["Tutorial/Steps"] = new("TutorialSteps", 394, 616, 177, 43),
        ["Tutorial/Controls"] = new("TutorialControls", 396, 741, 295, 43),
        ["Join/Back"] = new("JoinBack", 339, 888, 82, 32),
        ["Join/Join"] = new("JoinJoin", 1481, 889, 70, 34),
        ["Create/Confirm"] = new("CreateConfirm", 302, 890, 142, 30),
        ["Create/Cancel"] = new("CreateCancel", 1471, 888, 121, 30),
        ["Create/Two Mafia"] = new("CreateTwoMafia", 987, 543, 29, 44),
        ["Create/Three Mafia"] = new("CreateThreeMafia", 1273, 543, 29, 44),
        ["Create/Public"] = new("CreatePublic", 987, 681, 115, 36),
        ["Browse/Back"] = new("BrowseBack", 918, 872, 82, 31),
        ["Character/Back"] = new("CharacterBack", 339, 888, 82, 32),
        ["Character/Confirm"] = new("CharacterConfirm", 1482, 889, 81, 29)
    };

    internal static bool Bind(string screen, string name, Button button, Rect hit)
    {
        if (!Labels.TryGetValue(screen + "/" + name, out Label label)) return false;
        Sprite sprite = FigmaMenu.LoadArt("MenuLabels/" + label.Asset);
        if (sprite == null) return false;

        Rect bounds = label.Bounds;
        var rect = FigmaMenu.Rect(button.transform, "Animated Figma label",
            (bounds.x - hit.x) * 1920f / hit.width, (bounds.y - hit.y) * 1080f / hit.height,
            bounds.width * 1920f / hit.width, bounds.height * 1080f / hit.height);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        FigmaLabelHover.Attach(button, rect, sprite);
        return true;
    }
}
