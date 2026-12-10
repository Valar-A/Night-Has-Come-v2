using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FigmaMenuLayout;

internal sealed class FigmaJoinMenuStyle : MonoBehaviour
{
    private const int CodeLength = 5;
    private TMP_FontAsset _codeFont;
    private TMP_Text _feedback, _joinLabel;
    private Image _joinBorder, _joinSurface, _joinFocus;
    private Button _join, _back;
    private float _joinHighlight;
    internal TMP_FontAsset CodeFont => _codeFont;
    internal TMP_InputField Input { get; private set; }
    internal FigmaMenuPageMotion Motion { get; private set; }

    internal static FigmaJoinMenuStyle Attach(RectTransform root, FigmaMainMenuStyle theme)
    {
        var style = root.gameObject.AddComponent<FigmaJoinMenuStyle>();
        style.Configure(root, theme);
        return style;
    }

    private void Configure(RectTransform root, FigmaMainMenuStyle theme)
    {
        foreach (Transform child in root)
            if (child.name == "Text" || child.name == "Silver Rule") child.gameObject.SetActive(false);

        ApplyShade(root);
        var title = Heading(root, "Join Heading", "Join Lobby");
        var panel = Fill(root, "Join Code Panel", 240, 264, 826, 336, new Color32(190, 206, 222, 155));
        AddSurfaceFill(panel, theme.CardSprite, 826, 336, PanelFill);
        panel.transform.SetSiblingIndex(1);

        var label = Text(root, "Code Field Label", "FIVE-CHARACTER LOBBY CODE", 286, 306, 734, 27, 14, theme.Inter, Muted);
        label.characterSpacing = 6f;
        label.fontStyle = FontStyles.Bold;

        Input = root.Find("Lobby code input").GetComponent<TMP_InputField>();
        ConfigureInput(theme.CardSprite);

        _feedback = root.Find("Status").GetComponent<TMP_Text>();
        Place(_feedback.rectTransform, 286, 455, 734, 35);
        Format(_feedback, "", 16, theme.Inter, Muted);

        var focus = new FigmaMenuFocus();
        _join = root.Find("Join").GetComponent<Button>();
        Place((RectTransform)_join.transform, 857, 497, 163, 56);
        _joinLabel = _join.transform.Find("Label").GetComponent<TMP_Text>();
        Place(_joinLabel.rectTransform, 0, 0, 163, 56);
        Format(_joinLabel, "Join Lobby  →", 17, theme.Inter, FigmaMainMenuStyle.Ice, TextAlignmentOptions.Center);
        _joinLabel.fontStyle = FontStyles.Bold;
        _joinBorder = (Image)_join.targetGraphic;
        _joinSurface = AddSurfaceFill(_joinBorder, theme.CardSprite, 163, 56, ActionFill);
        _joinFocus = Fill(_join.transform, "Focus Edge", 2, 5, 2, 46, Color.clear);
        FigmaMenuButtonMotion.Attach(_join, focus, highlight =>
        {
            _joinHighlight = highlight;
            PaintJoin();
        });

        _back = root.Find("Back").GetComponent<Button>();
        Footer(root, _back, theme.Inter, focus);
        Input.onValueChanged.AddListener(UpdateCode);
        UpdateCode(Input.text);
        Motion = new FigmaMenuPageMotion(root, new Transform[] { title.transform, panel.transform });
    }

    private void ConfigureInput(Sprite sprite)
    {
        Place((RectTransform)Input.transform, 286, 340, 734, 110);
        var border = (Image)Input.targetGraphic;
        AddSurfaceFill(border, sprite, 734, 110, new Color32(8, 17, 31, 255));
        border.color = Color.white;
        Input.transition = Selectable.Transition.ColorTint;
        var colors = Input.colors;
        colors.normalColor = new Color32(190, 206, 222, 175);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = Color.white;
        colors.fadeDuration = .16f;
        Input.colors = colors;

        var mono = Resources.Load<Font>("FigmaUI/JetBrainsMono-Regular");
        if (mono != null)
        {
            _codeFont = TMP_FontAsset.CreateFontAsset(mono);
            if (_codeFont != null)
            {
                _codeFont.name = "JetBrains Mono Lobby Code SDF";
                _codeFont.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789–");
            }
        }

        var code = Input.textComponent;
        var placeholder = (TMP_Text)Input.placeholder;
        var codeInk = new Color32(185, 222, 255, 255);
        FormatCodeText(code, "", codeInk);
        FormatCodeText(placeholder, "– – – – –", new Color32(127, 148, 174, 255));

        Input.contentType = TMP_InputField.ContentType.Custom;
        Input.lineType = TMP_InputField.LineType.SingleLine;
        Input.characterValidation = TMP_InputField.CharacterValidation.None;
        Input.onValidateInput = (_, _, character) => ValidateCharacter(character);
        Input.characterLimit = CodeLength;
        Input.richText = false;
        Input.restoreOriginalTextOnEscape = false;
        Input.customCaretColor = true;
        Input.caretColor = codeInk;
        Input.selectionColor = new Color32(79, 125, 177, 145);
        Input.onFocusSelectAll = false;
        Input.ForceLabelUpdate();
    }

    private void FormatCodeText(TMP_Text text, string value, Color color)
    {
        Place(text.rectTransform, 12, 0, 710, 110);
        Format(text, value, 53, _codeFont, color, TextAlignmentOptions.Center);
        text.margin = Vector4.zero;
        text.characterSpacing = 17f;
    }

    internal static char ValidateCharacter(char character)
    {
        if (character is >= 'a' and <= 'z') return (char)(character - ('a' - 'A'));
        return character is >= 'A' and <= 'Z' or >= '0' and <= '9' ? character : '\0';
    }

    internal static bool IsCompleteCode(string code)
    {
        if (code == null || code.Length != CodeLength) return false;
        foreach (char character in code)
            if (ValidateCharacter(character) != character || character == '\0') return false;
        return true;
    }

    internal void ShowFeedback(string message, bool error = false)
    {
        _feedback.text = message;
        _feedback.color = error ? ErrorInk : Muted;
    }

    private void UpdateCode(string code)
    {
        _join.interactable = IsCompleteCode(code);
        PaintJoin();
        ShowFeedback("");
        var next = _join.interactable ? _join : _back;
        Input.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = next, selectOnUp = _back };
        _join.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = _back, selectOnUp = Input };
        _back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = Input,
            selectOnUp = _join.interactable ? (Selectable)_join : Input };
    }

    private void PaintJoin()
    {
        bool enabled = _join.interactable;
        _joinBorder.color = enabled ? Color.white : new Color32(130, 151, 174, 79);
        _joinSurface.color = enabled ? ActionFill : new Color32(15, 27, 45, 210);
        _joinLabel.color = enabled ? FigmaMainMenuStyle.Ice : new Color32(120, 138, 162, 185);
        _joinFocus.color = new Color(.50f, .73f, .95f, enabled ? _joinHighlight : 0f);
    }

    private void OnDestroy()
    {
        if (_codeFont == null) return;
        foreach (var atlas in _codeFont.atlasTextures)
            if (atlas != null) Destroy(atlas);
        if (_codeFont.material != null) Destroy(_codeFont.material);
        Destroy(_codeFont);
    }
}
