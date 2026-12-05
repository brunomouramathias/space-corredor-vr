using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

/// <summary>
/// =========================================================================================
/// MESH PROCEDURAL: BOSS DREADNOUGHT (ProceduralDreadnoughtMesh)
/// =========================================================================================
/// Cruzador de batalha épico — 10m de largura, 2m de altura, 8m de comprimento.
/// Seções: fuselagem central prismática, proa afiada, torre de comando, 2 asas
/// laterais, 4 canhões e 2 tubos de torpedo na proa.
/// Design para enfrentar o jogador de frente: nariz aponta em +Z (via LookAt).
/// =========================================================================================
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ProceduralDreadnoughtMesh : MonoBehaviour
{
    [Header("Cor")]
    public Color hullColor     = new Color(0.18f, 0.18f, 0.22f, 1f);  // cinza metálico escuro
    public Color emissiveColor = new Color(1.0f,  0.25f, 0.0f,  1f);  // laranja reator

    void Awake() => Build();
    void OnValidate() { if (Application.isPlaying) Build(); }

    public void Build()
    {
        var mf = GetComponent<MeshFilter>();
        var mr = GetComponent<MeshRenderer>();
        mf.sharedMesh = GenerateMesh();

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = hullColor;
        mat.SetColor("_EmissionColor", emissiveColor * 3f);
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

        // ═══════════════════════════════════════════════════════════════════════
        // FUSELAGEM PRINCIPAL
        // O "nariz" aponta em +Z (boss usa LookAt(player) → nariz enfrenta player)
        // ═══════════════════════════════════════════════════════════════════════

        // Seção traseira (engines, z = -4)
        int b_TL = V(-4.5f,  0.9f, -4.0f);
        int b_TR = V( 4.5f,  0.9f, -4.0f);
        int b_BL = V(-4.5f, -0.9f, -4.0f);
        int b_BR = V( 4.5f, -0.9f, -4.0f);

        // Seção central (z = 0)
        int m_TL = V(-4.5f,  0.9f,  0.0f);
        int m_TR = V( 4.5f,  0.9f,  0.0f);
        int m_BL = V(-4.5f, -0.9f,  0.0f);
        int m_BR = V( 4.5f, -0.9f,  0.0f);

        // Seção de estreitamento (z = 2.5, estreita para 2.5m de largura)
        int n_TL = V(-2.0f,  0.6f,  2.5f);
        int n_TR = V( 2.0f,  0.6f,  2.5f);
        int n_BL = V(-2.0f, -0.6f,  2.5f);
        int n_BR = V( 2.0f, -0.6f,  2.5f);

        // Proa — ponta afiada (z = 4.5)
        int proa = V(0.0f, 0.0f, 4.5f);

        // ── Fuselagem traseira → central ──────────────────────────────────────
        Quad(b_TL, m_TL, m_TR, b_TR); // topo
        Quad(b_BL, b_BR, m_BR, m_BL); // fundo
        Quad(b_TL, b_BL, m_BL, m_TL); // lado esq
        Quad(b_TR, m_TR, m_BR, b_BR); // lado dir
        Quad(b_TL, b_TR, b_BR, b_BL); // tampa traseira (engines)

        // ── Fuselagem central → estreitamento ─────────────────────────────────
        Quad(m_TL, n_TL, n_TR, m_TR); // topo
        Quad(m_BL, m_BR, n_BR, n_BL); // fundo
        Quad(m_TL, m_BL, n_BL, n_TL); // lado esq
        Quad(m_TR, n_TR, n_BR, m_BR); // lado dir

        // ── Proa (estreitamento → ponta) ──────────────────────────────────────
        Tri(n_TL, proa, n_TR);        // face superior da proa
        Tri(n_BL, n_BR, proa);        // face inferior da proa
        Tri(n_TL, n_BL, proa);        // face esq da proa
        Tri(n_TR, proa, n_BR);        // face dir da proa

        // ═══════════════════════════════════════════════════════════════════════
        // TORRE DE COMANDO (centro-superior, z = -1 a 2.5)
        // ═══════════════════════════════════════════════════════════════════════
        int tw_TL = V(-1.2f, 0.9f, -1.0f);
        int tw_TR = V( 1.2f, 0.9f, -1.0f);
        int tw_BL = V(-1.2f, 0.9f,  2.0f);
        int tw_BR = V( 1.2f, 0.9f,  2.0f);

        int tt_TL = V(-1.0f, 2.2f, -0.5f);
        int tt_TR = V( 1.0f, 2.2f, -0.5f);
        int tt_BL = V(-1.0f, 2.2f,  1.6f);
        int tt_BR = V( 1.0f, 2.2f,  1.6f);

        Quad(tw_TL, tw_TR, tt_TR, tt_TL); // frente torre
        Quad(tw_TR, tw_BR, tt_BR, tt_TR); // direita torre
        Quad(tw_BR, tw_BL, tt_BL, tt_BR); // traseira torre
        Quad(tw_BL, tw_TL, tt_TL, tt_BL); // esquerda torre
        Quad(tt_TL, tt_TR, tt_BR, tt_BL); // topo torre

        // ═══════════════════════════════════════════════════════════════════════
        // ASAS LATERAIS (painéis largos, z = -3 a 1)
        // ═══════════════════════════════════════════════════════════════════════

        // Asa ESQUERDA
        int wL_FT = V(-4.5f,  0.3f,  1.0f);
        int wL_FB = V(-4.5f, -0.3f,  1.0f);
        int wL_RT = V(-7.5f,  0.1f, -1.0f);
        int wL_RB = V(-7.5f, -0.1f, -1.0f);
        int wL_BT = V(-7.5f,  0.1f, -3.0f);
        int wL_BB = V(-7.5f, -0.1f, -3.0f);
        int wL_IT = V(-4.5f,  0.3f, -3.0f);
        int wL_IB = V(-4.5f, -0.3f, -3.0f);

        Quad(wL_FT, wL_RT, wL_BT, wL_IT); // topo asa esq
        Quad(wL_FB, wL_IB, wL_BB, wL_RB); // fundo asa esq
        Quad(wL_FT, wL_FB, wL_RB, wL_RT); // borda ext frente
        Quad(wL_RT, wL_RB, wL_BB, wL_BT); // borda ext
        Quad(wL_BT, wL_BB, wL_IB, wL_IT); // borda ext trás

        // Asa DIREITA (simétrica)
        int wR_FT = V( 4.5f,  0.3f,  1.0f);
        int wR_FB = V( 4.5f, -0.3f,  1.0f);
        int wR_RT = V( 7.5f,  0.1f, -1.0f);
        int wR_RB = V( 7.5f, -0.1f, -1.0f);
        int wR_BT = V( 7.5f,  0.1f, -3.0f);
        int wR_BB = V( 7.5f, -0.1f, -3.0f);
        int wR_IT = V( 4.5f,  0.3f, -3.0f);
        int wR_IB = V( 4.5f, -0.3f, -3.0f);

        Quad(wR_FT, wR_IT, wR_BT, wR_RT);
        Quad(wR_FB, wR_RB, wR_BB, wR_IB);
        Quad(wR_FT, wR_RT, wR_RB, wR_FB);
        Quad(wR_RT, wR_BT, wR_BB, wR_RB);
        Quad(wR_BT, wR_IT, wR_IB, wR_BB);

        // ═══════════════════════════════════════════════════════════════════════
        // 4 CANHÕES (cilindros quadrados, apontando em +Z = para o jogador)
        // ═══════════════════════════════════════════════════════════════════════
        BuildCannon(v, t, -6.0f, 0.0f, -0.5f); // asa esq frontal
        BuildCannon(v, t, -6.5f, 0.0f, -2.5f); // asa esq traseiro
        BuildCannon(v, t,  6.0f, 0.0f, -0.5f); // asa dir frontal
        BuildCannon(v, t,  6.5f, 0.0f, -2.5f); // asa dir traseiro

        // ═══════════════════════════════════════════════════════════════════════
        // 2 TUBOS DE TORPEDO na proa (cilindros pequenos embaixo)
        // ═══════════════════════════════════════════════════════════════════════
        BuildTorpedoTube(v, t, -0.6f, -0.5f, 2.0f);
        BuildTorpedoTube(v, t,  0.6f, -0.5f, 2.0f);

        var mesh = new Mesh { name = "BossDreadnought" };
        // UInt32 para suportar meshes grandes
        mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices  = v.ToArray();
        mesh.triangles = t.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // Canhão: caixa quadrada apontando em +Z (para o jogador)
    static void BuildCannon(List<Vector3> v, List<int> t, float cx, float cy, float cz)
    {
        float r = 0.22f, len = 2.0f;
        int b0 = v.Count; v.Add(new Vector3(cx-r, cy+r, cz));
        int b1 = v.Count; v.Add(new Vector3(cx+r, cy+r, cz));
        int b2 = v.Count; v.Add(new Vector3(cx+r, cy-r, cz));
        int b3 = v.Count; v.Add(new Vector3(cx-r, cy-r, cz));
        int f0 = v.Count; v.Add(new Vector3(cx-r, cy+r, cz+len));
        int f1 = v.Count; v.Add(new Vector3(cx+r, cy+r, cz+len));
        int f2 = v.Count; v.Add(new Vector3(cx+r, cy-r, cz+len));
        int f3 = v.Count; v.Add(new Vector3(cx-r, cy-r, cz+len));

        void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a,b,c); Tri(a,c,d); }
        Quad(b0,f0,f1,b1); Quad(b1,f1,f2,b2); Quad(b2,f2,f3,b3); Quad(b3,f3,f0,b0);
        Tri(f0,f1,f2); Tri(f0,f2,f3); // boca do canhão (frente)
    }

    // Tubo de torpedo: cilindro pequeno
    static void BuildTorpedoTube(List<Vector3> v, List<int> t, float cx, float cy, float cz)
    {
        float r = 0.14f, len = 2.5f;
        int seg = 6;
        var back  = new int[seg];
        var front = new int[seg];
        for (int i = 0; i < seg; i++)
        {
            float a = i * 2f * Mathf.PI / seg;
            back[i]  = v.Count; v.Add(new Vector3(cx + Mathf.Cos(a)*r, cy + Mathf.Sin(a)*r, cz));
            front[i] = v.Count; v.Add(new Vector3(cx + Mathf.Cos(a)*r, cy + Mathf.Sin(a)*r, cz+len));
        }
        for (int i = 0; i < seg; i++)
        {
            int next = (i+1) % seg;
            t.AddRange(new[] { back[i], front[i], front[next], back[i], front[next], back[next] });
        }
        // Tampa traseira
        int bCtr = v.Count; v.Add(new Vector3(cx, cy, cz));
        for (int i = 0; i < seg; i++) t.AddRange(new[] { bCtr, back[(i+1)%seg], back[i] });
        // Boca frontal
        int fCtr = v.Count; v.Add(new Vector3(cx, cy, cz+len));
        for (int i = 0; i < seg; i++) t.AddRange(new[] { fCtr, front[i], front[(i+1)%seg] });
    }
}
