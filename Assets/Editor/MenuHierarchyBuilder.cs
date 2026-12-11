using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Bakes the HTML-prototype menu screens (Main Menu, Enter the Lobby, Join Lobby) into the open scene.
//
// Each screen script has a Build step that creates its GameObjects and stores the references in
// [SerializeField] fields. This tool runs those Build steps once in the Editor, saves the generated
// fonts, textures, sprites and materials as assets under Assets/UI/Menu/Generated, and saves the scene.
// After that the screens are ordinary scene objects: visible in the Hierarchy and editable in the Inspector.
// At runtime the screen scripts only wire listeners and animate (see their Init methods).
internal static class MenuHierarchyBuilder
{
    private const string Folder = "Assets/UI/Menu/Generated";

    [MenuItem("Night Has Come/Build Menu Hierarchy")]
    private static void BuildMenuHierarchy()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Menu Builder] Leave Play mode first.");
            return;
        }
        SeedFonts();
        var built = new List<string>();
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var assetRoots = new List<GameObject>();

        var menuRoot = System.Array.Find(roots, r => r.GetComponentInChildren<FigmaMenu>(true) != null);
        var menu = menuRoot != null ? menuRoot.GetComponentInChildren<FigmaMenu>(true) : null;
        if (menu != null)
        {
            assetRoots.Add(menu.gameObject);
            var frame = (RectTransform)menu.transform.Find("Design Frame");
            var main = (RectTransform)frame.Find("Main");
            if (main.GetComponent<FigmaMainMenu>() == null) { FigmaMainMenu.Build(main, menu.gameObject); built.Add("Main"); }
            var lobby = (RectTransform)frame.Find("Lobby");
            if (lobby.GetComponent<FigmaLobbyMenu>() == null) { FigmaLobbyMenu.Build(lobby); built.Add("Lobby"); }
            var join = (RectTransform)frame.Find("Join");
            if (join.GetComponent<FigmaJoinLobby>() == null) { FigmaJoinLobby.Build(join); built.Add("Join"); }
            var create = (RectTransform)frame.Find("Create");
            if (create.GetComponent<FigmaCreateLobby>() == null) { FigmaCreateLobby.Build(create); built.Add("Create"); }
            var browse = (RectTransform)frame.Find("Browse");
            if (browse.GetComponent<FigmaBrowseLobbies>() == null) { FigmaBrowseLobbies.Build(browse); built.Add("Browse"); }
        }
        // Character Selection and Waiting Room are panels under the main Canvas, next to Figma Game Menu.
        var lobbyCanvas = System.Array.Find(roots, r => r.name == "Canvas"
            && r.GetComponentInChildren<CharacterSelectionUIManager>(true) != null);
        if (lobbyCanvas != null)
        {
            if (lobbyCanvas.GetComponentInChildren<FigmaCharacterSelect>(true) == null)
            {
                var character = FigmaCharacterSelect.Build(lobbyCanvas.transform);
                assetRoots.Add(character.gameObject);
                built.Add("Character Selection");
            }
            if (lobbyCanvas.GetComponentInChildren<FigmaWaitingRoom>(true) == null)
            {
                var waiting = FigmaWaitingRoom.Build(lobbyCanvas.transform);
                assetRoots.Add(waiting.gameObject);
                built.Add("Waiting Room");
            }
        }
        if (menu == null && lobbyCanvas == null)
        {
            Debug.LogError("[Menu Builder] Open ConnectScene first.");
            return;
        }

        if (built.Count == 0)
        {
            Debug.LogWarning("[Menu Builder] Every screen is already built in this scene.");
            return;
        }

        int saved = 0;
        foreach (var root in assetRoots) saved += SaveGeneratedAssets(root);
        foreach (var font in Fonts()) EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[Menu Builder] Built {string.Join(", ", built)} into '{scene.name}' and saved {saved} new assets to {Folder}.");
    }

    private static IEnumerable<TMP_FontAsset> Fonts()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) yield break;
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { Folder }))
            yield return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
    }

    // Fonts saved by an earlier run are reused (and extended with new glyphs) instead of duplicated.
    private static void SeedFonts()
    {
        foreach (var font in Fonts())
            if (font != null && font.name.EndsWith(" SDF"))
                FigmaMainMenu.UseFont(font.name.Substring(0, font.name.Length - 4), font);
    }

    // Finds every font, texture, sprite and material the new objects reference that exists only in memory,
    // and writes it to disk so the scene can reference it after reload.
    private static int SaveGeneratedAssets(GameObject root)
    {
        var fonts = new List<TMP_FontAsset>();
        var sprites = new List<Sprite>();
        var textures = new List<Texture2D>();
        var materials = new List<Material>();
        var seen = new HashSet<Object>();
        foreach (var component in root.GetComponentsInChildren<Component>(true))
        {
            if (component == null) continue;
            var property = new SerializedObject(component).GetIterator();
            while (property.Next(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                var value = property.objectReferenceValue;
                if (value == null || EditorUtility.IsPersistent(value) || !seen.Add(value)) continue;
                switch (value)
                {
                    case TMP_FontAsset font: fonts.Add(font); break;
                    case Sprite sprite: sprites.Add(sprite); break;
                    case Texture2D texture: textures.Add(texture); break;
                    case Material material: materials.Add(material); break;
                }
            }
        }

        Directory.CreateDirectory(Folder);
        int count = 0;
        // Fonts first: their atlas textures are referenced by the text materials saved below.
        foreach (var font in fonts)
        {
            AssetDatabase.CreateAsset(font, UniquePath(font.name, "asset"));
            foreach (var atlas in font.atlasTextures)
                if (atlas != null && !EditorUtility.IsPersistent(atlas))
                {
                    atlas.name = font.name + " Atlas";
                    AssetDatabase.AddObjectToAsset(atlas, font);
                }
            if (font.material != null && !EditorUtility.IsPersistent(font.material))
            {
                font.material.name = font.name + " Material";
                AssetDatabase.AddObjectToAsset(font.material, font);
            }
            count++;
        }
        foreach (var sprite in sprites)
        {
            var texture = sprite.texture;
            if (!EditorUtility.IsPersistent(texture))
            {
                AssetDatabase.CreateAsset(texture, UniquePath(sprite.name, "asset"));
                count++;
            }
            AssetDatabase.AddObjectToAsset(sprite, texture);
        }
        foreach (var texture in textures)
            if (!EditorUtility.IsPersistent(texture))
            {
                AssetDatabase.CreateAsset(texture, UniquePath(texture.name, "asset"));
                count++;
            }
        foreach (var material in materials)
            if (!EditorUtility.IsPersistent(material))
            {
                AssetDatabase.CreateAsset(material, UniquePath(material.name, "mat"));
                count++;
            }
        AssetDatabase.SaveAssets();
        return count;
    }

    private static string UniquePath(string name, string extension)
    {
        string clean = string.Join("_", (string.IsNullOrEmpty(name) ? "Menu Asset" : name).Split(Path.GetInvalidFileNameChars()));
        return AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{clean}.{extension}");
    }
}
