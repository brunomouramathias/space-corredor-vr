using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// =========================================================================================
/// MINA EXPLOSIVA (BossMine)
/// =========================================================================================
/// Largada pelo Bombardeiro e pelo Boss Dreadnought.
/// Fica parada no ar por 'lifetime' segundos piscando (vermelho → cada vez mais rápido),
/// depois explode verificando o raio. Dano: 1 vida do jogador.
/// =========================================================================================
/// </summary>
public class BossMine : MonoBehaviour
{
    [Header("Configuração")]
    public float lifetime    = 4.0f;   // segundos até a explosão
    public float blastRadius = 2.5f;   // raio de dano

    private float    _timer;
    private Renderer _rend;

    // ─── Init ──────────────────────────────────────────────────────────────────
    void Start()
    {
        _rend = GetComponent<Renderer>();
        StartCoroutine(BlinkRoutine());
    }

    // ─── Countdown ─────────────────────────────────────────────────────────────
    void Update()
    {
        _timer += Time.deltaTime;
        if (_timer >= lifetime)
            Explode();
    }

    // ─── Detonação segura ao ser alvejada pelo jogador ───────────────────────
    public void ExplodeSafely()
    {
        GameManager.Instance?.OnEnemyKilled();
        Destroy(gameObject);
    }

    // ─── Explosão ──────────────────────────────────────────────────────────────
    void Explode()
    {
        // Verifica se jogador está no raio de blast
        var player = GameObject.FindWithTag("Player");
        if (player != null && Vector3.Distance(transform.position, player.transform.position) <= blastRadius)
            GameManager.Instance?.OnShipCollision();

        // Flash visual simples: escala rápida antes de destruir
        transform.localScale = Vector3.one * 1.8f;

        Destroy(gameObject, 0.05f);
    }

    // ─── Pisca (acelera conforme se aproxima da explosão) ─────────────────────
    IEnumerator BlinkRoutine()
    {
        while (_timer < lifetime)
        {
            float progress   = _timer / lifetime;
            float interval   = Mathf.Lerp(0.5f, 0.06f, progress); // começa lento, termina rápido
            if (_rend) _rend.enabled = !_rend.enabled;
            yield return new WaitForSeconds(interval);
        }
        if (_rend) _rend.enabled = true;
    }

    // ─── Factory: cria mina proceduralmente em runtime ─────────────────────────
    public static GameObject CreateMineAt(Vector3 position, float lifetime = 4f)
    {
        var go = new GameObject("EnemyMine");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * 0.55f;

        // Mesh: octaedro (forma de losango 3D)
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = CreateOctahedronMesh(1.0f);

        var mr = go.AddComponent<MeshRenderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = Color.red;
        mat.SetColor("_EmissionColor", Color.red * 3f);
        mat.EnableKeyword("_EMISSION");
        mr.sharedMaterial = mat;

        // Collider
        var sphere = go.AddComponent<SphereCollider>();
        sphere.radius    = 0.9f;
        sphere.isTrigger = true;

        // Comportamento
        var mine      = go.AddComponent<BossMine>();
        mine.lifetime = lifetime;

        return go;
    }

    // ─── Octaedro de 6 vértices e 8 faces ────────────────────────────────────
    static Mesh CreateOctahedronMesh(float r)
    {
        var verts = new Vector3[]
        {
            new( 0,  r,  0),  // 0 top
            new( 0, -r,  0),  // 1 bottom
            new( r,  0,  0),  // 2 right
            new(-r,  0,  0),  // 3 left
            new( 0,  0,  r),  // 4 front
            new( 0,  0, -r),  // 5 back
        };
        var tris = new int[]
        {
            0,4,2,  0,2,5,  0,5,3,  0,3,4,
            1,2,4,  1,5,2,  1,3,5,  1,4,3,
        };
        var mesh = new Mesh { name = "MineOctahedron" };
        mesh.vertices  = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        return mesh;
    }
}
