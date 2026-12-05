using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Cria os materiais-base do combate em Assets/Resources/Combat. Estar em Resources garante que
/// os shaders URP (inclusive a variante com emissão) sejam incluídos no APK.
/// </summary>
public static class CombatAssets
{
    private const string Folder = "Assets/Resources/Combat";

    [InitializeOnLoadMethod]
    private static void Schedule() => EditorApplication.delayCall += Ensure;

    [MenuItem("Space Corridor/Criar materiais do combate")]
    private static void Ensure()
    {
        bool created = Create(Folder + "/FxUnlit.mat", "Universal Render Pipeline/Unlit", false);
        created |= Create(Folder + "/FxLit.mat", "Universal Render Pipeline/Lit", true);
        if (!created) return;
        AssetDatabase.SaveAssets();
        Debug.Log("[Combate] Materiais criados em " + Folder);
    }

    private static bool Create(string path, string shaderName, bool emissive)
    {
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return false;
        var shader = Shader.Find(shaderName);
        if (shader == null) return false;

        if (!AssetDatabase.IsValidFolder(Folder))
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
        }

        var material = new Material(shader);
        if (emissive)
        {
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            material.SetColor("_EmissionColor", new Color(0.4f, 0.4f, 0.4f));
        }
        AssetDatabase.CreateAsset(material, path);
        return true;
    }
}
