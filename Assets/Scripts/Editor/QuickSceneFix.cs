#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Aplica todas as correções na cena ativa sem precisar reconstruí-la:
/// 1. Setup do URP Pipeline
/// 2. EnemySpawner configurado e presente na cena
/// 3. Escala do HUD_Canvas corrigida para (1,1,1) e GraphicRaycaster garantido
/// 4. Corredor estreito (5.0m) e colisor justo da nave
/// 5. Visibilidade das esferas/anéis
/// 6. Sincronização dos comprimentos do corredor (1200m)
/// 7. Setup UI Completo
/// Menu: Space Corridor > Quick Fix (Cena Ativa)
/// </summary>
public static class QuickSceneFix
{
    [MenuItem("Space Corridor/Quick Fix (Cena Ativa)")]
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        Debug.Log("[QuickFix] Aplicando fixes completos na cena: " + scene.name);

        // 0. URP Pipeline
        SetupURPPipeline.Setup();

        // 1. Adicionar RuntimeMaterialFixer se ainda não existir
        var existing = Object.FindAnyObjectByType<RuntimeMaterialFixer>();
        if (existing == null)
        {
            var gmGO = GameObject.Find("GameManager");
            if (gmGO == null) gmGO = new GameObject("RuntimeFixer");
            gmGO.AddComponent<RuntimeMaterialFixer>();
            EditorUtility.SetDirty(gmGO);
            Debug.Log("[QuickFix] RuntimeMaterialFixer adicionado a: " + gmGO.name);
        }

        // 2. FreezeRotation na nave e ajuste do colisor justo
        FixMaterials.FixShipRigidbody();
        FixMaterials.Fix();

        var ship = Object.FindAnyObjectByType<ShipFlightController>();
        if (ship != null)
        {
            ship.corridorRadius = 5.0f;
            var col = ship.GetComponent<CapsuleCollider>();
            if (col != null)
            {
                col.radius = 0.28f;
                col.height = 1.9f;
                col.direction = 2;
                col.center = new Vector3(0f, 0.08f, 0.3f);
            }
            EditorUtility.SetDirty(ship);
        }

        // 3. Garantir EnemySpawner na cena
        var spawner = Object.FindAnyObjectByType<EnemySpawner>();
        if (spawner == null)
        {
            var spawnerGO = new GameObject("EnemySpawner");
            spawner = spawnerGO.AddComponent<EnemySpawner>();
            Debug.Log("[QuickFix] EnemySpawner criado na cena.");
        }
        if (ship != null) spawner.playerShip = ship.transform;
        spawner.corridorLength = 1200f;
        spawner.spawnLateralMin = 1.5f;
        spawner.spawnLateralMax = 3.8f;
        EditorUtility.SetDirty(spawner);

        // 4. Sincronizar GameManager e ObstacleGenerator
        var gm = Object.FindAnyObjectByType<GameManager>();
        if (gm != null)
        {
            gm.totalCorridorLength = 1200f;
            EditorUtility.SetDirty(gm);
        }

        var obs = Object.FindAnyObjectByType<ObstacleGenerator>();
        if (obs != null)
        {
            obs.corridorLength = 1200f;
            obs.corridorRadius = 5.0f;
            EditorUtility.SetDirty(obs);
        }

        // 5. Corredor estreito no visual guide
        var guide = Object.FindAnyObjectByType<CorridorVisualGuide>();
        if (guide != null)
        {
            guide.corridorRadius = 5.0f;
            guide.ringColor = new Color(0f, 0.85f, 1f, 0.65f);
            guide.guideBeamColor = new Color(0f, 0.95f, 1f, 0.45f);
            EditorUtility.SetDirty(guide);
        }

        // 6. Corrigir escala do HUD_Canvas e garantir GraphicRaycaster
        var canvas = GameObject.Find("HUD_Canvas");
        if (canvas != null)
        {
            var rt = canvas.GetComponent<RectTransform>();
            if (rt != null) rt.localScale = Vector3.one;

            if (canvas.GetComponent<GraphicRaycaster>() == null)
                canvas.AddComponent<GraphicRaycaster>();

            EditorUtility.SetDirty(canvas);
        }

        // 7. Ajustar escala do SpherePrefab para visibilidade
        var spherePrefab = GameObject.Find("SpherePrefab");
        if (spherePrefab != null)
        {
            spherePrefab.transform.localScale = Vector3.one * 2.2f;
            var sc = spherePrefab.GetComponent<SphereCollider>();
            if (sc != null) sc.radius = 0.5f; // colisor milimétrico
            EditorUtility.SetDirty(spherePrefab);
        }

        // 8. Salvar a cena
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[QuickFix] Cena salva com todos os fixes aplicados com sucesso!");
    }
}
#endif

