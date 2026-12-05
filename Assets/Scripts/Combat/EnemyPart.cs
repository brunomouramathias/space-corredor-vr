using System.Collections.Generic;
using UnityEngine;

/// <summary>Ponto fraco de um chefe grande (torreta ou núcleo). Cada um tem a própria vida.</summary>
public class EnemyPart : MonoBehaviour, ICombatTarget
{
    public MothershipController owner;
    public bool  isCore;
    public int   hp, maxHP;
    public float radius = 1f;

    private readonly List<Material> _materials = new List<Material>();
    private readonly List<Color> _colors = new List<Color>();
    private float _flash;
    private bool _lit;

    public bool    Destroyed    => hp <= 0;
    public bool    IsTargetable => !Destroyed && owner != null && !owner.IsDead;
    public bool    IsAimable    => IsTargetable && owner.IsPartVulnerable(this);
    public Vector3 Rel          => owner != null ? owner.Rel + (transform.position - owner.transform.position) : Vector3.zero;
    public Vector3 RelVelocity  => owner != null ? owner.RelVelocity : Vector3.zero;
    public float   HitRadius    => radius;

    void OnEnable()  { if (!CombatWorld.Targets.Contains(this)) CombatWorld.Targets.Add(this); }
    void OnDisable() => CombatWorld.Targets.Remove(this);

    /// <summary>Guarda os materiais próprios da peça para piscar quando atingida.</summary>
    public void CacheMaterials()
    {
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (r is LineRenderer) continue;
            var m = r.material;
            _materials.Add(m);
            _colors.Add(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white);
        }
    }

    public void Flash() => _flash = 0.08f;

    public void TakeDamage(int amount) => owner?.OnPartHit(this, amount);

    void Update()
    {
        _flash -= Time.deltaTime;
        bool on = _flash > 0f;
        if (on == _lit) return;
        _lit = on;
        for (int i = 0; i < _materials.Count; i++)
            if (_materials[i] != null) CombatFx.SetColor(_materials[i], on ? new Color(3f, 3f, 3f) : _colors[i]);
    }
}
