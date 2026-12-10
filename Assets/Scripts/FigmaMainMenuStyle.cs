using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class FigmaMainMenuStyle : MonoBehaviour
{
    internal static readonly Color32 Ink = new(233, 244, 255, 255);
    internal static readonly Color32 Ice = new(127, 184, 240, 255);
    internal static readonly Color32 Navy = new(20, 40, 74, 232);
    private static readonly string[] Actions = { "Play", "Game Options", "Exit" };

    private CanvasGroup _titleGroup;
    private Texture2D _buttonTexture;
    private Material _titleMaterial;
    internal FigmaMenuPageMotion Motion { get; private set; }
    internal TMP_FontAsset Inter { get; private set; }
    internal Sprite CardSprite { get; private set; }

    internal static FigmaMainMenuStyle Attach(RectTransform root)
    {
        var style = root.gameObject.AddComponent<FigmaMainMenuStyle>();
        style.Configure(root);
        return style;
    }

    private void Configure(RectTransform root)
    {
        var title = root.Find("Game Title").GetComponent<TMP_Text>();
        title.color = Ink;
        SetTitleGlow(title);
        var rule = root.Find("Title Rule").GetComponent<Image>();
        rule.color = new Color32(127, 184, 240, 105);
        _titleGroup = FigmaMenuPageMotion.Group(title.transform);

        var interSource = Resources.Load<Font>("FigmaUI/InterMenu");
        if (interSource != null)
        {
            Inter = TMP_FontAsset.CreateFontAsset(interSource);
            if (Inter != null)
            {
                Inter.name = "Inter Menu SDF";
                Inter.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 +←↑↓›/");
                root.Find("Status").GetComponent<TMP_Text>().font = Inter;
            }
        }

        CardSprite = CreateCardSprite();
        var focus = new FigmaMenuFocus();
        var buttons = new Button[Actions.Length];
        var stagger = new Transform[Actions.Length + 2];
        stagger[0] = title.transform;
        stagger[1] = rule.transform;
        for (int i = 0; i < Actions.Length; i++)
        {
            var button = root.Find(Actions[i]).GetComponent<Button>();
            buttons[i] = button;
            stagger[i + 2] = button.transform;
            var label = button.transform.Find("Label").GetComponent<TMP_Text>();
            if (Inter != null) label.font = Inter;
            label.fontSize = 34;
            label.characterSpacing = 7;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            StyleTextAction(button, label, focus, Actions[i] == "Exit");
        }

        FigmaMenuFocus.ConnectVertical(buttons);
        Motion = new FigmaMenuPageMotion(root, stagger);
    }

    internal static void StyleTextAction(Button button, TMP_Text label, FigmaMenuFocus focus, bool danger = false)
    {
        var background = (Image)button.targetGraphic;
        background.sprite = null;
        background.type = Image.Type.Simple;
        Color rest = danger ? new Color32(242, 168, 172, 255) : new Color32(197, 216, 233, 255);
        Color active = danger ? new Color32(255, 212, 214, 255) : Ink;
        Vector2 labelRest = label.rectTransform.anchoredPosition;

        var marker = new GameObject("Focus Marker", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        marker.rectTransform.SetParent(button.transform, false);
        marker.rectTransform.anchorMin = marker.rectTransform.anchorMax = new Vector2(0f, .5f);
        marker.rectTransform.pivot = new Vector2(1f, .5f);
        marker.rectTransform.anchoredPosition = new Vector2(-10f, 0f);
        marker.raycastTarget = false;

        FigmaMenuButtonMotion.Attach(button, focus, highlight =>
        {
            background.color = new Color(Navy.r / 255f, Navy.g / 255f, Navy.b / 255f, .30f * highlight);
            label.color = Color.Lerp(rest, active, highlight);
            label.rectTransform.anchoredPosition = labelRest + Vector2.right * (6f * highlight);
            marker.rectTransform.sizeDelta = new Vector2(24f * highlight, 1.5f);
            marker.color = new Color(active.r, active.g, active.b, highlight);
        });
    }

    private void SetTitleGlow(TMP_Text title)
    {
        if (title.fontSharedMaterial == null || !title.fontSharedMaterial.HasProperty("_GlowColor")) return;

        _titleMaterial = new Material(title.fontSharedMaterial);
        _titleMaterial.EnableKeyword("GLOW_ON");
        _titleMaterial.SetColor("_GlowColor", new Color32(127, 184, 240, 75));
        _titleMaterial.SetFloat("_GlowOuter", .16f);
        _titleMaterial.SetFloat("_GlowPower", .75f);
        title.fontSharedMaterial = _titleMaterial;
    }

    private Sprite CreateCardSprite()
    {
        const int size = 12;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int horizontalInset = Mathf.Min(x, size - 1 - x);
                int verticalInset = Mathf.Min(y, size - 1 - y);
                pixels[y * size + x] = horizontalInset + verticalInset == 0
                    ? new Color32(0, 0, 0, 0)
                    : Mathf.Min(horizontalInset, verticalInset) == 0 ? Ice : Navy;
            }
        }

        _buttonTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Lobby Navy Glass",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        _buttonTexture.SetPixels32(pixels);
        _buttonTexture.Apply(false, true);
        return Sprite.Create(_buttonTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(3, 3, 3, 3), false);
    }

    private void Update()
    {
        if (Motion != null && Motion.IsInteractive)
            _titleGroup.alpha = .925f + .075f * Mathf.Cos(Time.unscaledTime * (2f * Mathf.PI / 5f));
    }

    private void OnDestroy()
    {
        if (_titleMaterial != null) Destroy(_titleMaterial);
        if (CardSprite != null) Destroy(CardSprite);
        if (_buttonTexture != null) Destroy(_buttonTexture);
        if (Inter == null) return;
        foreach (var texture in Inter.atlasTextures)
            if (texture != null) Destroy(texture);
        if (Inter.material != null) Destroy(Inter.material);
        Destroy(Inter);
    }
}

internal sealed class FigmaMenuPageMotion
{
    private readonly RectTransform _root;
    private readonly CanvasGroup _page;
    private readonly CanvasGroup[] _stagger;
    private readonly Vector2 _restPosition;
    internal bool IsInteractive => _page.interactable;

    internal FigmaMenuPageMotion(RectTransform root, Transform[] stagger)
    {
        _root = root;
        _restPosition = root.anchoredPosition;
        _page = Group(root);
        _stagger = Array.ConvertAll(stagger, Group);
    }

    internal void PrepareEntrance()
    {
        SetInput(false);
        _page.alpha = 0f;
        _root.anchoredPosition = _restPosition + Vector2.down * 18f;
        foreach (var child in _stagger) child.alpha = 0f;
    }

    internal IEnumerator Enter()
    {
        const float duration = .24f;
        const float stagger = .045f;
        float total = duration + stagger * (_stagger.Length - 1);
        yield return FigmaMenuTween.Run(total, progress =>
        {
            float elapsed = progress * total;
            float pageProgress = FigmaMenuTween.Ease(elapsed / duration);
            _page.alpha = pageProgress;
            _root.anchoredPosition = _restPosition + Vector2.down * (18f * (1f - pageProgress));
            for (int i = 0; i < _stagger.Length; i++)
                _stagger[i].alpha = FigmaMenuTween.Ease((elapsed - i * stagger) / duration);
        });
        SetInput(true);
    }

    internal IEnumerator Exit()
    {
        SetInput(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        yield return FigmaMenuTween.Run(.16f, progress =>
        {
            float eased = FigmaMenuTween.Ease(progress);
            _page.alpha = 1f - eased;
            _root.anchoredPosition = _restPosition + Vector2.up * (12f * eased);
        });
    }

    private void SetInput(bool enabled)
    {
        _page.interactable = enabled;
        _page.blocksRaycasts = enabled;
    }

    internal static CanvasGroup Group(Transform member)
    {
        var existing = member.GetComponent<CanvasGroup>();
        return existing != null ? existing : member.gameObject.AddComponent<CanvasGroup>();
    }
}

internal sealed class FigmaMenuFocus
{
    private FigmaMenuButtonMotion _visible, _pointer;
    private bool _navigation;

    internal void PointAt(FigmaMenuButtonMotion button, PointerEventData data)
    {
        _navigation = false;
        _pointer = button;
        var events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject != button.gameObject)
            events.SetSelectedGameObject(button.gameObject, data);
        Highlight(button);
    }

    internal void PointerLeft(FigmaMenuButtonMotion button)
    {
        if (_pointer != button) return;
        _pointer = null;
        if (!_navigation) Highlight(null);
    }

    internal void NavigateTo(FigmaMenuButtonMotion button)
    {
        _navigation = true;
        Highlight(button);
    }

    internal void Deselected(FigmaMenuButtonMotion button)
    {
        if (_navigation && _visible == button) Highlight(null);
    }

    internal void Forget(FigmaMenuButtonMotion button)
    {
        if (_pointer == button) _pointer = null;
        if (_visible == button) _visible = null;
    }

    private void Highlight(FigmaMenuButtonMotion button)
    {
        if (button != null && _visible != button)
        {
            // End the previous fade before the new target starts, even across pointer-exit/enter events.
            if (_visible != null) _visible.RestImmediately();
            _visible = button;
        }
        if (_visible != null) _visible.SetHighlighted(button != null);
    }

    internal static void ConnectVertical(Button[] buttons)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length],
                selectOnDown = buttons[(i + 1) % buttons.Length]
            };
        }
    }
}

internal sealed class FigmaMenuButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, IMoveHandler, ISubmitHandler
{
    private Button _button;
    private FigmaMenuFocus _focus;
    private Action<float> _visual;
    private Vector3 _restScale;
    private Coroutine _fade, _press, _submit;
    private bool _highlighted;
    private float _strength, _scale = 1f;

    internal static void Attach(Button button, FigmaMenuFocus focus, Action<float> visual)
    {
        button.transition = Selectable.Transition.None;
        button.targetGraphic.raycastTarget = true;
        var effect = button.gameObject.AddComponent<FigmaMenuButtonMotion>();
        effect._button = button;
        effect._focus = focus;
        effect._visual = visual;
        effect._restScale = button.transform.localScale;
        effect.RestImmediately();
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (_button.IsInteractable()) _focus.PointAt(this, data);
    }

    public void OnPointerMove(PointerEventData data)
    {
        if (data.delta.sqrMagnitude > 0f) OnPointerEnter(data);
    }

    public void OnPointerExit(PointerEventData data) => _focus.PointerLeft(this);
    public void OnSelect(BaseEventData data)
    {
        // Auto-selection and pointer selection are for routing input only.
        if (data is AxisEventData) _focus.NavigateTo(this);
    }
    public void OnDeselect(BaseEventData data) => _focus.Deselected(this);

    public void OnMove(AxisEventData data)
    {
        var events = EventSystem.current;
        var selected = events != null ? events.currentSelectedGameObject : null;
        if (selected != null && selected.TryGetComponent<FigmaMenuButtonMotion>(out var motion))
            _focus.NavigateTo(motion);
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || !_button.IsInteractable()) return;
        _focus.PointAt(this, data);
        AnimatePress(true);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) AnimatePress(false);
    }

    public void OnSubmit(BaseEventData data)
    {
        if (!_button.interactable) return;
        _focus.NavigateTo(this);
        if (_submit != null) StopCoroutine(_submit);
        _submit = StartCoroutine(SubmitPulse());
    }

    private IEnumerator SubmitPulse()
    {
        AnimatePress(true);
        yield return new WaitForSecondsRealtime(.09f);
        AnimatePress(false);
        _submit = null;
    }

    private void AnimatePress(bool pressed)
    {
        if (_press != null) StopCoroutine(_press);
        float start = _scale;
        float end = pressed ? .97f : 1f;
        _press = StartCoroutine(FigmaMenuTween.Run(pressed ? .09f : .16f, progress =>
        {
            _scale = Mathf.Lerp(start, end, FigmaMenuTween.Ease(progress));
            transform.localScale = _restScale * _scale;
        }));
    }

    internal void SetHighlighted(bool highlighted)
    {
        if (_highlighted == highlighted) return;
        _highlighted = highlighted;
        if (_fade != null) StopCoroutine(_fade);
        float start = _strength;
        float end = highlighted ? 1f : 0f;
        _fade = StartCoroutine(FigmaMenuTween.Run(.16f, progress =>
        {
            _strength = Mathf.Lerp(start, end, FigmaMenuTween.Ease(progress));
            _visual(_strength);
        }));
    }

    internal void RestImmediately()
    {
        if (_fade != null) StopCoroutine(_fade);
        _fade = null;
        _highlighted = false;
        _strength = 0f;
        _visual?.Invoke(0f);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        _press = _submit = null;
        _scale = 1f;
        transform.localScale = _restScale;
        _focus?.Forget(this);
        RestImmediately();
    }
}

internal static class FigmaMenuTween
{
    internal static float Ease(float value)
    {
        float inverse = 1f - Mathf.Clamp01(value);
        return 1f - inverse * inverse * inverse;
    }

    internal static IEnumerator Run(float duration, Action<float> update)
    {
        float elapsed = 0f;
        update(0f);
        while (elapsed < duration)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            update(Mathf.Clamp01(elapsed / duration));
        }
    }
}
