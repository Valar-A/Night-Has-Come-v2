// Place the entire Melanie_Unity folder under Assets, then use Tools > Melanie.
#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class MelanieUnitySetup
{
    private static SetupStatus currentStatus;
    [Serializable] private class Manifest { public string model; public Entry[] materials; }
    [Serializable] private class Entry
    {
        public string name, baseMap, normalMap, metallicSmoothnessMap, maskMap;
        public float[] baseColor;
        public float metallic, roughness, normalStrength = 1;
        public bool transparent, doubleSided;
    }
    [Serializable] private class SetupStatus
    {
        public bool success;
        public string pipeline, model, error;
        public int materials, renderers, missingExpectedBaseMaps;
        public RendererMaterialStatus[] rendererMaterials;
    }
    [Serializable] private class RendererMaterialStatus
    {
        public string renderer, material, shader, baseTexture;
        public bool expectedBaseMap, validBaseMap;
    }

    [MenuItem("Tools/Melanie/Set Up Materials")]
    public static void Setup()
    {
        string root = null;
        foreach (string guid in AssetDatabase.FindAssets("MelanieUnitySetup t:MonoScript"))
        {
            string script = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileName(script) != "MelanieUnitySetup.cs") continue;
            string candidate = Path.GetDirectoryName(Path.GetDirectoryName(script)).Replace('\\', '/');
            if (File.Exists(candidate + "/Materials.json")) { root = candidate; break; }
        }
        if (root == null) throw new InvalidOperationException("Keep Materials.json alongside the Editor and Textures folders under Assets.");
        currentStatus = null;
        try { SetupAtRoot(root); }
        catch (Exception ex)
        {
            var failure = currentStatus ?? new SetupStatus { pipeline = PipelineName() };
            failure.success = false; failure.error = ex.ToString();
            File.WriteAllText(root + "/SetupStatus.json", JsonUtility.ToJson(failure, true));
            Debug.LogError("Melanie setup failed: " + ex.Message);
            throw;
        }
    }

    private static void SetupAtRoot(string root)
    {
        Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(root + "/Materials.json"));
        if (manifest == null || manifest.materials == null || string.IsNullOrEmpty(manifest.model))
            throw new InvalidDataException("Materials.json is incomplete.");
        string modelPath = TargetModel(root, manifest.model);
        ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer == null) throw new InvalidOperationException("Could not find imported FBX: " + modelPath);
        string materialFolder = root + "/Materials";
        if (!AssetDatabase.IsValidFolder(materialFolder)) AssetDatabase.CreateFolder(root, "Materials");
        var pipeline = GraphicsSettings.currentRenderPipeline;
        string pipelineName = pipeline == null ? "" : pipeline.GetType().FullName;
        bool urp = pipelineName.Contains("UniversalRenderPipeline"), hdrp = pipelineName.Contains("HDRenderPipeline");
        if (pipeline != null && !urp && !hdrp)
            throw new NotSupportedException("This setup supports Built-in, URP and HDRP render pipelines.");
        foreach (Entry e in manifest.materials)
        {
            if (string.IsNullOrEmpty(e.name)) throw new InvalidDataException("Material name is missing.");
            string shaderName = urp ? "Universal Render Pipeline/Lit" : hdrp ? "HDRP/Lit" :
                e.doubleSided ? "Melanie/Double Sided Standard" : "Standard";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException("Shader not found: " + shaderName);
            Texture2D color = Texture(root, e.baseMap, 0, e.transparent);
            Texture2D normal = Texture(root, e.normalMap, 1, false);
            Texture2D packed = Texture(root, hdrp ? e.maskMap : e.metallicSmoothnessMap, 2, false);
            string fileName = e.name;
            foreach (char c in Path.GetInvalidFileNameChars()) fileName = fileName.Replace(c, '_');
            string path = materialFolder + "/" + fileName + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool create = m == null;
            if (create) m = new Material(shader); else m.shader = shader;
            m.name = e.name;
            m.shaderKeywords = new string[0];
            Color tint = e.baseColor != null && e.baseColor.Length >= 4 ?
                new Color(e.baseColor[0], e.baseColor[1], e.baseColor[2], e.baseColor[3]) : Color.white;
            float smoothness = Mathf.Clamp01(1 - e.roughness);
            SetColor(m, "_Color", tint); SetColor(m, "_BaseColor", tint);
            SetTexture(m, "_MainTex", color); SetTexture(m, "_BaseMap", color); SetTexture(m, "_BaseColorMap", color);
            SetTexture(m, "_BumpMap", normal); SetTexture(m, "_NormalMap", normal);
            SetFloat(m, "_BumpScale", e.normalStrength); SetFloat(m, "_NormalScale", e.normalStrength);
            SetFloat(m, "_Metallic", e.metallic);
            SetFloat(m, "_Smoothness", smoothness); SetFloat(m, "_Glossiness", smoothness);
            SetFloat(m, "_GlossMapScale", 1); SetFloat(m, "_SmoothnessTextureChannel", 0);
            SetFloat(m, "_WorkflowMode", 1);
            SetTexture(m, "_MetallicGlossMap", hdrp ? null : packed);
            SetTexture(m, "_MaskMap", hdrp ? packed : null);
            if (normal != null) m.EnableKeyword(hdrp ? "_NORMALMAP_TANGENT_SPACE" : "_NORMALMAP");
            if (packed != null) m.EnableKeyword(hdrp ? "_MASKMAP" : urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
            if (urp && packed != null) SetFloat(m, "_Smoothness", 1);
            if (hdrp)
            {
                SetFloat(m, "_NormalMapSpace", 0);
                SetFloat(m, "_SmoothnessRemapMin", 0); SetFloat(m, "_SmoothnessRemapMax", 1);
                SetFloat(m, "_AORemapMin", 0); SetFloat(m, "_AORemapMax", 1);
                SetFloat(m, "_DoubleSidedEnable", e.doubleSided ? 1 : 0);
                SetFloat(m, "_DoubleSidedNormalMode", 1);
                SetVector(m, "_DoubleSidedConstants", e.doubleSided ? new Vector4(-1,-1,-1,0) : Vector4.one);
                if (e.doubleSided) m.EnableKeyword("_DOUBLESIDED_ON");
            }
            SetFloat(m, "_Cull", e.doubleSided ? 0 : 2);
            SetFloat(m, "_CullMode", e.doubleSided ? 0 : 2);
            SetFloat(m, "_CullModeForward", e.doubleSided ? 0 : 2);
            m.doubleSidedGI = e.doubleSided;
            SetTransparency(m, e.transparent, urp, hdrp);
            // HDRP's public editor API varies by package: invoke it only when present.
            if (hdrp) ValidateHDRP(m);
            if (create) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), e.name), m);
            Debug.Log("Melanie material: " + e.name + " | " + shaderName + " | transparent=" + e.transparent + " | doubleSided=" + e.doubleSided);
        }
        AssetDatabase.SaveAssets();
        importer.SaveAndReimport();
        var status = Verify(root, modelPath, manifest);
        currentStatus = status;
        File.WriteAllText(root + "/SetupStatus.json", JsonUtility.ToJson(status, true));
        SceneView.RepaintAll();
        if (!status.success) throw new InvalidOperationException("Material verification failed: " + status.missingExpectedBaseMaps + " expected base maps are absent or mismatched.");
        Debug.Log("Melanie materials created and remapped. Inspect eyes, hair edges and back faces in your scene. " +
            (hdrp ? "HDRP setup is best effort; confirm Surface Options and transparency in the material Inspector." : ""));
        Selection.activeObject = AssetDatabase.LoadMainAssetAtPath(modelPath);
    }

    private static string PipelineName()
    {
        var pipeline = GraphicsSettings.currentRenderPipeline;
        return pipeline == null ? "Built-in" : pipeline.GetType().FullName;
    }
    private static string TargetModel(string root, string fallback)
    {
        string targetFile = root + "/TargetModel.txt";
        if (!File.Exists(targetFile)) return AssetPath(root, fallback);
        string path = File.ReadAllText(targetFile).Trim().Replace('\\', '/');
        if (!path.StartsWith("Assets/", StringComparison.Ordinal) || Path.IsPathRooted(path))
            throw new InvalidDataException("TargetModel.txt must contain a project asset path starting with Assets/.");
        string project = Path.GetDirectoryName(Application.dataPath);
        string assetsRoot = Path.GetFullPath(Application.dataPath) + Path.DirectorySeparatorChar;
        string full = Path.GetFullPath(Path.Combine(project, path));
        if (!full.StartsWith(assetsRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("TargetModel.txt cannot point outside Assets.");
        if (!string.Equals(Path.GetExtension(full), ".fbx", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("TargetModel.txt must point to an FBX file.");
        // Remap this existing importer in place; never copy or recreate its asset/meta.
        return path;
    }
    private static SetupStatus Verify(string root, string modelPath, Manifest manifest)
    {
        var status = new SetupStatus { success = false, pipeline = PipelineName(), model = modelPath,
            materials = manifest.materials.Length };
        var details = new List<RendererMaterialStatus>();
        var expected = new Dictionary<string, string>(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in manifest.materials)
            if (!string.IsNullOrEmpty(entry.baseMap)) expected[entry.name] = AssetPath(root, entry.baseMap);
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        if (model == null) throw new InvalidOperationException("Cannot load imported FBX model for verification.");
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        status.renderers = renderers.Length;
        foreach (var renderer in renderers)
        foreach (var material in renderer.sharedMaterials)
        {
            string name = material == null ? "" : material.name;
            string expectedPath;
            bool expects = expected.TryGetValue(name, out expectedPath);
            Texture texture = material == null ? null : BaseTexture(material);
            string texturePath = texture == null ? "" : AssetDatabase.GetAssetPath(texture);
            bool valid = !expects || string.Equals(texturePath, expectedPath, StringComparison.Ordinal);
            if (expects) seen.Add(name);
            if (!valid) status.missingExpectedBaseMaps++;
            details.Add(new RendererMaterialStatus { renderer = renderer.name, material = name,
                shader = material == null || material.shader == null ? "" : material.shader.name,
                baseTexture = texturePath, expectedBaseMap = expects, validBaseMap = valid });
        }
        foreach (string name in expected.Keys)
            if (!seen.Contains(name)) status.missingExpectedBaseMaps++;
        status.rendererMaterials = details.ToArray();
        status.success = renderers.Length > 0 && status.missingExpectedBaseMaps == 0;
        Debug.Log("Melanie verification: renderers=" + status.renderers + ", missingExpectedBaseMaps=" + status.missingExpectedBaseMaps);
        return status;
    }
    private static Texture BaseTexture(Material material)
    {
        foreach (string key in new string[] { "_BaseColorMap", "_BaseMap", "_MainTex" })
            if (material.HasProperty(key) && material.GetTexture(key) != null) return material.GetTexture(key);
        return null;
    }

    private static void SetTransparency(Material m, bool transparent, bool urp, bool hdrp)
    {
        SetFloat(m, "_Surface", transparent ? 1 : 0);
        SetFloat(m, "_SurfaceType", transparent ? 1 : 0);
        SetFloat(m, "_Blend", 0); SetFloat(m, "_BlendMode", 0);
        SetFloat(m, "_Mode", transparent ? 2 : 0); // Standard Fade, matches alpha-blended baked eyes.
        SetFloat(m, "_AlphaClip", 0); SetFloat(m, "_AlphaCutoffEnable", 0);
        SetFloat(m, "_SrcBlend", transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
        SetFloat(m, "_DstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
        SetFloat(m, "_SrcBlendAlpha", (float)BlendMode.One);
        SetFloat(m, "_DstBlendAlpha", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
        SetFloat(m, "_AlphaSrcBlend", (float)BlendMode.One);
        SetFloat(m, "_AlphaDstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
        SetFloat(m, "_ZWrite", transparent ? 0 : 1);
        SetFloat(m, "_TransparentZWrite", 0);
        m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
        m.renderQueue = transparent ? (int)RenderQueue.Transparent : (int)RenderQueue.Geometry;
        if (transparent) m.EnableKeyword(urp || hdrp ? "_SURFACE_TYPE_TRANSPARENT" : "_ALPHABLEND_ON");
        if (hdrp && transparent) m.EnableKeyword("_BLENDMODE_ALPHA");
        if (urp)
        {
            SetFloat(m, "_BlendModePreserveSpecular", 0);
            m.SetShaderPassEnabled("ShadowCaster", !transparent);
        }
    }

    private static void ValidateHDRP(Material m)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType("UnityEngine.Rendering.HighDefinition.HDMaterial");
            if (type == null) continue;
            var method = type.GetMethod("ValidateMaterial", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
                null, new Type[] { typeof(Material) }, null);
            if (method != null) { method.Invoke(null, new object[] { m }); return; }
        }
    }
    private static string AssetPath(string root, string relative)
    {
        if (string.IsNullOrEmpty(relative) || Path.IsPathRooted(relative)) throw new InvalidDataException("Expected a package-relative asset path.");
        string fullRoot = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
        string fullPath = Path.GetFullPath(Path.Combine(root, relative));
        if (!fullPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Asset path leaves the package.");
        return (root + "/" + relative).Replace('\\', '/');
    }
    private static Texture2D Texture(string root, string relative, int kind, bool alpha)
    {
        if (string.IsNullOrEmpty(relative)) return null;
        string path = AssetPath(root, relative);
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) throw new FileNotFoundException("Texture asset not found: " + path);
        ti.textureType = kind == 1 ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = kind == 0;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = kind == 0 && alpha;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    private static void SetFloat(Material m, string key, float value) { if (m.HasProperty(key)) m.SetFloat(key, value); }
    private static void SetColor(Material m, string key, Color value) { if (m.HasProperty(key)) m.SetColor(key, value); }
    private static void SetVector(Material m, string key, Vector4 value) { if (m.HasProperty(key)) m.SetVector(key, value); }
    private static void SetTexture(Material m, string key, Texture value) { if (m.HasProperty(key)) m.SetTexture(key, value); }
}
#endif
