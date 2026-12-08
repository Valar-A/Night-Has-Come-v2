#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class MelanieAutoSetup
{
    static MelanieAutoSetup() { EditorApplication.delayCall += Run; }
    private static void Run()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += Run;
            return;
        }
        foreach (string guid in AssetDatabase.FindAssets("MelanieUnitySetup t:MonoScript"))
        {
            string script = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileName(script) != "MelanieUnitySetup.cs") continue;
            string root = Path.GetDirectoryName(Path.GetDirectoryName(script)).Replace('\\', '/');
            string requestPath = root + "/RunSetup.request.txt";
            if (!File.Exists(requestPath)) continue;
            string request = File.ReadAllText(requestPath).Trim();
            string attempt = root + "/RunSetup.attempt.txt";
            if (File.Exists(attempt) && File.ReadAllText(attempt).Trim() == request) return;
            File.WriteAllText(attempt, request);
            try { MelanieUnitySetup.Setup(); }
            catch (Exception ex)
            {
                File.WriteAllText(root + "/SetupError.txt", ex.ToString());
                Debug.LogException(ex);
            }
            return;
        }
    }
}
#endif
