using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class MainMenuAction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler,
    ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler, IMoveHandler
{
    [SerializeField] private FigmaMainMenu _menu;
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _label;
    [SerializeField] private Image _surface, _marker;
    [SerializeField] private Color _rest;
    [SerializeField] private Vector2 _labelRest;
    private Material _glow;
    private Coroutine _focusTween, _pressTween;
    private float _strength;
    private bool _focused;
    private const float PopScale = .18f, PopLift = 8f;

    internal void Configure(FigmaMainMenu menu, Button button, TMP_Text label, Image surface, Image marker, Color rest)
    {
        _menu = menu;
        _button = button;
        _label = label;
        _surface = surface;
        _marker = marker;
        _rest = rest;
        if (marker != null)
        {
            // Pop-up hover grows from the label's left-middle, so the text stays on the x=180 grid.
            var rect = label.rectTransform;
            rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = _labelRest = new Vector2(0, -rect.sizeDelta.y / 2);
        }
        if (Application.isPlaying) EnsureGlow();
        Paint(0);
    }

    private void Awake() => EnsureGlow();

    // The glow color animates per item, so each item gets its own material instance at runtime.
    private void EnsureGlow()
    {
        if (_marker != null && _label != null && _glow == null)
            _glow = FigmaMainMenu.Underlay(_label, Color.clear, 1f, 0f);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (_button.IsInteractable()) _menu.PointAt(this, data);
    }
    public void OnPointerMove(PointerEventData data)
    {
        if (data.delta.sqrMagnitude > 0) OnPointerEnter(data);
    }
    public void OnPointerExit(PointerEventData data) => _menu.PointerLeft(this);
    public void OnSelect(BaseEventData data)
    {
        if (data is AxisEventData) _menu.NavigateTo(this);
    }
    public void OnDeselect(BaseEventData data) => _menu.Deselect(this);
    public void OnMove(AxisEventData data)
    {
        var current = EventSystem.current?.currentSelectedGameObject;
        if (current != null && current.TryGetComponent<MainMenuAction>(out var item)) _menu.NavigateTo(item);
    }
    public void OnPointerDown(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || !_button.IsInteractable()) return;
        _menu.PointAt(this, data);
        Press(.97f, .09f);
    }
    public void OnPointerUp(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) Press(1, .16f);
    }

    private void Press(float scale, float duration)
    {
        if (_pressTween != null) StopCoroutine(_pressTween);
        float initial = transform.localScale.x;
        _pressTween = StartCoroutine(MainMenuTween.Run(duration, t =>
            transform.localScale = Vector3.one * Mathf.Lerp(initial, scale, t)));
    }

    internal void SetFocus(bool focused)
    {
        if (_focused == focused || !gameObject.activeInHierarchy) return;
        if (!focused) { Clear(); return; }
        _focused = true;
        if (_focusTween != null) StopCoroutine(_focusTween);
        float initial = _strength;
        _focusTween = StartCoroutine(MainMenuTween.Run(.16f, value => Paint(Mathf.Lerp(initial, focused ? 1 : 0, value))));
    }

    internal void Clear()
    {
        if (_focusTween != null) StopCoroutine(_focusTween);
        _focusTween = null;
        _focused = false;
        // Menu items settle back down over 160ms; dialog buttons and disabled objects reset at once.
        if (_marker == null || !isActiveAndEnabled) { Paint(0); return; }
        float initial = _strength;
        _focusTween = StartCoroutine(MainMenuTween.Run(.16f, value => Paint(Mathf.Lerp(initial, 0, value))));
    }

    private void Paint(float value)
    {
        _strength = value;
        if (_marker == null)
        {
            _label.color = Color.Lerp(_rest, new Color32(233, 244, 255, 255), value);
            _surface.color = Color.Lerp(new Color32(88, 118, 151, 160), new Color32(127, 184, 240, 255), value);
            return;
        }
        // Pop-up hover: the label lifts and grows; no backplate and no marker line.
        bool danger = _rest.r > _rest.b;
        _label.color = Color.Lerp(_rest, danger ? new Color32(255, 196, 199, 255) : new Color32(245, 250, 255, 255), value);
        _label.rectTransform.anchoredPosition = _labelRest + Vector2.up * FigmaMainMenu.Css(PopLift * value);
        _label.rectTransform.localScale = Vector3.one * (1 + PopScale * value);
        _surface.color = Color.clear;
        _marker.color = Color.clear;
        if (_glow != null) _glow.SetColor(ShaderUtilities.ID_UnderlayColor, danger
            ? new Color(180/255f, 67/255f, 74/255f, (70/255f) * value)
            : new Color(97/255f, 186/255f, 1, (70/255f) * value));
    }

    private void OnDestroy() => Destroy(_glow);

    private void OnDisable()
    {
        if (_label == null) return;
        Clear();
        _pressTween = null;
        transform.localScale = Vector3.one;
    }
}
