using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Janela de Editor e Custom Inspector para troca automatizada e instantânea da nave do jogador.
/// Acesso: Menu 'Space Corridor' -> '🚀 Trocar Nave (Ship Swapper)' ou no Inspector de 'PlayerShip'.
/// </summary>
public class ShipSwapperWindow : EditorWindow
{
    private ShipCustomizer customizer;
    private GameObject customModelField;
    private float customScale = 1.0f;
    private Vector3 customRotation = Vector3.zero;

    [MenuItem("Space Corridor/🚀 Trocar Nave (Ship Swapper) %#s", priority = 0)]
    public static void ShowWindow()
    {
        var window = GetWindow<ShipSwapperWindow>("Trocar Nave (Ship Swapper)");
        window.minSize = new Vector2(460, 560);
        window.Show();
    }

    void OnEnable()
    {
        FindCustomizer();
    }

    void FindCustomizer()
    {
        var ship = GameObject.FindWithTag("Player");
        if (ship == null) ship = GameObject.Find("PlayerShip");
        if (ship != null)
        {
            customizer = ship.GetComponent<ShipCustomizer>();
            if (customizer == null)
            {
                customizer = Undo.AddComponent<ShipCustomizer>(ship);
            }
        }
    }

    void OnGUI()
    {
        if (customizer == null)
        {
            FindCustomizer();
        }

        EditorGUILayout.Space(10);
        GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter
        };
        EditorGUILayout.LabelField("🚀 Troca Automatizada de Nave Espacial", titleStyle);
        EditorGUILayout.LabelField("Altere o modelo 3D da nave com 1 clique (presets ou FBX/OBJ externos)", EditorStyles.centeredGreyMiniLabel);
        EditorGUILayout.Space(12);

        if (customizer == null)
        {
            EditorGUILayout.HelpBox("Objeto 'PlayerShip' não foi localizado na cena aberta. Abra a cena SpaceCorridorScene para usar o trocador de nave.", MessageType.Warning);
            return;
        }

        // ── SEÇÃO 1: PRESETS EMBUTIDOS (1-CLIQUE) ───────────────────────────
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("1. Presets Embutidos de Naves Sci-Fi (Instantâneo)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Clique em qualquer botão abaixo para trocar o modelo 3D da nave imediatamente. Colisores e propulsores são ajustados sozinhos.", MessageType.Info);
        EditorGUILayout.Space(6);

        DrawPresetButton("🚀 Interceptor Alpha (Caça Veloz Dardo)", ShipCustomizer.ShipPreset.InterceptorAlpha, new Color(0.1f, 0.7f, 1f));
        DrawPresetButton("🛡️ Heavy Corsair (Cruzador Blindado)", ShipCustomizer.ShipPreset.HeavyCorsair, new Color(0.9f, 0.6f, 0.1f));
        DrawPresetButton("🦅 Stealth Phantom (Asa Furtiva V-Wing)", ShipCustomizer.ShipPreset.StealthPhantom, new Color(0.8f, 0.2f, 0.9f));
        DrawPresetButton("⚡ Vortex Twin-Hull (Nave Duplo Casco)", ShipCustomizer.ShipPreset.VortexTwinHull, new Color(0.2f, 0.9f, 0.5f));

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // ── SEÇÃO 2: TEMAS NEON DE COR ──────────────────────────────────────
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("2. Tema de Cor Neon dos Propulsores & Casco", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();

        DrawThemeButton("Ciano", ShipCustomizer.NeonTheme.CyanCyber, new Color(0f, 0.95f, 1f));
        DrawThemeButton("Dourado", ShipCustomizer.NeonTheme.SolarGold, new Color(1f, 0.85f, 0.1f));
        DrawThemeButton("Crimson", ShipCustomizer.NeonTheme.CrimsonOverdrive, new Color(1f, 0.2f, 0.25f));
        DrawThemeButton("Verde", ShipCustomizer.NeonTheme.ToxicGreen, new Color(0.2f, 1f, 0.4f));
        DrawThemeButton("Roxo", ShipCustomizer.NeonTheme.PlasmaPurple, new Color(0.85f, 0.3f, 1f));

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // ── SEÇÃO 3: IMPORTAÇÃO DE MODELOS 3D EXTERNOS (FBX / OBJ) ──────────
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("3. Usar Modelo 3D Externo (FBX, OBJ ou Prefab)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Arraste qualquer arquivo .fbx, .obj ou prefab baixado da internet (ex: Kenney, Sketchfab). O sistema ajusta a orientação, tamanho e colisão automaticamente.", MessageType.None);
        EditorGUILayout.Space(6);

        customModelField = (GameObject)EditorGUILayout.ObjectField("Modelo 3D (FBX/OBJ):", customModelField, typeof(GameObject), false);
        customScale = EditorGUILayout.Slider("Multiplicador de Escala:", customScale, 0.2f, 5.0f);
        customRotation = EditorGUILayout.Vector3Field("Ajuste de Rotação (Offset):", customRotation);

        EditorGUILayout.Space(6);
        GUI.backgroundColor = new Color(0.2f, 0.9f, 0.3f);
        if (GUILayout.Button("⚡ APLICAR MODELO 3D EXTERNO AUTOMATICAMENTE", GUILayout.Height(36)))
        {
            if (customModelField == null)
            {
                EditorUtility.DisplayDialog("Atenção", "Por favor, arraste um arquivo de modelo 3D (FBX/OBJ/Prefab) para o campo acima antes de aplicar.", "OK");
            }
            else
            {
                ApplyCustomModel();
            }
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        // Status atual
        EditorGUILayout.HelpBox($"Nave Ativa: {customizer.activePreset} | Tema: {customizer.activeTheme}", MessageType.Info);
    }

    private void DrawPresetButton(string label, ShipCustomizer.ShipPreset preset, Color btnColor)
    {
        bool isCurrent = customizer.activePreset == preset;
        GUI.backgroundColor = isCurrent ? new Color(0.3f, 1f, 0.4f) : btnColor;
        
        string display = isCurrent ? $"✔ [ATIVO] {label}" : label;
        if (GUILayout.Button(display, GUILayout.Height(32)))
        {
            Undo.RecordObject(customizer, "Trocar Nave");
            customizer.activePreset = preset;
            customizer.ApplyCurrentConfiguration();
            SaveSceneChanges();
        }
        GUI.backgroundColor = Color.white;
    }

    private void DrawThemeButton(string label, ShipCustomizer.NeonTheme theme, Color col)
    {
        bool isCurrent = customizer.activeTheme == theme;
        GUI.backgroundColor = isCurrent ? Color.white : col;
        if (GUILayout.Button(label, GUILayout.Height(26)))
        {
            Undo.RecordObject(customizer, "Trocar Tema da Nave");
            customizer.activeTheme = theme;
            customizer.ApplyCurrentConfiguration();
            SaveSceneChanges();
        }
        GUI.backgroundColor = Color.white;
    }

    private void ApplyCustomModel()
    {
        Undo.RecordObject(customizer, "Aplicar Modelo Customizado");
        customizer.activePreset = ShipCustomizer.ShipPreset.CustomModel;
        customizer.customModelAsset = customModelField;
        customizer.customModelScale = customScale;
        customizer.customModelRotationOffset = customRotation;
        customizer.ApplyCurrentConfiguration();
        SaveSceneChanges();
        Debug.Log($"<color=#00FF88><b>[ShipSwapper] Modelo 3D '{customModelField.name}' aplicado e adaptado à nave com sucesso!</b></color>");
    }

    private void SaveSceneChanges()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.SetDirty(customizer.gameObject);
            EditorSceneManager.MarkSceneDirty(customizer.gameObject.scene);
        }
    }
}

/// <summary>
/// Custom Inspector no GameObject 'PlayerShip' para trocar de nave diretamente na aba Inspector.
/// </summary>
[CustomEditor(typeof(ShipCustomizer))]
public class ShipCustomizerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var sc = (ShipCustomizer)target;
        EditorGUILayout.Space(12);

        GUI.backgroundColor = new Color(0.1f, 0.85f, 1f);
        if (GUILayout.Button("⚡ APLICAR / ATUALIZAR NAVE AGORA", GUILayout.Height(38)))
        {
            Undo.RecordObject(sc, "Atualizar Nave");
            sc.ApplyCurrentConfiguration();
            if (!EditorApplication.isPlaying)
            {
                EditorUtility.SetDirty(sc.gameObject);
                EditorSceneManager.MarkSceneDirty(sc.gameObject.scene);
            }
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(6);
        if (GUILayout.Button("🚀 Abrir Janela do Ship Swapper", GUILayout.Height(28)))
        {
            ShipSwapperWindow.ShowWindow();
        }
    }
}
