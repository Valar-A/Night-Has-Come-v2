using UnityEngine;
using UnityEngine.UI;

// Connects CharacterSelectionUIManager to the Character Selection panel baked under ConnectScene's
// main Canvas (Canvas/Figma Character Selection, made by Night Has Come > Build Menu Hierarchy).
// Nothing is built at runtime: the panel must already be in the scene.
internal sealed class FigmaCharacterCards
{
    private readonly FigmaCharacterSelect _view;

    internal FigmaCharacterCards(Button[] original, GameObject[] taken)
    {
        _view = Object.FindFirstObjectByType<FigmaCharacterSelect>(FindObjectsInactive.Include);
        if (_view == null)
        {
            Debug.LogError("[FigmaCharacterCards] Canvas/Figma Character Selection is missing from ConnectScene. Run Night Has Come > Build Menu Hierarchy.");
            return;
        }
        _view.Init(original, taken);
        _view.SetVisible(true);
    }

    internal void SetVisible(bool visible) { if (_view != null) _view.SetVisible(visible); }

    internal void Dispose() { }
}
