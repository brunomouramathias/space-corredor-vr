using UnityEngine;

/// <summary>
/// Gerenciador de dificuldade progressiva: escala todos os parâmetros
/// de jogo conforme o progresso (0..1) do jogador no corredor.
/// Rebalanceado: obstáculos mais agressivos desde o início,
/// velocidade mínima não-zero e anti-hack de centro ativo desde 0%.
/// </summary>
public static class DifficultyManager
{
    // ─── Curvas de dificuldade (avaliadas por progresso 0..1) ─────────────────

    /// Intervalo base entre ondas (m). Maior no início, diminui com progress.
    public static float SpawnInterval(float progress)
        => Mathf.Lerp(5.0f, 1.5f, Mathf.Pow(progress, 0.65f)) * CombatWorld.SpawnGap;

    /// Obstáculos por onda. Começa com 1 e chega a 3 no final.
    public static int ObstaclesPerWave(float progress)
        => Mathf.Min(CombatWorld.MaxPerWave, Mathf.RoundToInt(Mathf.Lerp(1f, 3f, Mathf.Pow(progress, 0.8f))));

    /// Velocidade dos obstáculos em direção ao jogador.
    /// Começa em 5 u/s e escala até 24 u/s no final (sempre deixando tempo de reação).
    public static float ObstacleSpeed(float progress)
        => Mathf.Lerp(5f, 24f, Mathf.Pow(progress, 0.8f)) * CombatWorld.ObstacleScale;

    /// Chance de anel de pontuação.
    public static float RingChance(float progress)
        => Mathf.Lerp(0.30f, 0.12f, progress);

    /// Chance de esfera (mais difícil de desviar).
    public static float SphereChance(float progress)
        => Mathf.Lerp(0.15f, 0.45f, Mathf.Pow(progress, 0.60f));

    /// Chance de padrão agressivo (CenterBlock, etc.).
    /// Só começa após 30% do corredor e chega a 45% no final.
    public static float CenterSweepChance(float progress)
        => progress < 0.30f ? 0f : Mathf.Lerp(0.05f, 0.45f, Mathf.Pow((progress - 0.30f) / 0.70f, 0.6f));

    /// Raio mínimo relativo do spawn (0 = sem qualquer zona segura, centro é alvo direto).
    public static float MinRadiusFraction(float progress)
        => 0.0f;
}

