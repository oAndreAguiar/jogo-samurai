using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Monta a rajada de vento da Gueixa (boss da 2ª região):
/// fatia o vento (recortado do próprio ataque com leque da folha dela), cria o asset do ataque
/// e liga no Boss_Geisha. Usa o mesmo EnemyRangedAttackSystem do Kage-Oni (já está na cena).
/// Ela luta de longe: mantém uns 9 m do jogador e recua se ele chegar perto.
/// Segunda fase (abaixo de 50% da vida): leque de 5 rajadas (120°), igual ao Boss 1, e ela passa a correr.
/// Menu: JogoJapones > Setup > Rajada de vento da gueixa
/// </summary>
public static class GeishaWindSetup
{
    private const string Root = "Assets/_Project";
    private const string AttackPath = Root + "/ScriptableObjects/Enemies/Animations/Boss_Geisha_Wind.asset";

    [MenuItem("JogoJapones/Setup/Rajada de vento da gueixa")]
    public static void Setup()
    {
        // FX_WindGust.png: 4 quadros de 96x72 (2 da rajada voando, 2 dela se desfazendo)
        Sprite[] wind = BossRangedSetup.Slice("FX_WindGust", 96, 72, 56f, new Vector2(0.5f, 0.5f));

        EnemyData geisha = AssetDatabase.LoadAssetAtPath<EnemyData>(Root + "/ScriptableObjects/Enemies/Boss_Geisha.asset");

        EnemyRangedAttack attack = AssetDatabase.LoadAssetAtPath<EnemyRangedAttack>(AttackPath);
        if (attack == null)
        {
            attack = ScriptableObject.CreateInstance<EnemyRangedAttack>();
            AssetDatabase.CreateAsset(attack, AttackPath);
        }

        attack.interval = 2.5f;
        attack.firstDelay = 2f;
        attack.minRange = 0f; // ataca até de perto
        attack.maxRange = 20f;

        // A animação é o próprio ataque com leque; o vento sai no 4º quadro (o maior)
        attack.throwClip = geisha.animations.attack;
        attack.releaseFrame = 3;

        attack.projectileClip = new SpriteClip { frames = wind.Take(2).ToArray(), fps = 8f, loop = true };
        attack.projectileScale = 2f;
        attack.projectileSpeed = 11f;
        attack.launchHeight = 1.6f;
        attack.hitRadius = 1f;

        attack.explosionClip = new SpriteClip { frames = wind.Skip(2).ToArray(), fps = 8f, loop = false };
        attack.explosionScale = 2f;
        attack.explosionRadius = 1.6f;
        attack.damage = 25f;

        attack.phase2HealthFraction = 0.5f;
        attack.phase2Count = 5;
        attack.phase2SpreadAngle = 120f; // igual ao leque de lanternas do Kage-Oni
        attack.phase2SpeedMultiplier = 1.6f; // acima de 1.2: toca a corrida/deslize
        attack.phase2SignalTime = 0.8f;
        EditorUtility.SetDirty(attack);

        geisha.rangedAttack = attack;
        geisha.healthBarHeight = 1.5f; // barra de vida logo acima da cabeça
        geisha.keepDistance = 9f;      // luta de longe: mantém distância e recua
        EditorUtility.SetDirty(geisha);
        AssetDatabase.SaveAssets();

        Debug.Log("[GeishaWindSetup] Rajada de vento da gueixa pronta.");
    }
}
