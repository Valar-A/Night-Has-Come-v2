using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class FigmaWaitingRoom : MonoBehaviour
{
    private static int _openCount;
    internal static bool IsOpen => _openCount > 0;

    private void OnEnable() => _openCount++;
    private void OnDisable() => _openCount--;

    internal const int MaxSeats = 10;
    internal readonly struct Player
    {
        internal readonly string Name;
        internal readonly int Character;
        internal readonly bool Local;
        internal Player(string name,int character,bool local){Name=name;Character=character;Local=local;}
    }
    [SerializeField] private RectTransform _content,_roster,_open;
    [SerializeField] private CanvasGroup _fade;
    [SerializeField] private FigmaMainWeather _weather;
    [SerializeField] private Image[] _readyLines = new Image[MaxSeats];
    [SerializeField] private TMP_Text _count,_code,_capacity,_status,_openText;
    [SerializeField] private MenuControl _copy,_start,_back;
    [SerializeField] private MenuLeaveDialog _leave;
    [SerializeField] private GameObject[] _rows=new GameObject[MaxSeats];
    [SerializeField] private RawImage[] _portraits=new RawImage[MaxSeats];
    [SerializeField] private TMP_Text[] _names=new TMP_Text[MaxSeats],_characters=new TMP_Text[MaxSeats],_ready=new TMP_Text[MaxSeats];
    [SerializeField] private Image[] _dots=new Image[MaxSeats];
    private string _roomCode;
    private Coroutine _copied;
    private bool _initialized;

    internal static FigmaWaitingRoom Build(Transform canvas)
    {
        // A panel under ConnectScene's main Canvas, next to the menu panels (like Figma Game Menu).
        // Its own nested Canvas only keeps it drawn above the menu; scaling comes from the main Canvas.
        var root = new GameObject("Figma Waiting Room", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var rect = (RectTransform)root.transform;
        rect.SetParent(canvas, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var nested = root.GetComponent<Canvas>();
        nested.overrideSorting = true;
        nested.sortingOrder = 119;
        var view = root.AddComponent<FigmaWaitingRoom>();
        view.BuildHierarchy(root);
        root.SetActive(false);
        return view;
    }

    private void BuildHierarchy(GameObject root)
    {
        var background=new GameObject("Live Classroom",typeof(RectTransform)).AddComponent<RawImage>();
        background.transform.SetParent(root.transform,false);
        MenuKit.Stretch(background.rectTransform);
        background.raycastTarget=false;
        _weather=FigmaMainWeather.Build(root,background);
        var frame=FigmaMenu.Rect(root.transform,"Design Frame",0,0,1920,1080);
        var fit=frame.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=16f/9f;
        _content=FigmaMenu.Rect(frame,"Waiting Scene",0,0,1920,1080);
        _fade=_content.gameObject.AddComponent<CanvasGroup>();
        MenuKit.Atmosphere(_content,140,75,1130,580);
        MenuKit.Title(_content,"Waiting Room");
        MenuKit.Text(_content,"Roster Title","Player roster",180,198,350,42,MenuKit.Serif,36,MenuKit.Ink,FontWeight.Medium);
        _count=MenuKit.Text(_content,"Player Count","",530,199,212,42,MenuKit.Inter,12,MenuKit.Blue,FontWeight.SemiBold);
        _count.alignment=TextAlignmentOptions.MidlineRight;
        _count.characterSpacing=9;
        MenuKit.Fill(_content,"Roster Header Rule",180,252,562,1,MenuKit.Line);
        _roster=MenuKit.Box(_content,"Player Roster",180,253,562,10*46+24);
        var portraits=Resources.Load<Texture2D>("FigmaUI/CharacterPortraits");
        for(int i=0;i<_rows.Length;i++) BuildRow(i,portraits);
        _open=MenuKit.Box(_roster,"Open Seats",0,0,562,25);
        MenuKit.Fill(_open,"Seat Mark",0,12,13,1,MenuKit.Line);
        _openText=MenuKit.Text(_open,"Open Seat Count","",22,0,520,25,MenuKit.Inter,12,MenuKit.Muted);

        var title=MenuKit.Text(_content,"Code Label","LOBBY CODE",817,203,430,23,MenuKit.Inter,12,MenuKit.Blue,FontWeight.SemiBold);
        title.characterSpacing=12;
        _code=MenuKit.Text(_content,"Lobby Code","",817,224,443,92,MenuKit.Mono,74,MenuKit.AccentLight);
        _code.characterSpacing=9;
        _capacity=MenuKit.Text(_content,"Capacity","",817,313,443,30,MenuKit.Inter,14,MenuKit.Muted);
        MenuKit.Fill(_content,"Code Action Rule",817,364,443,1,MenuKit.Line);
        _copy=MenuKit.Button(_content,"Copy Code","Copy Code",817,375,95,42,MenuKit.Style.Secondary);
        _start=MenuKit.Button(_content,"Start Game","Start Game",1139,375,121,42,MenuKit.Style.Primary);
        MenuKit.Text(_content,"Copy Hint","Share this code with friends.",817,422,199,33,MenuKit.Inter,14,MenuKit.Muted);
        _status=MenuKit.Text(_content,"Waiting Status","",1016,422,244,47,MenuKit.Inter,14,MenuKit.Muted);
        _status.alignment=TextAlignmentOptions.MidlineRight;
        _status.textWrappingMode=TextWrappingModes.Normal;
        _back=MenuKit.Footer(_content);
        _leave=MenuLeaveDialog.Build(frame,_fade);
    }

    private void BuildRow(int i,Texture2D texture)
    {
        var row=MenuKit.Box(_roster,"Player Row "+(i+1),0,46*i,562,46);
        _rows[i]=row.gameObject;
        var portrait=MenuKit.Box(row,"Portrait",0,8,29,29).gameObject.AddComponent<RawImage>();
        portrait.texture=texture;
        portrait.raycastTarget=false;
        _portraits[i]=portrait;
        _names[i]=MenuKit.Text(row,"Name","",41,2,340,22,MenuKit.Inter,13,MenuKit.Ink,FontWeight.SemiBold);
        _characters[i]=MenuKit.Text(row,"Character","",41,21,340,23,MenuKit.Inter,14,MenuKit.Muted);
        _dots[i]=MenuKit.Fill(row,"Ready Dot",472,21,6,6,MenuKit.AccentLight);
        _dots[i].sprite=MenuKit.DotSprite;
        _ready[i]=MenuKit.Text(row,"Ready Status","",485,0,77,46,MenuKit.Inter,12,MenuKit.Muted);
        _ready[i].alignment=TextAlignmentOptions.MidlineRight;
        _readyLines[i]=MenuKit.Fill(row,"Local Ready Accent",474,37,88,1,new Color32(146,201,255,128));
        _readyLines[i].gameObject.SetActive(false);
        MenuKit.Fill(row,"Roster Divider",0,45,562,1,MenuKit.Line);
    }

    internal void Init(Action start)
    {
        if(_initialized)return;
        _initialized=true;
        _start.Button.onClick.AddListener(()=>start());
        _copy.Button.onClick.AddListener(Copy);
        _back.Button.onClick.AddListener(()=>_leave.Toggle());
        _leave.Init(()=>NetworkBootstrap.Instance?.LeaveToMainMenu());
        _weather.Begin();
        _weather.Home=false;
    }

    internal void Show(bool visible)
    {
        if(gameObject.activeSelf==visible)return;
        gameObject.SetActive(visible);
        if(visible){StartCoroutine(MenuKit.Arrive(_fade,_content));EventSystem.current?.SetSelectedGameObject(_copy.gameObject);}
    }

    internal void Render(string code,int capacity,IReadOnlyList<Player> players,bool host,int minimum,bool allSelected,bool isPublic)
    {
        _roomCode=code;
        _code.text=code;
        _capacity.text=$"{(isPublic ? "Public" : "Private")} room \u00B7 {capacity} seats";
        _count.text=$"{players.Count} / {capacity} PLAYERS";
        int shown=Mathf.Min(players.Count,_rows.Length);
        int stride=shown<=8?54:46;
        for(int i=0;i<_rows.Length;i++)
        {
            _rows[i].SetActive(i<shown);
            if(i>=shown)continue;
            ((RectTransform)_rows[i].transform).anchoredPosition=Vector2.down*MenuKit.C(i*stride);
            var player=players[i];
            bool selected=CharacterSelectionCatalog.IsValid(player.Character);
            _names[i].text=player.Name;
            _characters[i].text=selected?CharacterSelectionCatalog.GetName(player.Character):"Choosing character";
            _portraits[i].enabled=selected;
            if(selected)_portraits[i].uvRect=new Rect(player.Character%3/3f,player.Character%6>2?0:.5f,1f/3f,.5f);
            _dots[i].color=selected?MenuKit.AccentLight:MenuKit.Muted;
            var status=_ready[i];
            status.text=player.Local ? (selected ? "Ready" : "Not ready") : (selected ? "READY" : "NOT READY");
            status.characterSpacing=player.Local ? 0 : 4;
            float inset=player.Local?8:0;
            float labelWidth=status.GetPreferredValues(status.text).x;
            var position=_dots[i].rectTransform.anchoredPosition;
            position.x=MenuKit.C(562-inset-13)-labelWidth;
            _dots[i].rectTransform.anchoredPosition=position;
            status.margin=new Vector4(0,0,MenuKit.C(inset),0);
            _readyLines[i].gameObject.SetActive(player.Local && selected);
            _ready[i].color=selected?MenuKit.AccentLight:MenuKit.Muted;
        }
        int seats=Mathf.Max(0,capacity-players.Count);
        _open.gameObject.SetActive(seats>0);
        _open.anchoredPosition=Vector2.down*MenuKit.C(stride*shown);
        _openText.text=seats==1?"1 seat open":$"{seats} seats open";
        _copy.Interactable=!string.IsNullOrEmpty(code);
        _start.gameObject.SetActive(host);
        _start.Interactable=host && players.Count>=minimum && allSelected;
        _status.text=!host?"Waiting for host...":players.Count<minimum?$"Need {minimum} players to start.":!allSelected?"Waiting for everyone to choose a character.":"";
        var next=_start.Interactable?_start.Button:_back.Button;
        MenuKit.Link(_copy.Button,_back.Button,next,_back.Button,next);
        MenuKit.Link(_start.Button,_copy.Button,_back.Button,_copy.Button,_back.Button);
        MenuKit.Link(_back.Button,next,_copy.Button,next,_copy.Button);
    }

    private void Copy()
    {
        GUIUtility.systemCopyBuffer=_roomCode;
        if(_copied!=null)StopCoroutine(_copied);
        _copied=StartCoroutine(CopyFeedback());
    }
    private System.Collections.IEnumerator CopyFeedback()
    {
        _copy.Label.text="Copied";
        yield return new WaitForSecondsRealtime(1.2f);
        _copy.Label.text="Copy Code";
        _copied=null;
    }
    private void Update()
    {
        if(Keyboard.current?.escapeKey.wasPressedThisFrame==true || Gamepad.current?.buttonEast.wasPressedThisFrame==true)
            _leave.Toggle();
    }
}


