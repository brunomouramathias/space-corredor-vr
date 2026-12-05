using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Efeitos visuais gerados por código (materiais, malhas, linhas, explosões e faíscas).
/// Os materiais-base ficam em Assets/Resources/Combat para os shaders irem junto no APK.
/// </summary>
public static class CombatFx
{
    private static Material _unlitBase, _litBase, _lineMat;
    private static Mesh _sphere, _cube, _octa, _cylinder;
    private static readonly Dictionary<Color, Material> _unlitCache = new Dictionary<Color, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _unlitBase = null; _litBase = null; _lineMat = null;
        _sphere = null; _cube = null; _octa = null; _cylinder = null;
        _unlitCache.Clear();
    }

    // ─── Materiais ───────────────────────────────────────────────────────────
    private static Material UnlitBase
    {
        get
        {
            if (_unlitBase == null) _unlitBase = Resources.Load<Material>("Combat/FxUnlit");
            if (_unlitBase == null)
                _unlitBase = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
            return _unlitBase;
        }
    }

    public static Material LineMaterial
    {
        get
        {
            if (_lineMat == null) _lineMat = new Material(Shader.Find("Sprites/Default")) { name = "FxLine" };
            return _lineMat;
        }
    }

    public static Material Unlit(Color c)
    {
        if (_unlitCache.TryGetValue(c, out Material m) && m != null) return m;
        m = new Material(UnlitBase) { name = "FxUnlit" };
        SetColor(m, c);
        _unlitCache[c] = m;
        return m;
    }

    /// <summary>Material iluminado (rochas e peças metálicas), com um leve brilho próprio.</summary>
    public static Material Lit(Color color, Color emission)
    {
        if (_litBase == null) _litBase = Resources.Load<Material>("Combat/FxLit");
        Material m = _litBase != null
            ? new Material(_litBase)
            : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        SetColor(m, color);
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", Texture2D.whiteTexture);
        if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", Texture2D.whiteTexture);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
        return m;
    }

    public static void SetColor(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color"))     m.SetColor("_Color", c);
    }

    // ─── Malhas ──────────────────────────────────────────────────────────────
    private static Mesh Primitive(PrimitiveType type)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.SetActive(false);
        Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(go);
        return mesh;
    }

    public static Mesh SphereMesh   { get { if (_sphere == null)   _sphere   = Primitive(PrimitiveType.Sphere);   return _sphere; } }
    public static Mesh CubeMesh     { get { if (_cube == null)     _cube     = Primitive(PrimitiveType.Cube);     return _cube; } }
    public static Mesh CylinderMesh { get { if (_cylinder == null) _cylinder = Primitive(PrimitiveType.Cylinder); return _cylinder; } }

    public static Mesh OctaMesh
    {
        get
        {
            if (_octa == null) _octa = Faceted(OctaVerts(1f), OctaTris(), 0f);
            return _octa;
        }
    }

    private static Vector3[] OctaVerts(float r) => new[]
    {
        new Vector3(0, r, 0), new Vector3(0, -r, 0), new Vector3(r, 0, 0),
        new Vector3(-r, 0, 0), new Vector3(0, 0, r), new Vector3(0, 0, -r),
    };

    private static int[] OctaTris() => new[]
    {
        0,4,2,  0,2,5,  0,5,3,  0,3,4,
        1,2,4,  1,5,2,  1,3,5,  1,4,3,
    };

    /// <summary>Rocha irregular (octaedro subdividido e deformado), com faces planas.</summary>
    public static Mesh RockMesh(float radius)
    {
        var verts = new List<Vector3>(OctaVerts(1f));
        var tris  = new List<int>(OctaTris());
        for (int pass = 0; pass < 2; pass++)
        {
            var cache = new Dictionary<long, int>();
            var next = new List<int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cache.TryGetValue(key, out int i)) return i;
                verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
                cache[key] = verts.Count - 1;
                return verts.Count - 1;
            }
            for (int t = 0; t < tris.Count; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                next.AddRange(new[] { a, ab, ca,  ab, b, bc,  ca, bc, c,  ab, bc, ca });
            }
            tris = next;
        }
        for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized * radius * Random.Range(0.72f, 1.18f);
        return Faceted(verts.ToArray(), tris.ToArray(), 1f);
    }

    private static Mesh Faceted(Vector3[] v, int[] t, float uv)
    {
        var verts = new Vector3[t.Length];
        var uvs   = new Vector2[t.Length];
        var tris  = new int[t.Length];
        for (int i = 0; i < t.Length; i++) { verts[i] = v[t[i]]; uvs[i] = new Vector2(uv, uv) * 0.5f; tris[i] = i; }
        var mesh = new Mesh { name = "FxFaceted" };
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ─── Peças e linhas ──────────────────────────────────────────────────────
    public static GameObject Part(string name, Transform parent, Mesh mesh, Color color, Vector3 localPos, Vector3 scale)
        => Part(name, parent, mesh, Unlit(color), localPos, scale);

    public static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Vector3 scale)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    public static LineRenderer Line(string name, Transform parent, int points, float width, Color color, bool loop, bool worldSpace)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = worldSpace;
        lr.loop = loop;
        lr.positionCount = points;
        lr.startWidth = lr.endWidth = width;
        lr.sharedMaterial = LineMaterial;
        lr.startColor = lr.endColor = color;
        lr.shadowCastingMode = ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    public static LineRenderer Circle(string name, Transform parent, float radius, float width, Color color, int segments = 28)
    {
        LineRenderer lr = Line(name, parent, segments, width, color, true, false);
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
        }
        return lr;
    }

    // ─── Explosões e faíscas ─────────────────────────────────────────────────
    public static void Explosion(Vector3 rel, float size, Color color)
        => new GameObject("FxExplosion").AddComponent<FxExplosion>().Init(rel, size, color, true);

    public static void Spark(Vector3 rel, Color color, float size = 0.35f)
        => new GameObject("FxSpark").AddComponent<FxExplosion>().Init(rel, size, color, false);
}

/// <summary>Bola de fogo + onda de choque + estilhaços, acompanhando o voo da nave.</summary>
public class FxExplosion : MonoBehaviour
{
    private Vector3 _rel;
    private float _size, _t, _duration;
    private Transform _core, _flash;
    private LineRenderer _ring;
    private Transform[] _debris;
    private Vector3[] _velocity;
    private Color _color;

    public void Init(Vector3 rel, float size, Color color, bool withDebris)
    {
        _rel = rel; _size = size; _color = color;
        _duration = withDebris ? 0.35f + 0.1f * Mathf.Min(size, 6f) : 0.14f;
        transform.position = CombatWorld.ToWorld(rel);

        _core  = CombatFx.Part("Core", transform, CombatFx.SphereMesh, color * 1.8f, Vector3.zero, Vector3.zero).transform;
        if (!withDebris) { _core.localScale = Vector3.one * size; return; }

        _flash = CombatFx.Part("Flash", transform, CombatFx.SphereMesh, new Color(3f, 2.6f, 1.8f), Vector3.zero, Vector3.zero).transform;
        _ring  = CombatFx.Circle("Shockwave", transform, 1f, 0.08f, color);

        int n = Mathf.Clamp(Mathf.RoundToInt(5 + size * 3f), 6, 22);
        _debris = new Transform[n];
        _velocity = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            Color c = i % 3 == 0 ? new Color(0.35f, 0.35f, 0.4f) : color * 1.5f;
            _debris[i] = CombatFx.Part("Debris", transform, CombatFx.CubeMesh, c, Vector3.zero, Vector3.one * 0.12f * size).transform;
            _debris[i].localRotation = Random.rotation;
            _velocity[i] = Random.onUnitSphere * Random.Range(2.5f, 6f) * Mathf.Sqrt(size);
        }
    }

    void Update()
    {
        _t += Time.deltaTime / _duration;
        if (_t >= 1f) { Destroy(gameObject); return; }

        _rel.z -= 2f * Time.deltaTime;
        transform.position = CombatWorld.ToWorld(_rel);

        if (_debris == null) { _core.localScale = Vector3.one * _size * (1f - _t); return; }

        _core.localScale  = Vector3.one * Mathf.Sin(Mathf.Clamp01(_t * 1.6f) * Mathf.PI) * _size * 0.85f;
        _flash.localScale = Vector3.one * Mathf.Max(0f, 1f - _t * 3f) * _size * 1.1f;

        _ring.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, _size * 1.6f, Mathf.Sqrt(_t));
        Color rc = _color; rc.a = 1f - _t;
        _ring.startColor = _ring.endColor = rc;

        for (int i = 0; i < _debris.Length; i++)
        {
            _debris[i].localPosition += _velocity[i] * Time.deltaTime;
            _debris[i].localScale = Vector3.one * 0.12f * _size * (1f - _t);
            _debris[i].Rotate(200f * Time.deltaTime, 310f * Time.deltaTime, 0f);
        }
    }
}
