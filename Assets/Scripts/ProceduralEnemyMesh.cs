using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// =========================================================================================
/// MESH PROCEDURAL: CAÇA INIMIGO (ProceduralEnemyMesh)
/// =========================================================================================
/// Gera uma malha 3D detalhada de caça espacial interceptor:
///  - Nariz afiado e canards frontais
///  - Fuselagem central em prisma hexagonal
///  - Asas delta recortadas com diedro negativo agressivo
///  - Naceles de motores duplos sob as asas com escape emissivo
///  - Canopy (cabine) em relevo
/// =========================================================================================
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ProceduralEnemyMesh : MonoBehaviour
{
    [Header("Colors")]
    public Color hullColor     = new Color(0.85f, 0.12f, 0.08f, 1f);  // vermelho escarlate
    public Color emissiveColor = new Color(1.0f,  0.40f, 0.0f,  1f);  // laranja propulsão

    private MeshFilter   _mf;
    private MeshRenderer _mr;

    void Awake()      { Build(); }
    void OnValidate() { if (Application.isPlaying) Build(); }

    public void Build()
    {
        _mf = GetComponent<MeshFilter>();
        _mr = GetComponent<MeshRenderer>();

        _mf.sharedMesh = GenerateFighterMesh();
        ApplyMaterial();
    }

    Mesh GenerateFighterMesh()
    {
        var v = new List<Vector3>();
        var t = new List<int>();

        int V(float x, float y, float z) { v.Add(new Vector3(x, y, z)); return v.Count - 1; }
        void Tri(int a, int b, int c)    { t.Add(a); t.Add(b); t.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a,b,c); Tri(a,c,d); }

        // A frente aponta em -Z (em direção ao jogador quando de frente)
        // ── NARIZ AFIAÇÃO (-Z = frente) ───────────────────────────────────────
        int tip = V(0f, 0f, -1.60f);

        // Seção intermediária frontal
        int nTL = V(-0.16f,  0.12f, -0.90f);
        int nTR = V( 0.16f,  0.12f, -0.90f);
        int nBL = V(-0.18f, -0.10f, -0.90f);
        int nBR = V( 0.18f, -0.10f, -0.90f);

        Tri(tip, nTR, nTL);
        Tri(tip, nTL, nBL);
        Tri(tip, nBR, nTR);
        Tri(tip, nBL, nBR);

        // ── FUSELAGEM CENTRAL & COCKPIT ───────────────────────────────────────
        int cTL = V(-0.35f,  0.22f,  0.20f);
        int cTR = V( 0.35f,  0.22f,  0.20f);
        int cBL = V(-0.35f, -0.16f,  0.20f);
        int cBR = V( 0.35f, -0.16f,  0.20f);
        int cTop= V( 0.00f,  0.38f,  0.00f); // cúpula do cockpit

        Quad(nTL, cTL, cBL, nBL);
        Quad(nTR, nBR, cBR, cTR);
        Quad(nBL, cBL, cBR, nBR);
        Tri(nTL, nTR, cTop);
        Tri(nTL, cTop, cTL);
        Tri(nTR, cTR, cTop);
        Tri(cTL, cTop, cTR);

        // ── CAUDA / PROPULSORES ───────────────────────────────────────────────
        int tTL = V(-0.25f,  0.16f,  1.30f);
        int tTR = V( 0.25f,  0.16f,  1.30f);
        int tBL = V(-0.25f, -0.12f,  1.30f);
        int tBR = V( 0.25f, -0.12f,  1.30f);

        Quad(cTL, tTL, tBL, cBL);
        Quad(cTR, cBR, tBR, tTR);
        Quad(cTL, cTR, tTR, tTL);
        Quad(cBL, tBL, tBR, cBR);
        Quad(tTL, tTR, tBR, tBL); // placa traseira

        // ── ASAS DELTA AGRESSIVAS (envergadura de 2.6m) ───────────────────────
        int wLTip = V(-1.35f, -0.06f,  0.80f);
        int wRTip = V( 1.35f, -0.06f,  0.80f);
        int wLExt = V(-0.80f,  0.00f, -0.10f);
        int wRExt = V( 0.80f,  0.00f, -0.10f);

        // Asa Esquerda
        Tri(cTL, wLExt, wLTip);
        Tri(cTL, wLTip, tTL);
        Tri(cBL, wLTip, wLExt);
        Tri(cBL, tBL, wLTip);

        // Asa Direita
        Tri(cTR, wRTip, wRExt);
        Tri(cTR, tTR, wRTip);
        Tri(cBR, wRExt, wRTip);
        Tri(cBR, wRTip, tBR);

        // ── NACELES DUPLOS (motores nas asas) ─────────────────────────────────
        BuildEngineNacelle(v, t, -0.65f, -0.10f, 0.40f);
        BuildEngineNacelle(v, t,  0.65f, -0.10f, 0.40f);

        var mesh = new Mesh { name = "EnemyFighterMesh" };
        mesh.vertices  = v.ToArray();
        mesh.triangles = t.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static void BuildEngineNacelle(List<Vector3> v, List<int> t, float cx, float cy, float cz)
    {
        float r = 0.08f, len = 0.90f;
        int f0 = v.Count; v.Add(new Vector3(cx-r, cy+r, cz - len*0.5f));
        int f1 = v.Count; v.Add(new Vector3(cx+r, cy+r, cz - len*0.5f));
        int f2 = v.Count; v.Add(new Vector3(cx+r, cy-r, cz - len*0.5f));
        int f3 = v.Count; v.Add(new Vector3(cx-r, cy-r, cz - len*0.5f));

        int b0 = v.Count; v.Add(new Vector3(cx-r, cy+r, cz + len*0.5f));
        int b1 = v.Count; v.Add(new Vector3(cx+r, cy+r, cz + len*0.5f));
        int b2 = v.Count; v.Add(new Vector3(cx+r, cy-r, cz + len*0.5f));
        int b3 = v.Count; v.Add(new Vector3(cx-r, cy-r, cz + len*0.5f));

        void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a,b,c); Tri(a,c,d); }

        Quad(f0,b0,b1,f1); Quad(f1,b1,b2,f2); Quad(f2,b2,b3,f3); Quad(f3,b3,b0,f0);
        Tri(f0,f2,f1); Tri(f0,f3,f2); // entrada
        Tri(b0,b1,b2); Tri(b0,b2,b3); // escape
    }

    void ApplyMaterial()
    {
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = hullColor;
        mat.SetColor("_EmissionColor", emissiveColor * 2.8f);
        mat.EnableKeyword("_EMISSION");
        _mr.sharedMaterial = mat;
    }
}
