#if UNITY_EDITOR
#pragma warning disable CS0618
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Cria e configura o UniversalRenderPipelineAsset no projeto.
/// Isso resolve a causa raiz dos materiais rosas:
/// sem o pipeline asset, os shaders URP ficam invalidos e renderizam magenta.
/// Menu: Space Corridor > Setup URP Pipeline (Anti-Rosa Definitivo)
/// </summary>
public static class SetupURPPipeline
{
    const string SETTINGS_FOLDER = "Assets/Settings";
    const string RENDERER_PATH   = "Assets/Settings/URP_Renderer.asset";
    const string PIPELINE_PATH   = "Assets/Settings/URP_PipelineAsset.asset";

    [MenuItem("Space Corridor/Setup URP Pipeline (Anti-Rosa Definitivo)")]
    public static void Setup()
    {
        Debug.Log("[SetupURP] Configurando Universal Render Pipeline...");

        // 1. Garantir pasta Settings
        if (!AssetDatabase.IsValidFolder(SETTINGS_FOLDER))
            AssetDatabase.CreateFolder("Assets", "Settings");

        // 2. Criar o Renderer
        var renderer = LoadOrCreateRenderer();

        // 3. Criar o Pipeline Asset
        var pipelineAsset = LoadOrCreatePipelineAsset(renderer);

        // 4. Configurar GraphicsSettings (pipeline global)
        GraphicsSettings.defaultRenderPipeline = pipelineAsset;

        // 5. Configurar todos os niveis de qualidade
        int count = QualitySettings.names.Length;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < count; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipelineAsset;
        }
        QualitySettings.SetQualityLevel(current, false);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[SetupURP] URP Pipeline configurado com sucesso!");
        EditorUtility.DisplayDialog(
            "Setup URP Pipeline",
            "Universal Render Pipeline configurado!\n\n" +
            "Renderer: " + RENDERER_PATH + "\n" +
            "Pipeline: " + PIPELINE_PATH + "\n" +
            count + " niveis de qualidade configurados\n\n" +
            "Agora execute: Space Corridor > Quick Fix (Cena Ativa)\n" +
            "e pressione Play para testar.",
            "OK");
    }

    static UniversalRendererData LoadOrCreateRenderer()
    {
        var existing = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RENDERER_PATH);
        if (existing != null)
        {
            Debug.Log("[SetupURP] Renderer ja existe.");
            return existing;
        }

        var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
        renderer.name = "URP_Renderer";
        AssetDatabase.CreateAsset(renderer, RENDERER_PATH);
        EditorUtility.SetDirty(renderer);
        Debug.Log("[SetupURP] Renderer criado: " + RENDERER_PATH);
        return renderer;
    }

    static UniversalRenderPipelineAsset LoadOrCreatePipelineAsset(UniversalRendererData renderer)
    {
        var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PIPELINE_PATH);
        if (existing != null)
        {
            Debug.Log("[SetupURP] Pipeline Asset ja existe.");
            return existing;
        }

        var asset = UniversalRenderPipelineAsset.Create(renderer);
        asset.name              = "URP_PipelineAsset";
        asset.renderScale       = 1f;
        asset.shadowDistance    = 150f;
        asset.msaaSampleCount   = 4;
        asset.supportsDynamicBatching = true;

        AssetDatabase.CreateAsset(asset, PIPELINE_PATH);
        EditorUtility.SetDirty(asset);
        Debug.Log("[SetupURP] Pipeline Asset criado: " + PIPELINE_PATH);
        return asset;
    }
}
#endif
