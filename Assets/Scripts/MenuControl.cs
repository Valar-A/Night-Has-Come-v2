using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Visual states of a prototype button (.button, .choice, .icon-button, .button.primary, .quiet):
// rest, hover/keyboard focus (160ms), pressed (scale .97), "on" (aria-pressed) and disabled.
internal sealed class MenuControl : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler,
    IDeselectHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _fill, _edge, _glow;
    [SerializeField] private TMP_Text _label, _icon;
    [SerializeField] private MenuKit.Style _style;
    [SerializeField] private bool _quiet;
    [SerializeField] private CanvasGroup _opacity;

    private bool _suppressNextFocus;

    internal void SuppressNextFocus() => _suppressNextFocus = true;

    private bool _hover, _focus, _on, _wasInteractable = true;
    private float _hot;
    private Coroutine _tween, _press;

    internal Button Button => _button;
    internal TMP_Text Label => _label;

    internal bool On
    {
        get => _on;
        set { _on = value; Paint(); }
    }

    internal bool Interactable
    {
        get => _button.interactable;
        set { _button.interactable = value; _wasInteractable = value; if (!value) { _hot = 0; transform.localScale = Vector3.one; } Paint(); }
    }

    internal void Configure(Button button, Image fill, Image edge, Image glow, TMP_Text label, MenuKit.Style style)
    {
        _button = button; _fill = fill; _edge = edge; _glow = glow; _label = label; _style = style;
        _fill.sprite=MenuKit.Wash;
        if (style != MenuKit.Style.Paging)
        {
        _edge.sprite=null;
        _edge.type=Image.Type.Simple;
        _edge.rectTransform.anchorMax=new Vector2(1,0);
        _edge.rectTransform.offsetMin=Vector2.zero;
        _edge.rectTransform.offsetMax=new Vector2(0,MenuKit.C(1));
        }
        _opacity = gameObject.AddComponent<CanvasGroup>();
        Paint();
    }

    internal void ConfigureQuiet(Button button, TMP_Text label, TMP_Text icon)
    {
        _button = button; _label = label; _icon = icon; _quiet = true;
        Paint();
    }

    private void LateUpdate()
    {
        if (_button.interactable == _wasInteractable) return;
        _wasInteractable = _button.interactable;
        if (!_wasInteractable) _hot = 0;
        Paint();
    }

    public void OnPointerEnter(PointerEventData _) { _hover = true; Animate(); }
    public void OnPointerExit(PointerEventData _) { _hover = false; Animate(); }
    public void OnSelect(BaseEventData _)
    {
        _focus = !_suppressNextFocus;
        _suppressNextFocus = false;
        Animate();
    }
    public void OnDeselect(BaseEventData _) { _focus = false; Animate(); }

    public void OnPointerDown(PointerEventData _)
    {
        if (!_button.interactable || !isActiveAndEnabled) return;
        if (_press != null) StopCoroutine(_press);
        _press = StartCoroutine(MainMenuTween.Run(.09f, t => transform.localScale = Vector3.one * Mathf.Lerp(1, .97f, t)));
    }

    public void OnPointerUp(PointerEventData _)
    {
        if (!isActiveAndEnabled) return;
        if (_press != null) StopCoroutine(_press);
        float start = transform.localScale.x;
        _press = StartCoroutine(MainMenuTween.Run(.16f, t => transform.localScale = Vector3.one * Mathf.Lerp(start, 1, t)));
    }

    private void Animate()
    {
        if (_tween != null) StopCoroutine(_tween);
        float target = (_hover || _focus) && _button.interactable ? 1 : 0;
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy) { _hot = target; Paint(); return; }
        float start = _hot;
        _tween = StartCoroutine(MainMenuTween.Run(.16f, t => { _hot = Mathf.Lerp(start, target, t); Paint(); }));
    }

    private void OnDisable()
    {
        _hover = _focus = false;
        _hot = 0;
        transform.localScale = Vector3.one;
        Paint();
    }

    internal void Paint()
    {
        if (_button == null) return;
        bool enabledState = _button.interactable;
        if (_quiet)
        {
            _label.color = Color.Lerp(MenuKit.Muted, MenuKit.AccentLight, _hot);
            return;
        }

        bool primary = _style == MenuKit.Style.Primary;
        bool marked = primary || _on;
        Color rest = marked ? new Color32(34,70,111,133) : Color.clear;
        Color hover = new Color32(49,90,138,160);
        Color ink = marked ? MenuKit.AccentLight : MenuKit.Ink;
        Color hoverInk = MenuKit.AccentLight;
        _fill.color = Color.Lerp(rest,hover,_hot);
        Color edge = marked || _style == MenuKit.Style.Paging ? new Color32(146,201,255,153) : (Color)Color.clear;
        _edge.color = Color.Lerp(edge, MenuKit.Accent, _hot);
        _label.color = Color.Lerp(ink, hoverInk, _hot);
        if (_glow != null) _glow.color = new Color(MenuKit.Accent.r / 255f, MenuKit.Accent.g / 255f, MenuKit.Accent.b / 255f, .35f * _hot);
        if (_opacity != null)
            _opacity.alpha = enabledState ? 1 : _style == MenuKit.Style.Paging ? .34f : _style == MenuKit.Style.Primary ? .34f : .42f;
    }
}
