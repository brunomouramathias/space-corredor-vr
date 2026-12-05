#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class HDRIConfigurator
{
    private const string HDRI_PATH = "Assets/Materials/NightSkyHDRI008_4K_HDR.exr";
    private const string MAT_PATH  = "Assets/Materials/SkyboxMat.mat";
    private const string SCENE_PATH = "Assets/Scenes/SpaceCorridorScene.unity";

    [MenuItem("Space Corridor/🌌 Configure NightSky HDRI as Cubemap")]
    public static void ConfigureHDRI()
    {
        Debug.Log("[HDRIConfigurator] === INICIANDO CONFIGURAÇÃO COMPLETA DO SKYBOX HDRI ===");

        // 1. Configurar TextureImporter do HDRI EXR como Cubemap
        TextureImporter importer = AssetImporter.GetAtPath(HDRI_PATH) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError("[HDRIConfigurator] Importer não encontrado para " + HDRI_PATH);
            return;
        }

        importer.textureShape = TextureImporterShape.TextureCube;
        importer.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
        importer.maxTextureSize = 4096;
        importer.sRGBTexture = false;
        importer.mipmapEnabled = true;

        importer.SaveAndReimport();
        AssetDatabase.Refresh();

        var cubemap = AssetDatabase.LoadAssetAtPath<Cubemap>(HDRI_PATH);
        if (cubemap == null)
        {
            Debug.LogError("[HDRIConfigurator] Falha ao carregar cubemap de " + HDRI_PATH);
            return;
        }
        Debug.Log($"[HDRIConfigurator] 1. Cubemap importado com sucesso: {cubemap.name} ({cubemap.width}x{cubemap.height})");

        // 2. Configurar o Material SkyboxMat
        var shader = Shader.Find("SpaceCorridor/SpaceSkybox");
        if (shader == null)
        {
            Debug.LogError("[HDRIConfigurator] Shader SpaceCorridor/SpaceSkybox não encontrado!");
            return;
        }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT_PATH);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MAT_PATH);
            Debug.Log("[HDRIConfigurator] Material SkyboxMat criado.");
        }
        else
        {
            mat.shader = shader;
        }

        mat.SetTexture("_Tex", cubemap);
        mat.SetFloat("_Exposure", 1.0f);
        mat.SetColor("_SkyTint", Color.white);
        mat.SetFloat("_Rotation", 0.0f);
        mat.SetFloat("_OrientationSpeed", 1.2f);
        mat.SetVector("_OrientationAxis", new Vector4(0f, 1f, 0f, 0f));
        mat.SetFloat("_DistortionIntensity", 0.06f);
        mat.SetFloat("_DistortionSpeed", 0.35f);
        mat.SetFloat("_DistortionScale", 2.5f);

        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        Debug.Log("[HDRIConfigurator] 2. Material SkyboxMat atualizado com o Cubemap HDRI e parâmetros de distorção/rotação.");

        // 3. Configurar a Cena e o GameManager
        var scene = EditorSceneManager.OpenScene(SCENE_PATH, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[HDRIConfigurator] Não foi possível abrir a cena " + SCENE_PATH);
            return;
        }

        // RenderSettings
        RenderSettings.skybox = mat;
        DynamicGI.UpdateEnvironment();

        // SkyboxSetup no GameManager
        var gm = Object.FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            var setup = gm.GetComponent<SkyboxSetup>();
            if (setup == null)
                setup = gm.gameObject.AddComponent<SkyboxSetup>();

            setup.skyboxMaterial = mat;
            setup.orientationSpeed = 1.2f;
            setup.orientationAxis = Vector3.up;
            setup.distortionIntensity = 0.06f;
            setup.distortionSpeed = 0.35f;
            setup.distortionScale = 2.5f;
            setup.exposure = 1.0f;
            setup.boostDistortionMultiplier = 1.8f;
            setup.boostRotationMultiplier = 2.2f;

            if (setup.shipController == null)
                setup.shipController = Object.FindAnyObjectByType<ShipFlightController>();

            EditorUtility.SetDirty(setup);
            EditorUtility.SetDirty(gm.gameObject);
            Debug.Log("[HDRIConfigurator] 3. Componente SkyboxSetup no GameManager configurado com sucesso.");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[HDRIConfigurator] === CONFIGURAÇÃO CONCLUÍDA COM SUCESSO! ===");
    }
}
#endif
