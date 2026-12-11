using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class LobbyCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler,
    ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
{
    private static readonly Color RestBorder = new Color32(143, 167, 182, 77);
    [SerializeField] private FigmaLobbyMenu _menu;
    [SerializeField] private Button _button;
    [SerializeField] private RectTransform _card, _arrow, _label;
    [SerializeField] private Image _shadow, _hover, _inset;
    [SerializeField] private Image[] _edges;
    [SerializeField] private CanvasGroup _fade;
    [SerializeField] private Vector2 _arrowRest;
    private Coroutine _hotTween, _pressTween;
    private float _hot, _arrive = 1;
    internal Button Button => _button;

    internal void Configure(FigmaLobbyMenu menu, Button button, RectTransform card, Image shadow, Image hover,
        Image[] edges, Image inset, RectTransform arrow, RectTransform label)
    {
        _menu = menu;
        _button = button;
        _card = card;
        _shadow = shadow;
        _hover = hover;
        _edges = edges;
        _inset = inset;
        _arrow = arrow; _label = label;
        _arrowRest = arrow.anchoredPosition;
        _fade = card.gameObject.AddComponent<CanvasGroup>();
        Paint(0);
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (Button.IsInteractable()) _menu.PointAt(this);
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
    public void OnPointerDown(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && Button.IsInteractable()) Press(.97f, .09f);
    }
    public void OnPointerUp(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) Press(1, .16f);
    }

    private void Press(float scale, float duration)
    {
        if (_pressTween != null) StopCoroutine(_pressTween);
        float initial = _card.localScale.x;
        _pressTween = StartCoroutine(MainMenuTween.Run(duration, t =>
            _card.localScale = Vector3.one * Mathf.Lerp(initial, scale, t)));
    }

    // Hover and keyboard focus share one look, as .menu-button:hover,.menu-button:focus-visible do.
    internal void SetHot(bool hot)
    {
        if (!isActiveAndEnabled) { Paint(hot ? 1 : 0); return; }
        if (_hotTween != null) StopCoroutine(_hotTween);
        float initial = _hot;
        _hotTween = StartCoroutine(MainMenuTween.Run(.16f, t => Paint(Mathf.Lerp(initial, hot ? 1 : 0, t))));
    }

    internal void Arrive(float t)
    {
        _arrive = t;
        Paint(_hot);
    }

    private void Paint(float value)
    {
        _hot = value;
        if (_label != null) _label.anchoredPosition = new Vector2(FigmaLobbyMenu.C(70 + 4 * value), FigmaLobbyMenu.C(2 * value));
        _fade.alpha = _arrive;
        _card.anchoredPosition = new Vector2(-FigmaLobbyMenu.C(16) * (1 - _arrive), -FigmaLobbyMenu.C(4) * (1 - _arrive));
        _hover.color = new Color(1, 1, 1, value);
        var border = new Color32(137,184,223,49);
        foreach (var edge in _edges) edge.color = border;
        _inset.color = new Color(127 / 255f, 184 / 255f, 240 / 255f, value);
        // box-shadow 0 4px 0 -> 0 6px 0 while the card lifts 3px.
        _shadow.rectTransform.anchoredPosition = new Vector2(0, -FigmaLobbyMenu.C(4 + 2 * value));
        _arrow.anchoredPosition = _arrowRest + Vector2.right * FigmaLobbyMenu.C(4) * value;
    }

    private void OnDisable()
    {
        if (_card == null) return;
        if (_hotTween != null) StopCoroutine(_hotTween);
        if (_pressTween != null) StopCoroutine(_pressTween);
        _hotTween = _pressTween = null;
        _card.localScale = Vector3.one;
        Paint(0);
    }
}
