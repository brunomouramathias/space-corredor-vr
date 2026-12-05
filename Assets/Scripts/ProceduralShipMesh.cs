using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Gera geometria de nave espacial low-poly de alta qualidade via código.
/// Design: interceptor futurista com nariz afiado, asas em delta invertida,
/// naceles de motor duplos, deriva dorsal e canards dianteiros.
/// Aplica automaticamente o ShipBodyMat com shader customizado.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ProceduralShipMesh : MonoBehaviour
{
    void Awake()    => EnsureMesh();
    void OnEnable() => EnsureMesh();

    public void EnsureMesh()
    {
        var mf = GetComponent<MeshFilter>();
        if (mf != null && (mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0))
            mf.sharedMesh = BuildShipMesh();

        EnsureMaterial();
    }

    void EnsureMaterial()
    {
        var mr = GetComponent<MeshRenderer>();
        if (mr == null) return;

        bool needsMat = mr.sharedMaterial == null
            || mr.sharedMaterial.shader == null
            || mr.sharedMaterial.shader.name.Contains("Hidden/InternalErrorShader");

        if (!needsMat) return;

#if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("ShipBodyMat t:Material");
        foreach (var g in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
            var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) { mr.sharedMaterial = mat; return; }
        }
#endif
    }

    public static Mesh BuildShipMesh()
    {
        var v = new List<Vector3>();
        var t = new List<int>();

        void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        void Quad(int a, int b, int c, int d) { Tri(a,b,c); Tri(a,c,d); }
        int V(float x, float y, float z) { v.Add(new UnityEngine.Vector3(x,y,z)); return v.Count-1; }

        // NARIZ
        int tip   = V( 0.00f,  0.00f,  3.20f);
        int n0L   = V(-0.08f,  0.06f,  2.60f);
        int n0R   = V( 0.08f,  0.06f,  2.60f);
        int n0BL  = V(-0.10f, -0.04f,  2.60f);
        int n0BR  = V( 0.10f, -0.04f,  2.60f);
        Tri(tip, n0R, n0L);
        Tri(tip, n0L, n0BL);
        Tri(tip, n0BR, n0R);
        Tri(tip, n0BL, n0BR);

        // COCKPIT
        int ckTL  = V(-0.22f,  0.16f,  2.20f);
        int ckTR  = V( 0.22f,  0.16f,  2.20f);
        int ckBL  = V(-0.24f, -0.08f,  2.20f);
        int ckBR  = V( 0.24f, -0.08f,  2.20f);
        int ckTop = V( 0.00f,  0.30f,  2.00f);
        Quad(n0L, ckTL, ckBL, n0BL);
        Quad(n0R, n0BR, ckBR, ckTR);
        Tri(n0L, n0R, ckTL);
        Tri(n0R, ckTR, ckTL);
        Tri(n0BL, n0BR, ckBL);
        Tri(n0BR, ckBR, ckBL);
        Tri(ckTL, ckTop, ckTR);

        // FUSELAGEM CENTRAL
        int fTL  = V(-0.36f,  0.18f,  1.00f);
        int fTR  = V( 0.36f,  0.18f,  1.00f);
        int fBL  = V(-0.36f, -0.14f,  1.00f);
        int fBR  = V( 0.36f, -0.14f,  1.00f);
        int fTop = V( 0.00f,  0.38f,  0.80f);
        Quad(ckTL, fTL, fBL, ckBL);
        Quad(ckTR, ckBR, fBR, fTR);
        Quad(ckTL, ckTR, fTR, fTL);
        Quad(ckBL, fBL, fBR, ckBR);
        Tri(fTL, fTop, fTR);
        Tri(ckTop, fTop, fTL);
        Tri(ckTop, fTR, fTop);

        // RAIZ ASAS
        int wRTL = V(-0.46f,  0.10f,  0.20f);
        int wRTR = V( 0.46f,  0.10f,  0.20f);
        int wRBL = V(-0.46f, -0.16f,  0.20f);
        int wRBR = V( 0.46f, -0.16f,  0.20f);
        int mTop = V( 0.00f,  0.42f,  0.20f);
        Quad(fTL, wRTL, wRBL, fBL);
        Quad(fTR, fBR, wRBR, wRTR);
        Quad(fTL, fTR, wRTR, wRTL);
        Quad(fBL, wRBL, wRBR, fBR);
        Tri(fTop, mTop, fTL);
        Tri(fTop, fTR, mTop);
        Tri(mTop, wRTL, fTL);
        Tri(mTop, fTR, wRTR);

        // CAUDA
        int tTL  = V(-0.30f,  0.14f, -1.60f);
        int tTR  = V( 0.30f,  0.14f, -1.60f);
        int tBL  = V(-0.30f, -0.12f, -1.60f);
        int tBR  = V( 0.30f, -0.12f, -1.60f);
        int tTop = V( 0.00f,  0.30f, -1.20f);
        int tFin = V( 0.00f,  0.26f, -1.60f);
        Quad(wRTL, tTL, tBL, wRBL);
        Quad(wRTR, wRBR, tBR, tTR);
        Quad(wRTL, wRTR, tTR, tTL);
        Quad(wRBL, tBL, tBR, wRBR);
        Tri(mTop, tTop, wRTL);
        Tri(mTop, wRTR, tTop);
        Tri(tTop, tFin, tTL);
        Tri(tTop, tTR, tFin);
        Quad(tTL, tTR, tBR, tBL);

        // ASA ESQUERDA
        int wLFront = V(-0.50f,  0.06f,  0.50f);
        int wLMid   = V(-1.80f, -0.04f, -0.20f);
        int wLTip   = V(-3.20f, -0.10f, -0.80f);
        int wLBack  = V(-0.50f, -0.16f, -1.20f);
        Tri(wRTL, wLFront, wLMid);
        Tri(wRTL, wLMid,   wLTip);
        Tri(wRTL, wLTip,   wLBack);
        Tri(wRTL, wLBack,  wRBL);
        Tri(wLFront, wRTL, wLMid);
        Tri(wLTip, wLMid, wLBack);

        // ASA DIREITA
        int wRFront = V( 0.50f,  0.06f,  0.50f);
        int wRMid   = V( 1.80f, -0.04f, -0.20f);
        int wRTip   = V( 3.20f, -0.10f, -0.80f);
        int wRBack  = V( 0.50f, -0.16f, -1.20f);
        Tri(wRTR, wRMid,   wRFront);
        Tri(wRTR, wRTip,   wRMid);
        Tri(wRTR, wRBR,    wRTip);
        Tri(wRTip, wRBR,   wRBack);
        Tri(wRFront, wRMid, wRTR);
        Tri(wRMid, wRTip,  wRBack);

        // NACELE ESQUERDO
        float nY = -0.04f, nR = 0.12f, nXL = -1.60f;
        int nLF0=V(nXL-nR,   nY,      0.60f); int nLF1=V(nXL,nY+nR, 0.60f);
        int nLF2=V(nXL+nR,   nY,      0.60f); int nLF3=V(nXL,nY-nR, 0.60f);
        int nLB0=V(nXL-nR*0.7f,nY,   -1.30f); int nLB1=V(nXL,nY+nR*0.7f,-1.30f);
        int nLB2=V(nXL+nR*0.7f,nY,   -1.30f); int nLB3=V(nXL,nY-nR*0.7f,-1.30f);
        int nLTip=V(nXL,nY,-1.60f); int nLNose=V(nXL,nY,0.90f);
        Tri(nLNose,nLF1,nLF0); Tri(nLNose,nLF2,nLF1); Tri(nLNose,nLF3,nLF2); Tri(nLNose,nLF0,nLF3);
        Quad(nLF0,nLF1,nLB1,nLB0); Quad(nLF1,nLF2,nLB2,nLB1);
        Quad(nLF2,nLF3,nLB3,nLB2); Quad(nLF3,nLF0,nLB0,nLB3);
        Tri(nLB0,nLB1,nLTip); Tri(nLB1,nLB2,nLTip); Tri(nLB2,nLB3,nLTip); Tri(nLB3,nLB0,nLTip);

        // NACELE DIREITO
        float nXR = 1.60f;
        int nRF0=V(nXR+nR,   nY,      0.60f); int nRF1=V(nXR,nY+nR, 0.60f);
        int nRF2=V(nXR-nR,   nY,      0.60f); int nRF3=V(nXR,nY-nR, 0.60f);
        int nRB0=V(nXR+nR*0.7f,nY,   -1.30f); int nRB1=V(nXR,nY+nR*0.7f,-1.30f);
        int nRB2=V(nXR-nR*0.7f,nY,   -1.30f); int nRB3=V(nXR,nY-nR*0.7f,-1.30f);
        int nRTip=V(nXR,nY,-1.60f); int nRNose=V(nXR,nY,0.90f);
        Tri(nRNose,nRF0,nRF1); Tri(nRNose,nRF1,nRF2); Tri(nRNose,nRF2,nRF3); Tri(nRNose,nRF3,nRF0);
        Quad(nRF0,nRB0,nRB1,nRF1); Quad(nRF1,nRB1,nRB2,nRF2);
        Quad(nRF2,nRB2,nRB3,nRF3); Quad(nRF3,nRB3,nRB0,nRF0);
        Tri(nRB1,nRB0,nRTip); Tri(nRB2,nRB1,nRTip); Tri(nRB3,nRB2,nRTip); Tri(nRB0,nRB3,nRTip);

        // DERIVA DORSAL
        int finBase=V(0.00f,0.38f,0.20f); int finApex=V(0.00f,0.80f,-0.30f);
        int finTrail=V(0.00f,0.26f,-1.40f); int finOff=V(0.04f,0.28f,-1.60f);
        Tri(finBase,finApex,finTrail); Tri(finApex,finOff,finTrail);

        // CANARDS
        int cdLRoot=V(-0.22f,-0.06f,1.90f); int cdLTip=V(-0.90f,-0.14f,1.30f); int cdLBack=V(-0.26f,-0.10f,1.40f);
        int cdRRoot=V( 0.22f,-0.06f,1.90f); int cdRTip=V( 0.90f,-0.14f,1.30f); int cdRBack=V( 0.26f,-0.10f,1.40f);
        Tri(cdLRoot,cdLTip,cdLBack);
        Tri(cdRRoot,cdRBack,cdRTip);

        var vArr = v.ToArray();
        var tArr = t.ToArray();
        var uvs  = new UnityEngine.Vector2[vArr.Length];
        for (int i = 0; i < vArr.Length; i++)
            uvs[i] = new UnityEngine.Vector2(
                Mathf.InverseLerp(-3.2f, 3.2f, vArr[i].x),
                Mathf.InverseLerp(-1.6f, 3.2f, vArr[i].z));

        Mesh mesh = new Mesh { name = "InterceptorAlpha_v3" };
        mesh.SetVertices(vArr);
        mesh.SetTriangles(tArr, 0);
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
