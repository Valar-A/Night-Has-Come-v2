using UnityEngine;
using UnityEngine.EventSystems;

internal sealed class JoinLobbyFocus : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    private bool _hover,_focus;
    private System.Action<bool> _draw;
    internal void Set(System.Action<bool> paint) => _draw=paint;
    public void OnPointerEnter(PointerEventData data) { _hover=true; Draw(); }
    public void OnPointerExit(PointerEventData data) { _hover=false; Draw(); }
    public void OnSelect(BaseEventData data) { _focus=data is AxisEventData; Draw(); }
    public void OnDeselect(BaseEventData data) { _focus=false; Draw(); }
    private void OnDisable() { _hover=_focus=false; Draw(); }
    private void Draw()=>_draw?.Invoke(_hover||_focus);
}
