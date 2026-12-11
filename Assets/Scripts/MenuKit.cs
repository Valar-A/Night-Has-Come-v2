using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shared building blocks for the HTML-prototype screens (Create, Browse, Character Selection).
// All sizes are CSS px from the 1440x810 prototype; C() converts them to the 1920x1080 canvas.
internal static class MenuKit
{
    internal static readonly Color32 Ink = new(233, 244, 255, 255);
    internal static readonly Color32 Muted = new(173, 190, 208, 255);
    internal static readonly Color32 Blue = new(162, 189, 217, 255);
    internal static readonly Color32 Accent = new(127, 184, 240, 255);
    internal static readonly Color32 AccentLight = new(185, 222, 255, 255);
    internal static readonly Color32 Primary = new(20, 40, 74, 255);
    internal static readonly Color32 Line = new(133, 173, 216, 64);
    internal static readonly Color32 DangerText = new(242, 168, 172, 255);

    internal const string Glyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;'!?/·•-–—+−×()%#@&→←↑↓↻✓…";

    internal static float C(float css) => FigmaMainMenu.Css(css);

    internal static TMP_FontAsset Serif => FigmaMainMenu.MakeFont("CormorantGaramond", Glyphs);
    internal static TMP_FontAsset Inter => FigmaMainMenu.MakeFont("InterMenu", Glyphs);
    internal static TMP_FontAsset Mono => FigmaMainMenu.MakeFont("JetBrainsMono-Regular", Glyphs);

    private static Sprite _border, _plate;
    private static Material _title;

    // 1px border drawn as a 9-sliced 8x8 sprite.
    internal static Sprite BorderSprite
    {
        get
        {
            if (_border != null) return _border;
            var texture = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "Menu Kit Border" };
            var pixels = new Color32[64];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    pixels[y * 8 + x] = new Color32(255, 255, 255, (byte)(x == 0 || y == 0 || x == 7 || y == 7 ? 255 : 0));
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            _border = Sprite.Create(texture, new Rect(0, 0, 8, 8), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 2, false);
            _border.name = "Menu Kit Border";
            return _border;
        }
    }

    // .plate background: linear-gradient(145deg, #29466d25, transparent 62%) over #0d1829f5.
    internal static Sprite PlateSprite
    {
        get
        {
            if (_plate != null) return _plate;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Menu Kit Plate" };
            Color baseColor = new Color32(13, 24, 41, 245), tint = new Color32(41, 70, 109, 255);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float stop = Mathf.Clamp01((x * .57f + (size - 1 - y) * .43f) / (size * .62f));
                    float mix = (37f / 255f) * (1 - stop);
                    var color = Color.Lerp(baseColor, tint, mix);
                    color.a = baseColor.a;
                    texture.SetPixel(x, y, color);
                }
            texture.Apply(false, false);
            _plate = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
            _plate.name = "Menu Kit Plate";
            return _plate;
        }
    }

    private static Sprite _dot;

    // Small anti-aliased circle for status dots.
    internal static Sprite DotSprite
    {
        get
        {
            if (_dot != null) return _dot;
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Menu Kit Dot" };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), Vector2.one * size / 2f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(size / 2f - d)));
                }
            texture.Apply(false, false);
            _dot = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
            _dot.name = "Menu Kit Dot";
            return _dot;
        }
    }

    internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        FigmaMainMenu.Place(rect, C(x), C(y), C(w), C(h));
        return rect;
    }

    internal static void Stretch(RectTransform rect, float inset = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = new Vector2(-C(inset), -C(inset));
        rect.offsetMax = new Vector2(C(inset), C(inset));
    }

    internal static Image Fill(Transform parent, string name, float x, float y, float w, float h, Color color) =>
        FigmaMainMenu.Fill(parent, name, C(x), C(y), C(w), C(h), color);

    internal static Image Border(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var image = Fill(parent, name, x, y, w, h, color);
        image.sprite = BorderSprite;
        image.type = Image.Type.Sliced;
        return image;
    }

    // A full-size child that follows its parent's size.
    internal static Image Layer(Transform parent, string name, Color color, bool border = false, float inset = 0)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        Stretch(image.rectTransform, inset);
        image.color = color;
        image.raycastTarget = false;
        if (border)
        {
            image.sprite = BorderSprite;
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    internal static TMP_Text Text(Transform parent, string name, string content, float x, float y, float w, float h,
        TMP_FontAsset font, float size, Color color, FontWeight weight = FontWeight.Regular)
    {
        var text = FigmaMainMenu.Text(parent, name, content, C(x), C(y), C(w), C(h), font, C(size), color);
        text.fontWeight = weight;
        return text;
    }

    // h1: Cormorant 64px, letter-spacing -.025em, placed like the Lobby and Join headings.
    internal static TMP_Text Title(Transform parent, string content)
    {
        var title = Text(parent, "Heading", content, 180, 164.6f - .924f * 64, 1080, 80, Serif, 64, Ink);
        title.alignment = TextAlignmentOptions.TopLeft;
        title.characterSpacing = -2.5f;
        if (_title == null)
        {
            _title = new Material(title.fontSharedMaterial) { name = "Menu Kit Title (Dilate)" };
            _title.SetFloat(ShaderUtilities.ID_FaceDilate, .14f);
        }
        title.fontSharedMaterial = _title;
        return title;
    }

    // .plate: shadow 0 6px #060a0e, panel fill, 1px border with a brighter top edge. Children stretch with the plate.
    internal static RectTransform Plate(Transform parent, string name, float x, float y, float w, float h, bool flat)
    {
        var plate = Box(parent, name, x, y, w, h);
        Atmosphere(plate, -38, -46, w + 76, h + 92);
        return plate;
    }

    internal static Image Atmosphere(Transform parent,float x,float y,float w,float h)
    {
        if (_vignette == null)
        {
            const int size=64;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false) { name="Atmospheric Vignette",wrapMode=TextureWrapMode.Clamp };
            for(int row=0;row<size;row++) for(int column=0;column<size;column++)
            {
                float a=column/63f,b=row/63f;
                float feather=Mathf.Clamp01(Mathf.Min(Mathf.Min(a,1-a)*9,Mathf.Min(b,1-b)*5));
                float radial=Mathf.Clamp01(1-Vector2.Distance(new Vector2(a,b),new Vector2(.40f,.54f))*1.37f);
                tex.SetPixel(column,row,new Color(.025f,.060f,.105f,feather*radial*.72f));
            }
            tex.Apply();
            _vignette=Sprite.Create(tex,new Rect(0,0,size,size),Vector2.one*.5f);
            _vignette.name=tex.name;
        }
        var image=Fill(parent,"Feathered Vignette",x,y,w,h,Color.white);
        image.sprite=_vignette;
        return image;
    }

    private static Sprite _vignette;
    private static Sprite _wash;
    internal static Sprite Wash
    {
        get
        {
            if (_wash != null) return _wash;
            var tex=new Texture2D(1,32,TextureFormat.RGBA32,false) { name="Atmospheric Control Wash",wrapMode=TextureWrapMode.Clamp };
            for(int i=0;i<32;i++) tex.SetPixel(0,i,new Color(1,1,1,1-i/31f));
            tex.Apply();
            _wash=Sprite.Create(tex,new Rect(0,0,1,32),Vector2.one*.5f);
            _wash.name=tex.name;
            return _wash;
        }
    }

    internal enum Style { Secondary, Choice, Primary, Icon, Paging }

    // .button / .choice / .icon-button / .button.primary, each driven by a MenuControl for hover, press and state.
    internal static MenuControl Button(Transform parent, string name, string label, float x, float y, float w, float h,
        Style style, float fontSize = 13)
    {
        var root = Box(parent, name, x, y, w, h);
        var hit = root.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var button = root.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;
        var glow = Layer(root, "Focus Glow", Color.clear, true, 4);
        var fill = Layer(root, "Fill", Color.white);
        var edge = Layer(root, "Border", Color.white, true);
        var text = Text(root, "Label", label, 0, 0, w, h, Inter, fontSize, Ink,
            style == Style.Icon || style == Style.Paging ? FontWeight.Medium : FontWeight.SemiBold);
        Stretch(text.rectTransform);
        text.alignment = TextAlignmentOptions.Center;
        var control = root.gameObject.AddComponent<MenuControl>();
        control.Configure(button, fill, edge, glow, text, style);
        return control;
    }

    // Footer rule, "← Back" and the key hints, as on Lobby and Join.
    internal static MenuControl Footer(Transform parent, string backLabel = "Back")
    {
        Fill(parent, "Footer Rule", 180, 746, 1080, 1, new Color32(133, 173, 216, 34));
        var back = Box(parent, "Back", 180, 758, 90, 40);
        var hit = back.gameObject.AddComponent<Image>();
        hit.color = Color.clear;
        var button = back.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = hit;
        button.transition = Selectable.Transition.None;
        var arrow = Text(back, "Back Arrow", "←", 4, 0, 20, 40, Inter, 17, AccentLight);
        var label = Text(back, "Back Label", backLabel, 31, 0, 70, 40, Inter, 13, Muted, FontWeight.SemiBold);
        var control = back.gameObject.AddComponent<MenuControl>();
        control.ConfigureQuiet(button, label, arrow);
        Color key = new Color32(233, 244, 255, 173);
        var keys = Text(parent, "Key Hints",
            "<b>ESC / B</b>  Back<space=18px><b>ENTER</b>  Select<space=18px><b>←↑↓→</b>  Navigate",
            760, 746, 500, 64, Inter, 12, key);
        keys.alignment = TextAlignmentOptions.MidlineRight;
        return control;
    }

    internal static void Link(Selectable c, Selectable left, Selectable right, Selectable up, Selectable down) =>
        c.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right, selectOnUp = up, selectOnDown = down
        };

    // Shared "arrive" animation (opacity + 18px rise, 240ms).
    internal static System.Collections.IEnumerator Arrive(CanvasGroup fade, RectTransform content)
    {
        fade.alpha = 0;
        yield return MainMenuTween.Run(.24f, value =>
        {
            fade.alpha = value;
            content.anchoredPosition = Vector2.down * C(18) * (1 - value);
        });
    }

    // Hides the old placeholder children of a page and adds a full-screen content root.
    internal static RectTransform Content(RectTransform page, string name, Func<Transform, bool> keep)
    {
        foreach (Transform child in page)
            if (!keep(child)) child.gameObject.SetActive(false);
        var content = FigmaMenu.Rect(page, name, 0, 0, 1920, 1080);
        content.SetAsFirstSibling();
        content.gameObject.AddComponent<CanvasGroup>();
        return content;
    }
}
