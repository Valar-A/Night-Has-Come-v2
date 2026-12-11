using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One character card (.cast-card): portrait, name, "Role revealed at game start" and a Selected / Taken badge.
// Hover and keyboard focus lift the card 6px; the selected card gets an accent ring and a navy name strip.
internal sealed class CastCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler,
    IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private RectTransform _lift;
    [SerializeField] private CanvasGroup _fade;
    [SerializeField] private RawImage _portrait;
    [SerializeField] private Image _edge, _ring, _meta, _badgeFill, _badgeEdge;
    [SerializeField] private TMP_Text _name, _badge;
    [SerializeField] private Material _takenMaterial;
    [SerializeField] private GameObject _check;

    private bool _hover, _focus, _selected, _taken;
    private float _hot;
    private Coroutine _tween;

    internal Button Button => _button;
    internal RectTransform Lift => _lift;
    internal CanvasGroup Fade => _fade;

    internal void Configure(Button button, RectTransform lift, CanvasGroup fade, RawImage portrait, Image edge, Image ring,
        Image meta, Image badgeFill, Image badgeEdge, TMP_Text name, TMP_Text badge, GameObject check, Material takenMaterial)
    {
        _button = button; _lift = lift; _fade = fade; _portrait = portrait; _edge = edge; _ring = ring;
        _takenMaterial=takenMaterial;
        _check=check;
        _meta = meta; _badgeFill = badgeFill; _badgeEdge = badgeEdge; _name = name; _badge = badge;
    }

    internal void Show(int index, string name, bool selected, bool taken)
    {
        _selected = selected;
        _taken = taken;
        _name.text = name;
        // The portrait sheet is 3 x 2; characters 0-2 use the top row, 3-5 the bottom row, then it repeats.
        _portrait.uvRect = new Rect(index % 3 / 3f, index % 6 > 2 ? 0 : .5f, 1 / 3f, .5f);
        _button.interactable = !taken;
        Paint();
    }

    public void OnPointerEnter(PointerEventData _) { _hover = true; Animate(); }
    public void OnPointerExit(PointerEventData _) { _hover = false; Animate(); }
    public void OnSelect(BaseEventData _) { _focus = true; Animate(); }
    public void OnDeselect(BaseEventData _) { _focus = false; Animate(); }
    public void OnPointerDown(PointerEventData _) { if (_button.interactable) transform.localScale = Vector3.one * .97f; }
    public void OnPointerUp(PointerEventData _) => transform.localScale = Vector3.one;

    private void Animate()
    {
        if (_tween != null) StopCoroutine(_tween);
        float target = (_hover || _focus) && !_taken ? 1 : 0;
        if (!gameObject.activeInHierarchy) { _hot = target; Paint(); return; }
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

    private void Paint()
    {
        if (_lift == null) return;
        _lift.anchoredPosition = Vector2.up * MenuKit.C(6) * _hot;
        Color rest = new Color32(117, 144, 173, 0), hover = new Color32(127, 184, 240, 170);
        _edge.color = _selected ? (Color)MenuKit.Accent : Color.Lerp(rest, hover, _hot);
        _ring.color = _selected ? (Color)MenuKit.Accent : Color.clear;
        _meta.color = _selected ? MenuKit.Primary : new Color32(8,21,34,255);
        _portrait.material=_taken?_takenMaterial:null;
        _portrait.color=_taken && _takenMaterial==null?new Color(.4f,.4f,.4f):Color.white;
        _name.color = _taken ? MenuKit.Muted : MenuKit.Ink;
        _badge.transform.parent.gameObject.SetActive(_selected || _taken);
        _badge.text = _taken ? "Taken" : "Selected";
        _badge.margin = new Vector4(_taken ? 0 : MenuKit.C(13), 0, 0, 0);
        _check.SetActive(_selected && !_taken);
        _badge.color = _taken ? MenuKit.Muted : MenuKit.AccentLight;
        _badgeFill.color = _taken ? Color.clear : (Color)MenuKit.Primary;
        _badgeEdge.color = _taken ? new Color32(159, 168, 179, 255) : Color.clear;
        var badge = (RectTransform)_badge.transform.parent;
        float width = _taken ? 60 : 88;
        badge.sizeDelta = new Vector2(MenuKit.C(width), MenuKit.C(_taken ? 29 : 30));
        badge.anchoredPosition = new Vector2(MenuKit.C(316 - 12 - width), -MenuKit.C(12));
    }
}
