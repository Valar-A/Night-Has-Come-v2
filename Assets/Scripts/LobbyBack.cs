using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class LobbyBack : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private TMP_Text _label;
    private Coroutine _tween;
    private float _value;
    private bool _pointer, _selected;

    internal void Configure(FigmaLobbyMenu menu, Button button, TMP_Text label) => _label = label;

    public void OnPointerEnter(PointerEventData data) { _pointer = true; Refresh(); }
    public void OnPointerExit(PointerEventData data) { _pointer = false; Refresh(); }
    public void OnSelect(BaseEventData data) { _selected = data is AxisEventData; Refresh(); }
    public void OnDeselect(BaseEventData data) { _selected = false; Refresh(); }

    // .quiet:hover color: muted -> accent-light, 160ms.
    private void Refresh()
    {
        float target = _pointer || _selected ? 1 : 0;
        if (!isActiveAndEnabled) { Paint(target); return; }
        if (_tween != null) StopCoroutine(_tween);
        float initial = _value;
        _tween = StartCoroutine(MainMenuTween.Run(.16f, t => Paint(Mathf.Lerp(initial, target, t))));
    }

    private void Paint(float value)
    {
        _value = value;
        _label.color = Color.Lerp(FigmaLobbyMenu.Muted, FigmaLobbyMenu.AccentLight, value);
    }

    private void OnDisable()
    {
        _pointer = _selected = false;
        if (_label != null) Paint(0);
    }
}
