using UnityEngine;

/// <summary>
/// Linhas de velocidade estilo "warp" — partículas longas disparadas da câmera para trás.
/// Configurado via código quando o Particle System está em modo Stretch Billboards.
/// </summary>
public class WarpSpeedLines : MonoBehaviour
{
    public ParticleSystem warpParticles;
    private ShipFlightController _ship;

    void Start()
    {
        _ship = FindAnyObjectByType<ShipFlightController>();
    }

    void Update()
    {
        if (warpParticles == null) return;

        bool waiting = GameManager.Instance != null && GameManager.Instance.WaitingToStart;

        var emission = warpParticles.emission;
        if (waiting)
        {
            // Durante o menu: emite partículas de warp com velocidade baixa para efeito visual de corredor espacial
            emission.rateOverTime = 40f;
            var main = warpParticles.main;
            main.simulationSpeed = 0.6f;
        }
        else
        {
            if (_ship == null) return;
            float rate = Mathf.Lerp(5f, 80f, _ship.CurrentSpeed / 80f);
            emission.rateOverTime = rate;
            var main = warpParticles.main;
            main.simulationSpeed = 1f + (_ship.IsBoosting ? 2f : 0f);
        }
    }
}
