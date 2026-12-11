using System;
using UnityEngine;
using UnityEngine.EventSystems;

internal sealed class MenuLeaveDialog : MonoBehaviour
{
    private static int _openCount;
    internal static bool IsOpen => _openCount > 0;

    private void OnEnable() => _openCount++;
    private void OnDisable() => _openCount--;

    [SerializeField] private CanvasGroup _screen;
    [SerializeField] private MenuControl _stay,_leave;
    private GameObject _previous;

    internal static MenuLeaveDialog Build(RectTransform frame,CanvasGroup screen)
    {
        var overlay=MenuKit.Fill(frame,"Leave Confirmation",0,0,1920/1.3333333f,1080/1.3333333f,new Color32(1,4,9,175));
        overlay.raycastTarget=true;
        var view=overlay.gameObject.AddComponent<MenuLeaveDialog>();
        view._screen=screen;
        var panel=MenuKit.Fill(overlay.transform,"Dialog Panel",519,308,402,195,new Color32(19,36,56,255));
        MenuKit.Border(panel.transform,"Dialog Outline",0,0,402,195,MenuKit.Accent);
        MenuKit.Text(panel.transform,"Dialog Title","Leave lobby?",27,28,348,45,MenuKit.Serif,36,MenuKit.Ink);
        MenuKit.Text(panel.transform,"Dialog Body","You will return to the main menu.",27,76,348,30,MenuKit.Inter,14,MenuKit.Muted);
        view._stay=MenuKit.Button(panel.transform,"Stay","Stay",190,127,80,42,MenuKit.Style.Secondary);
        view._leave=MenuKit.Button(panel.transform,"Leave","Leave",285,127,90,42,MenuKit.Style.Primary);
        overlay.gameObject.SetActive(false);
        return view;
    }

    internal void Init(Action leave)
    {
        _stay.Button.onClick.AddListener(Toggle);
        _leave.Button.onClick.AddListener(()=>leave());
        MenuKit.Link(_stay.Button,_leave.Button,_leave.Button,_leave.Button,_leave.Button);
        MenuKit.Link(_leave.Button,_stay.Button,_stay.Button,_stay.Button,_stay.Button);
    }

    internal void Toggle()
    {
        var events=EventSystem.current;
        bool open=!gameObject.activeSelf;
        if(open)_previous=events?.currentSelectedGameObject;
        _screen.interactable=_screen.blocksRaycasts=!open;
        gameObject.SetActive(open);
        if(events!=null)events.SetSelectedGameObject(open?_stay.gameObject:_previous);
    }
}

