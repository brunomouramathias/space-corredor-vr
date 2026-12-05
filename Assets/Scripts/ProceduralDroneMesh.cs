using UnityEngine;

/// <summary>
/// =========================================================================================
/// MESH PROCEDURAL: DRONE KAMIKAZE (ProceduralDroneMesh)
/// =========================================================================================
/// Formato: disco central achatado de 8 lados + 4 lâminas diagonais (spinner/disc).
/// Design: alien hostil, pequeno e rápido. Cor laranja emissiva.
/// =========================================================================================
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ProceduralDroneMesh : MonoBehaviour
{
    [Header("Dimensões")]
    public float bodyRadius  = 0.55f;   // raio do disco central
    public float bodyHeight  = 0.14f;   // espessura do disco
    public float bladeLength = 0.60f;   // comprimento das lâminas
    public float bladeWidth  = 0.16f;   // largura da base das lâminas

    [Header("Cor")]
    public Color hullColor     = new Color(1.0f, 0.28f, 0.0f, 1f);  // laranja
    public Color emissiveColor = new Color(1.0f, 0.60f, 0.0f, 1f);  // laranja brilhante

    void Awake() => Build();
    void OnValidate() { if (Application.isPlaying) Build(); }

    public void Build()
    {
        var mf = GetComponent<MeshFilter>();
        var mr = GetComponent<MeshRenderer>();
        mf.sharedMesh = GenerateMesh();

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = hullColor;
        mat.SetColor("_EmissionColor", emissiveColor * 3.5f);
        mat.EnableKeyword("_EMISSION");
        mr.sharedMaterial = mat;
    }

    Mesh GenerateMesh()
    {
        var verts = new System.Collections.Generic.List<Vector3>();
        var tris  = new System.Collections.Generic.List<int>();

        int AddV(float x, float y, float z) { verts.Add(new Vector3(x, y, z)); return verts.Count - 1; }
        void Tri(int a, int b, int c)       { tris.Add(a); tris.Add(b); tris.Add(c); }
        void Quad(int a, int b, int c, int d){ Tri(a,b,c); Tri(a,c,d); }

        const int Seg = 8;
        float r  = bodyRadius;
        float ht = bodyHeight * 0.5f;

        // ── Disco central: 8 vértices superior + 8 inferior + 2 centros ──────────
        int topCtr = AddV(0, ht * 1.4f, 0);
        int botCtr = AddV(0, -ht * 1.4f, 0);

        var topRing = new int[Seg];
        var botRing = new int[Seg];
        for (int i = 0; i < Seg; i++)
        {
            float a = i * 2f * Mathf.PI / Seg;
            topRing[i] = AddV(Mathf.Cos(a) * r, ht * 0.5f, Mathf.Sin(a) * r);
            botRing[i] = AddV(Mathf.Cos(a) * r, -ht * 0.5f, Mathf.Sin(a) * r);
        }

        // Tampa superior, lateral e inferior do disco
        for (int i = 0; i < Seg; i++)
        {
            int next = (i + 1) % Seg;
            Tri(topCtr, topRing[next], topRing[i]);            // face superior
            Tri(botCtr, botRing[i], botRing[next]);            // face inferior
            Quad(topRing[i], topRing[next], botRing[next], botRing[i]); // lateral
        }

        // ── 4 lâminas diagonais: 45°, 135°, 225°, 315° ──────────────────────────
        for (int b = 0; b < 4; b++)
        {
            float ang = (45f + b * 90f) * Mathf.Deg2Rad;
            float dx  = Mathf.Cos(ang);
            float dz  = Mathf.Sin(ang);
            // perpendicular para a largura da lâmina
            float px  = Mathf.Cos(ang + Mathf.PI * 0.5f) * bladeWidth * 0.5f;
            float pz  = Mathf.Sin(ang + Mathf.PI * 0.5f) * bladeWidth * 0.5f;

            int bL  = AddV(dx * r - px, 0,  dz * r - pz); // base esquerda
            int bR  = AddV(dx * r + px, 0,  dz * r + pz); // base direita
            int tip = AddV(dx * (r + bladeLength), 0, dz * (r + bladeLength)); // ponta

            // Face superior e inferior da lâmina (bidireccional para ver dos dois lados)
            Tri(bL, tip, bR);
            Tri(bL, bR, tip);
        }

        var mesh = new Mesh { name = "DroneDisc" };
        mesh.vertices  = verts.ToArray();
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
