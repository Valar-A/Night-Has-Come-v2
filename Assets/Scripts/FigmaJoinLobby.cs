using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static FigmaMainMenu;

internal sealed class FigmaJoinLobby : MonoBehaviour
{
    private static readonly Color32 Ink = new(233,244,255,255), Muted = new(173,190,208,255),
        Ice = new(127,184,240,255), Light = new(185,222,255,255), Error = new(242,168,172,255);
    // Scene references, filled by the Editor builder.
    [SerializeField] private TMP_InputField _input;
    [SerializeField] private TMP_Text _status, _submitLabel, _backLabel;
    [SerializeField] private Button _submit, _back;
    [SerializeField] private Image _outline, _fieldRing, _buttonFill, _buttonEdge, _buttonGlow;
    [SerializeField] private RectTransform _content, _arrow;
    [SerializeField] private CanvasGroup _fade, _buttonOpacity;
    [SerializeField] private JoinLobbyFocus _inputFocus, _submitFocus, _backFocus;

    // Runtime state.
    private Coroutine _hover;
    private float _emphasis;
    private bool _pending, _fieldSelected;

    // Build-time only.
    private TMP_FontAsset _serif, _inter, _mono;
    private Sprite _frameSprite;

    internal TMP_InputField Input => _input;
    internal bool CanSubmit => !_pending && Input.text.Length == 5;

    internal static FigmaJoinLobby Prepare(RectTransform page) =>
        page.TryGetComponent(out FigmaJoinLobby view) ? view : Build(page);

    // Creates the Join Lobby hierarchy under the page (run by the Editor builder).
    internal static FigmaJoinLobby Build(RectTransform page)
    {
        var view = page.gameObject.AddComponent<FigmaJoinLobby>();
        view.BuildHierarchy(page);
        return view;
    }

    // Runtime wiring: input filter, listeners and hover callbacks cannot be stored in the scene.
    internal void Init()
    {
        Input.onValidateInput = (_, _, c) => Ascii(c);
        Input.onValueChanged.AddListener(_ => ResetFeedbackOnEdit());
        Input.onSelect.AddListener(_ => { _fieldSelected = true; PaintField(); });
        Input.onDeselect.AddListener(_ => { _fieldSelected = false; PaintField(); });
        _inputFocus.Set(value =>
        {
            _fieldSelected = value;
            _fieldRing.color = value ? (Color)Light : Color.clear;
            PaintField();
        });
        _submitFocus.Set(HighlightSubmit);
        _backFocus.Set(value => _backLabel.color = value ? Light : Muted);
        Refresh();
    }

    private void BuildHierarchy(RectTransform page)
    {
        foreach (Transform child in page)
            if (child.name != "Lobby code input" && child.name != "Join" && child.name != "Back" && child.name != "Status")
                child.gameObject.SetActive(false);

        _serif = MakeFont("CormorantGaramond", "Join Lobby");
        _inter = MakeFont("InterMenu", "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .'");
        _mono = MakeFont("JetBrainsMono-Regular", "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 -");
        _content = FigmaMenu.Rect(page, "Join Scene", 0, 0, 1920, 1080);
        _content.SetAsFirstSibling();
        _fade = _content.gameObject.AddComponent<CanvasGroup>();

        var title = Text(_content, "Join Heading", "Join Lobby", Css(180), Css(164.6f-.924f*64), Css(700), Css(80), _serif, Css(64), Ink);
        title.alignment = TextAlignmentOptions.TopLeft;
        title.characterSpacing = -2.5f;
        if (_serif != null)
        {
            var heading = new Material(title.fontSharedMaterial) { name = "Join Title (Dilate)" };
            heading.SetFloat(ShaderUtilities.ID_FaceDilate, .14f);
            title.fontSharedMaterial = heading;
        }

        _frameSprite = MakeBorder();
        BuildPanel();
        var label = Text(_content, "Code Label", "FIVE-CHARACTER LOBBY CODE", Css(182), Css(198), Css(550), Css(17),
            _inter, Css(12), new Color32(162,189,217,255));
        label.characterSpacing = 12;
        label.fontWeight = FontWeight.SemiBold;

        _input = page.Find("Lobby code input").GetComponent<TMP_InputField>();
        _status = page.Find("Status").GetComponent<TMP_Text>();
        _submit = page.Find("Join").GetComponent<Button>();
        _back = page.Find("Back").GetComponent<Button>();
        ConfigureInput();
        ConfigureActions();
        Place(_status.rectTransform, Css(180), Css(305), Css(620), Css(20));
        _status.font = _inter;
        _status.fontSize = Css(14);
        _status.alignment = TextAlignmentOptions.MidlineLeft;
        _status.color = Muted;
        _status.raycastTarget = false;
        _status.enableAutoSizing = false;
        Refresh();
    }

    private static Sprite MakeBorder()
    {
        var texture = new Texture2D(8,8,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point, name="Join Border" };
        var pixels = new Color32[64];
        for (int y=0;y<8;y++)
            for (int x=0;x<8;x++)
                pixels[y*8+x] = new Color32(255,255,255, (byte)((x==0 || y==0 || x==7 || y==7) ? 255 : 0));
        texture.SetPixels32(pixels);
        texture.Apply(false,false);
        var sprite = Sprite.Create(texture,new Rect(0,0,8,8),Vector2.one*.5f,100,0,SpriteMeshType.FullRect,Vector4.one*2,false);
        sprite.name = "Join Border";
        return sprite;
    }

    private Image Border(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var border = Fill(parent,name,Css(x),Css(y),Css(w),Css(h),color);
        border.sprite = _frameSprite;
        border.type = Image.Type.Sliced;
        return border;
    }

    private void BuildPanel()
    {
        MenuKit.Atmosphere(_content,140,80,770,380);
    }

    private void ConfigureInput()
    {
        var rect=(RectTransform)Input.transform;
        Place(rect,Css(180),Css(221),Css(620),Css(76));
        var background=Input.targetGraphic as Image;
        background.sprite=null;
        background.sprite=MenuKit.Wash;
        background.color=new Color32(25,50,80,80);
        Input.transition=Selectable.Transition.None;
        foreach(var text in new[] { Input.textComponent, (TMP_Text)Input.placeholder })
        {
            text.font=_mono;
            text.fontSize=Css(42);
            text.enableAutoSizing=false;
            text.characterSpacing=20;
            text.alignment=TextAlignmentOptions.Center;
            text.margin=Vector4.zero;
            text.raycastTarget=false;
            Place(text.rectTransform,0,0,Css(620),Css(76));
        }
        Input.textComponent.color=Light;
        var placeholder=(TMP_Text)Input.placeholder;
        placeholder.text="- - - - -";
        placeholder.color=new Color32(130,152,174,255);
        Input.contentType=TMP_InputField.ContentType.Custom;
        Input.lineType=TMP_InputField.LineType.SingleLine;
        Input.characterValidation=TMP_InputField.CharacterValidation.None;
        Input.characterLimit=5;
        Input.richText=false;
        Input.onFocusSelectAll=false;
        Input.restoreOriginalTextOnEscape=false;
        _outline=MenuKit.Fill(rect,"Field Underline",0,75,620,1,new Color32(134,185,231,119));
        _fieldRing=MenuKit.Fill(rect,"Keyboard Underline",0,75,620,1,Color.clear);
        _inputFocus=Input.gameObject.AddComponent<JoinLobbyFocus>();
        Input.ForceLabelUpdate();
    }

    private static char Ascii(char value)
    {
        if (value >= 'a' && value <= 'z') return (char)(value - ('a'-'A'));
        return (value >= 'A' && value <= 'Z') || (value >= '0' && value <= '9') ? value : '\0';
    }

    private void ConfigureActions()
    {
        var submit=(RectTransform)_submit.transform;
        CleanButton(_submit,678,336,122,42);
        _buttonOpacity=submit.gameObject.AddComponent<CanvasGroup>();
        _buttonGlow=Border(submit,"Join Focus Ring",-4,-4,130,50,Color.clear);
        _buttonFill=Fill(submit,"Primary Fill",0,0,Css(122),Css(42),new Color32(34,70,111,133));
        _buttonFill.sprite=MenuKit.Wash;
        _buttonEdge=MenuKit.Fill(submit,"Primary Underline",0,41,122,1,Ice);
        _submitLabel=Text(submit,"Action Label","Join Lobby",Css(16),0,Css(91),Css(42),_inter,Css(13),Light);
        _submitLabel.fontWeight=FontWeight.SemiBold;
        _arrow=Arrow(submit,"Join Arrow",90,17,10,8,false,Light);
        _submitFocus=submit.gameObject.AddComponent<JoinLobbyFocus>();

        var back=(RectTransform)_back.transform;
        CleanButton(_back,180,758,71,40);
        Fill(_content,"Footer Rule",Css(180),Css(746),Css(1080),Css(1),new Color32(133,173,216,34));
        Arrow(back,"Back Arrow",5,17,11,8,true,Light);
        _backLabel=Text(back,"Back Label","Back",Css(28),0,Css(43),Css(40),_inter,Css(13),Muted);
        _backFocus=back.gameObject.AddComponent<JoinLobbyFocus>();
        Color key=new Color32(233,244,255,173);
        Text(_content,"Keybar Left","ESC / B  Back    ENTER  Select",Css(959),Css(746),Css(194),Css(64),_inter,Css(12),key);
        Arrow(_content,"Left Key",1160,776,8,6,true,key);
        Arrow(_content,"Right Key",1187,776,8,6,false,key);
        var up=Arrow(_content,"Up Key",1169,776,8,6,false,key);
        var down=Arrow(_content,"Down Key",1178,776,8,6,false,key);
        up.localRotation=Quaternion.Euler(0,0,90);
        down.localRotation=Quaternion.Euler(0,0,-90);
        Text(_content,"Navigate Key","Navigate",Css(1200),Css(746),Css(60),Css(64),_inter,Css(12),key);
    }

    private static void CleanButton(Button button, float x,float y,float width,float height)
    {
        foreach(Transform child in button.transform) child.gameObject.SetActive(false);
        Place((RectTransform)button.transform,Css(x),Css(y),Css(width),Css(height));
        button.targetGraphic.color=Color.clear;
        button.targetGraphic.raycastTarget=true;
        button.transition=Selectable.Transition.None;
    }

    private static RectTransform Arrow(Transform parent,string name,float x,float y,float width,float height,bool left,Color color)
    {
        var box=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(parent,false);
        Place(box,Css(x),Css(y),Css(width),Css(height));
        box.pivot=new Vector2(.5f,.5f);
        box.anchoredPosition+=new Vector2(Css(width*.5f),-Css(height*.5f));
        if(left) box.localScale=new Vector3(-1,1,1);
        void Stroke(string part,Vector2 from,Vector2 to)
        {
            var d=to-from;
            var line=Fill(box,part,Css(from.x),Css(from.y),Css(d.magnitude),Css(1.2f),color).rectTransform;
            line.pivot=new Vector2(0,.5f);
            line.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-d.y,d.x)*Mathf.Rad2Deg);
        }
        var tip=new Vector2(width-.7f,height*.5f);
        Stroke("Shaft",new Vector2(.5f,tip.y),tip);
        Stroke("Upper wing",tip,new Vector2(tip.x-height*.40f,tip.y-height*.32f));
        Stroke("Lower wing",tip,new Vector2(tip.x-height*.40f,tip.y+height*.32f));
        return box;
    }

    internal void Enter()
    {
        _pending=false;
        Input.readOnly=false;
        Feedback("");
        _fieldSelected=false;
        PaintField();
        StartCoroutine(Arrive());
    }

    private IEnumerator Arrive()
    {
        _fade.alpha=0;
        yield return MainMenuTween.Run(.24f,value=>
        {
            _fade.alpha=value;
            _content.anchoredPosition=Vector2.down*Css(18)*(1-value);
        });
    }

    internal void Feedback(string message,bool error=false,bool pending=false)
    {
        _pending=pending;
        Input.readOnly=pending;
        _status.text=message;
        _status.color=error?Error:Muted;
        _submitLabel.text=pending?"Joining...":"Join Lobby";
        _arrow.gameObject.SetActive(!pending);
        Refresh();
        if(error && gameObject.activeInHierarchy)
        {
            Input.Select();
            _fieldRing.color=Light;
        }
        PaintField();
    }

    private void PaintField() => _outline.color=_fieldSelected?Ice:
        _status.color== (Color)Error?Light:new Color32(134,185,231,119);

    private void ResetFeedbackOnEdit()
    {
        if (!_pending) Feedback("");
    }

    private void Refresh()
    {
        _submit.interactable=CanSubmit;
        _buttonOpacity.alpha=CanSubmit?1:.42f;
        if(!CanSubmit) PaintSubmit(0);
        Link(Input,_back,CanSubmit?_submit:_back);
        Link(_submit,Input,_back);
        Link(_back,CanSubmit?_submit:Input,Input);
    }

    private static void Link(Selectable c,Selectable up,Selectable down) =>
        c.navigation=new Navigation { mode=Navigation.Mode.Explicit,selectOnUp=up,selectOnDown=down };

    private void HighlightSubmit(bool hot)
    {
        if (_hover!=null) StopCoroutine(_hover);
        // While the page is being hidden, isActiveAndEnabled can still read true, so check the GameObject itself.
        if (!isActiveAndEnabled || !gameObject.activeInHierarchy || !CanSubmit) {PaintSubmit(0);return;}
        float start=_emphasis;
        _hover=StartCoroutine(MainMenuTween.Run(.16f,t=>PaintSubmit(Mathf.Lerp(start,hot?1:0,t))));
    }

    private void PaintSubmit(float value)
    {
        _emphasis=value;
        _buttonGlow.color=new Color(127/255f,184/255f,240/255f,.55f*value);
        _buttonFill.color=Color.Lerp(new Color32(34,70,111,133),new Color32(49,90,138,160),value);
        _buttonEdge.color=Ice;
    }

    private void OnDisable()
    {
        if (_buttonGlow!=null) PaintSubmit(0);
    }
}
