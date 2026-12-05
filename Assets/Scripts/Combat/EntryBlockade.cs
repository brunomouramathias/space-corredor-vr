using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// =========================================================================================
/// BLOQUEIO DA ENTRADA (EntryBlockade)
/// =========================================================================================
/// O motivo da primeira luta: um esquadrão fecha o túnel e o percurso só começa depois que as
/// cinco naves forem destruídas.
///   - surgem no fundo e formam uma fileira (escudos ligados, sem atirar);
///   - saem uma a uma; o primeiro tiro só vem depois de um respiro;
///   - atira UMA de cada vez, com aviso longo; quando restam duas, o tiro vem em dupla.
/// =========================================================================================
/// </summary>
public class EntryBlockade : MonoBehaviour
{
    private const float RowZ           = 16f;
    private const float RowY           = 0.6f;
    private const float RowSpacing     = 2.7f;
    private const float ArrivalTime    = 2.2f;
    private const float RowTime        = 3.4f;   // quanto a fileira fica formada
    private const float BreakGap       = 0.9f;   // intervalo entre uma saída e outra
    private const float FirstShotDelay = 2.4f;   // respiro depois que a primeira sai

    private struct Member
    {
        public readonly string model, label;
        public readonly float size, radius;
        public readonly int hp, score;

        public Member(string model, string label, float size, int hp, float radius, int score)
        {
            this.model = model; this.label = label; this.size = size;
            this.hp = hp; this.radius = radius; this.score = score;
        }
    }

    // Da esquerda para a direita na fileira
    private static readonly Member[] Squad =
    {
        new Member("Fighter",    "CAÇA",          3.4f, 4, 1.35f, 250),
        new Member("Drone",      "INTERCEPTADOR", 2.5f, 3, 1.2f, 150),
        new Member("Bomber",     "BOMBARDEIRO",   2.8f, 5, 1.4f,  300),
        new Member("Boss",       "ESCOLTA ELITE", 2.7f, 4, 1.35f, 300),
        new Member("Mothership", "CRUZADOR",      3.5f, 4, 1.35f, 250),
    };

    private readonly List<EscortShip> _ships = new List<EscortShip>();
    private float _time;
    private float _breakTimer  = ArrivalTime + 0.4f + RowTime;
    private float _attackTimer = FirstShotDelay;
    private bool _engaged, _finished;
    private EscortShip _lastShooter;

    public int Total => Squad.Length;

    public int Remaining
    {
        get
        {
            int n = 0;
            foreach (var s in _ships)
                if (s != null && !s.IsDead) n++;
            return n;
        }
    }

    public static EntryBlockade Create()
    {
        var blockade = new GameObject("BloqueioDaEntrada").AddComponent<EntryBlockade>();
        blockade.SpawnSquad();
        return blockade;
    }

    private void SpawnSquad()
    {
        for (int i = 0; i < Squad.Length; i++)
        {
            Member m = Squad[i];
            var go = new GameObject("Bloqueio_" + m.model);
            go.tag = "Enemy";
            if (!EnemyModel.TryAttach(go, m.model, m.size)) go.AddComponent<ProceduralEnemyMesh>().Build();

            float x = (i - (Squad.Length - 1) * 0.5f) * RowSpacing;
            var ship = go.AddComponent<EscortShip>();
            ship.maxHP        = m.hp;
            ship.scoreValue   = m.score;
            ship.displayName  = m.label;
            ship.hitRadius    = m.radius;
            ship.bulletSpeed  = 21f;
            ship.origin        = new Vector3(x * 0.1f, RowY, 80f);
            ship.formationSlot = new Vector3(x, RowY, RowZ);
            ship.arrivalTime   = ArrivalTime;
            ship.arrivalDelay  = Mathf.Abs(x) * 0.09f;      // a do meio chega primeiro
            ship.Initialize();
            _ships.Add(ship);
        }
    }

    void Update()
    {
        if (_finished || !CombatWorld.Running) return;
        float dt = Time.deltaTime;
        _time += dt;

        _ships.RemoveAll(s => s == null || s.IsDead);
        if (_ships.Count == 0)
        {
            _finished = true;
            PhaseDirector.Instance?.OnBlockadeCleared();
            return;
        }

        // Saem da fileira uma de cada vez, da esquerda para a direita
        _breakTimer -= dt;
        if (_breakTimer <= 0f)
        {
            EscortShip next = _ships.Find(s => s.State != EscortShip.Mode.Duel);
            if (next != null)
            {
                next.BreakFormation();
                _breakTimer = BreakGap;
                if (!_engaged)
                {
                    _engaged = true;
                    PhaseHud.Instance?.ShowPopup("ELAS SAÍRAM DA FILEIRA: ATIRE!", new Color(1f, 0.5f, 0.2f), 2.2f);
                    CombatAudio.Alarm();
                }
            }
        }

        if (!_engaged) return;
        _attackTimer -= dt;
        if (_attackTimer > 0f || _ships.Exists(s => s.IsAttacking)) return;

        EscortShip shooter = PickShooter();
        if (shooter != null && shooter.TryAttack(_ships.Count <= 2))
        {
            _lastShooter = shooter;
            _attackTimer = ShotInterval();
        }
    }

    private EscortShip PickShooter()
    {
        List<EscortShip> ready = _ships.FindAll(s => s.CanAttack);
        if (ready.Count > 1) ready.Remove(_lastShooter);
        return ready.Count == 0 ? null : ready[Random.Range(0, ready.Count)];
    }

    /// <summary>Segundos entre o começo de um ataque e o do próximo.</summary>
    private float ShotInterval()
    {
        float interval = Mathf.Lerp(2.5f, 3.4f, Mathf.InverseLerp(1f, Squad.Length, _ships.Count));
        if (_time > 50f) interval -= 0.4f;              // demorou: o esquadrão aperta o cerco
        return interval * CombatWorld.FireDelay;
    }

    /// <summary>Remove o esquadrão sem dar pontos (usado pelos testes do editor).</summary>
    public void Abort()
    {
        _finished = true;
        foreach (var s in _ships)
            if (s != null) Destroy(s.gameObject);
        _ships.Clear();
        Destroy(gameObject);
    }
}
