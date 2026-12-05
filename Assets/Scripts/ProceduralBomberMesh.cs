using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// =========================================================================================
/// MESH PROCEDURAL: BOMBARDEIRO PESADO (ProceduralBomberMesh)
/// =========================================================================================
/// Formato: asa-voadora triangular (tipo B-2 espacial) com 5m de envergadura.
/// Silhueta: triângulo largo visto de cima, perfil airfoil grosso no centro.
/// Cor: cinza-escuro com bordas verdes emissivas (veneno).
/// =========================================================================================
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ProceduralBomberMesh : MonoBehaviour
{
    [Header("Cor")]
    public Color hullColor     = new Color(0.12f, 0.14f, 0.12f, 1f);  // cinza escuro
    public Color emissiveColor = new Color(0.15f, 1.0f,  0.1f,  1f);  // verde veneno

    void Awake() => Build();
    void OnValidate() { if (Application.isPlaying) Build(); }

    public void Build()
    {
        var mf = GetComponent<MeshFilter>();
        var mr = GetComponent<MeshRenderer>();
        mf.sharedMesh = GenerateMesh();

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = hullColor;
        mat.SetColor("_EmissionColor", emissiveColor * 2.5f);
        mat.EnableKeyword("_EMISSION");
        mr.sharedMaterial = mat;
    }

    Mesh GenerateMesh()
    {
        var v = new List<Vector3>();
        var t = new List<int>();

        int V(float x, float y, float z) { v.Add(new Vector3(x, y, z)); return v.Count - 1; }
        void Tri(int a, int b, int c)    { t.Add(a); t.Add(b); t.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a,b,c); Tri(a,c,d); }

        // ── Asa-voadora: 6 pontos chave para silhueta em delta ─────────────────
        //      Topo (y positivo, perfil airfoil levemente arqueado no centro)
        int tFTip = V( 0.00f,  0.10f, -2.20f); // ponta frontal - topo
        int tLMid = V(-1.60f,  0.28f, -0.10f); // centro asa esq - topo
        int tRMid = V( 1.60f,  0.28f, -0.10f); // centro asa dir - topo
        int tLTip = V(-2.60f,  0.05f,  1.30f); // ponta asa esq - topo
        int tRTip = V( 2.60f,  0.05f,  1.30f); // ponta asa dir - topo
        int tCRear= V( 0.00f,  0.20f,  1.30f); // borda traseira centro - topo

        //      Fundo (y negativo, fundo plano)
        int bFTip = V( 0.00f, -0.10f, -2.20f);
        int bLMid = V(-1.60f, -0.08f, -0.10f);
        int bRMid = V( 1.60f, -0.08f, -0.10f);
        int bLTip = V(-2.60f, -0.04f,  1.30f);
        int bRTip = V( 2.60f, -0.04f,  1.30f);
        int bCRear= V( 0.00f, -0.08f,  1.30f);

        // ── SUPERFÍCIE SUPERIOR ───────────────────────────────────────────────
        Tri(tFTip, tRMid, tLMid);              // frente central
        Tri(tFTip, tLMid, tLTip);              // asa esq bordo de ataque
        Tri(tFTip, tRTip, tRMid);              // asa dir bordo de ataque
        Tri(tLMid, tRMid, tCRear);             // centro traseiro
        Tri(tLMid, tCRear, tLTip);             // asa esq bordo de fuga
        Tri(tRMid, tRTip, tCRear);             // asa dir bordo de fuga

        // ── SUPERFÍCIE INFERIOR ───────────────────────────────────────────────
        Tri(bFTip, bLMid, bRMid);              // frente central fundo
        Tri(bFTip, bLTip, bLMid);              // asa esq bordo de ataque fundo
        Tri(bFTip, bRMid, bRTip);              // asa dir bordo de ataque fundo
        Tri(bLMid, bCRear, bRMid);             // centro traseiro fundo
        Tri(bLMid, bLTip, bCRear);             // asa esq bordo de fuga fundo
        Tri(bRMid, bCRear, bRTip);             // asa dir bordo de fuga fundo

        // ── BORDAS LATERAIS (conectando topo e fundo) ─────────────────────────
        Quad(tFTip, tLMid, bLMid, bFTip); // borda esquerda frente
        Quad(tFTip, bFTip, bRMid, tRMid); // borda direita frente
        Quad(tLMid, tLTip, bLTip, bLMid); // borda asa esq externa
        Quad(tRMid, bRMid, bRTip, tRTip); // borda asa dir externa
        Quad(tLTip, tCRear, bCRear, bLTip); // borda traseira esq
        Quad(tCRear, tRTip, bRTip, bCRear); // borda traseira dir

        // ── CANHÕES NAS PONTAS DAS ASAS (caixas finas apontando para frente) ──
        BuildCannon(v, t, -2.60f, 0.0f, 1.30f); // asa esq
        BuildCannon(v, t,  2.60f, 0.0f, 1.30f); // asa dir

        // ── BOLHA DE COCKPIT no centro (semi-esfera chata) ─────────────────────
        BuildCockpit(v, t);

        var mesh = new Mesh { name = "BomberFlyingWing" };
        mesh.vertices  = v.ToArray();
        mesh.triangles = t.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Canhão: caixa fina estendida para a frente
    static void BuildCannon(List<Vector3> v, List<int> t, float cx, float cy, float cz)
    {
        float r = 0.09f, len = 0.80f;
        int b0 = v.Count; v.Add(new Vector3(cx - r, cy + r, cz));
        int b1 = v.Count; v.Add(new Vector3(cx + r, cy + r, cz));
        int b2 = v.Count; v.Add(new Vector3(cx + r, cy - r, cz));
        int b3 = v.Count; v.Add(new Vector3(cx - r, cy - r, cz));
        int f0 = v.Count; v.Add(new Vector3(cx - r, cy + r, cz - len));
        int f1 = v.Count; v.Add(new Vector3(cx + r, cy + r, cz - len));
        int f2 = v.Count; v.Add(new Vector3(cx + r, cy - r, cz - len));
        int f3 = v.Count; v.Add(new Vector3(cx - r, cy - r, cz - len));
        void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a,b,c); Tri(a,c,d); }
        Quad(f0,b0,b1,f1); Quad(f1,b1,b2,f2); Quad(f2,b2,b3,f3); Quad(f3,b3,b0,f0);
        Tri(f0,f2,f1); Tri(f0,f3,f2); // frente fechada
    }

    // Bolha de cockpit central achatada
    static void BuildCockpit(List<Vector3> v, List<int> t)
    {
        // Hexágono plano elevado ao centro
        int ctr = v.Count; v.Add(new Vector3(0, 0.55f, -0.4f));
        int seg = 6;
        var ring = new int[seg];
        for (int i = 0; i < seg; i++)
        {
            float a = i * 2f * Mathf.PI / seg;
            ring[i] = v.Count;
            v.Add(new Vector3(Mathf.Cos(a) * 0.45f, 0.30f, -0.4f + Mathf.Sin(a) * 0.35f));
        }
        for (int i = 0; i < seg; i++)
            t.AddRange(new[] { ctr, ring[(i + 1) % seg], ring[i] });
    }
}
