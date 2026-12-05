using UnityEngine;

/// <summary>
/// Anexa uma nave 3D (prefab em Assets/Resources/Enemies) como visual de um inimigo.
/// Normaliza o tamanho, centraliza e converte materiais para URP. Colisor e IA ficam na raiz.
/// </summary>
public static class EnemyModel
{
    /// <summary>Correção de orientação caso o pacote venha com o nariz para outro lado.</summary>
    public static float YawOffset = 0f;

    public static bool TryAttach(GameObject root, string name, float targetSize)
        => TryAttach(root, name, targetSize, out _);

    /// <summary>Como acima, devolvendo o tamanho final do modelo no espaço local da raiz.</summary>
    public static bool TryAttach(GameObject root, string name, float targetSize, out Bounds localBounds)
    {
        localBounds = default;
        var prefab = Resources.Load<GameObject>("Enemies/" + name);
        if (prefab == null)
        {
            Debug.LogWarning($"[EnemyModel] Modelo 'Enemies/{name}' não encontrado; usando malha procedural.");
            return false;
        }

        // A raiz ainda está na origem e sem rotação neste momento.
        var model = Object.Instantiate(prefab, root.transform);
        model.name = "Model_" + name;
        model.transform.localRotation = Quaternion.Euler(0f, YawOffset, 0f) * prefab.transform.localRotation;

        var renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            Object.Destroy(model);
            return false;
        }

        // Colisores importados são removidos: vale o colisor de gameplay da raiz.
        foreach (var c in model.GetComponentsInChildren<Collider>()) Object.Destroy(c);

        Bounds b = GetBounds(renderers);
        float largest = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (largest > 0.0001f) model.transform.localScale *= targetSize / largest;

        b = GetBounds(renderers);
        model.transform.position += root.transform.position - b.center;
        localBounds = new Bounds(Vector3.zero, b.size);

        ConvertToUrp(renderers);
        ApplyTexture(renderers, Resources.Load<Texture2D>("Enemies/" + name + "_tex"));
        return true;
    }

    private static void ApplyTexture(Renderer[] renderers, Texture2D tex)
    {
        if (tex == null) return;
        foreach (var r in renderers)
        {
            var mats = r.materials;
            foreach (var m in mats)
            {
                m.mainTexture = tex;
                m.color = new Color(0.9f, 0.9f, 0.9f);
                // Leve brilho próprio para a nave não sumir no espaço escuro
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", new Color(0.55f, 0.55f, 0.55f));
            }
        }
    }

    private static Bounds GetBounds(Renderer[] renderers)
    {
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }

    private static void ConvertToUrp(Renderer[] renderers)
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null) return;

        foreach (var r in renderers)
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var old = mats[i];
                if (old != null && old.shader != null && old.shader.isSupported &&
                    old.shader.name.StartsWith("Universal Render Pipeline")) continue;

                var m = new Material(lit);
                if (old != null)
                {
                    if (old.HasProperty("_Color")) m.color = old.GetColor("_Color");
                    if (old.HasProperty("_MainTex")) m.mainTexture = old.GetTexture("_MainTex");
                }
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }
}
