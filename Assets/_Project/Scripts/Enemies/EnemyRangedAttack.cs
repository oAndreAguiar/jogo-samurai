using UnityEngine;

/// <summary>
/// Ataque à distância de um inimigo (ex.: o Kage-Oni arremessa a lanterna em chamas).
/// O inimigo para, toca a animação de arremesso e, num quadro escolhido, solta o projétil
/// na direção em que o jogador estava. O projétil explode ao chegar (ou ao bater no jogador).
/// Ligue no campo "rangedAttack" do EnemyData.
/// </summary>
[CreateAssetMenu(menuName = "JogoJapones/Enemy Ranged Attack", fileName = "EnemyRangedAttack")]
public class EnemyRangedAttack : ScriptableObject
{
    [Header("Quando atacar")]
    [Tooltip("Tempo entre um arremesso e outro, em segundos.")]
    public float interval = 4f;

    [Tooltip("Espera antes do primeiro arremesso depois de nascer.")]
    public float firstDelay = 2f;

    [Tooltip("Só arremessa se o jogador estiver pelo menos a esta distância (perto, ele prefere bater).")]
    public float minRange = 4f;

    [Tooltip("Distância máxima do arremesso, em metros.")]
    public float maxRange = 16f;

    [Header("Animação do inimigo")]
    [Tooltip("Animação do arremesso (toca uma vez; o inimigo fica parado enquanto isso).")]
    public SpriteClip throwClip;

    [Tooltip("Em qual quadro da animação o projétil sai da mão (0 = primeiro).")]
    public int releaseFrame = 3;

    [Header("Projétil")]
    public SpriteClip projectileClip;

    [Tooltip("Tamanho do sprite do projétil (1 = normal).")]
    public float projectileScale = 1f;

    [Tooltip("Velocidade do projétil em metros por segundo. O jogador anda a 5.")]
    public float projectileSpeed = 11f;

    [Tooltip("Altura de onde o projétil sai, em relação ao chão (metros).")]
    public float launchHeight = 1.6f;

    [Tooltip("Distância para o projétil acertar o jogador no meio do caminho.")]
    public float hitRadius = 0.7f;

    [Header("Explosão")]
    public SpriteClip explosionClip;

    [Tooltip("Tamanho do sprite da explosão (1 = normal).")]
    public float explosionScale = 1f;

    [Tooltip("Raio do dano da explosão, em metros.")]
    public float explosionRadius = 1.6f;

    [Tooltip("Dano da explosão no jogador.")]
    public float damage = 30f;

    [Header("Segunda fase (leque de projéteis)")]
    [Tooltip("Abaixo desta fração de vida entra na segunda fase (0 = não tem segunda fase).")]
    [Range(0f, 1f)]
    public float phase2HealthFraction = 0.5f;

    [Tooltip("Quantos projéteis por arremesso na segunda fase.")]
    public int phase2Count = 5;

    [Tooltip("Abertura total do leque, em graus (as brechas entre eles servem para desviar).")]
    public float phase2SpreadAngle = 120f;

    [Tooltip("Multiplicador da velocidade de andar na segunda fase (1 = igual).")]
    public float phase2SpeedMultiplier = 1.6f;

    [Tooltip("Tempo piscando ao entrar na segunda fase (aviso), em segundos.")]
    public float phase2SignalTime = 0.8f;
}
