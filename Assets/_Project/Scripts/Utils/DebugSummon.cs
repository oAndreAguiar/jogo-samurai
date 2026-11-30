using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Atalhos de teste: J chama o Oni Alfa e K chama o Boss 1 (também por botões na tela).
/// Se ele já estiver em campo, apertar de novo mata ele.
/// Ferramenta de desenvolvimento: tirar antes de publicar.
/// </summary>
public class DebugSummon : MonoBehaviour
{
    [SerializeField] private HordeSpawner spawner;
    [SerializeField] private EnemyData alpha;
    [SerializeField] private EnemyData boss;
    [SerializeField] private Button alphaButton;
    [SerializeField] private Button bossButton;

    private Enemy alphaInstance;
    private Enemy bossInstance;

    private void Awake()
    {
        alphaButton.onClick.AddListener(ToggleAlpha);
        bossButton.onClick.AddListener(ToggleBoss);
    }

    private void Update()
    {
        if (Keyboard.current == null || Time.timeScale <= 0f)
        {
            return;
        }
        if (Keyboard.current.jKey.wasPressedThisFrame) ToggleAlpha();
        if (Keyboard.current.kKey.wasPressedThisFrame) ToggleBoss();
    }

    public void ToggleAlpha()
    {
        alphaInstance = Toggle(alphaInstance, alpha);
    }

    public void ToggleBoss()
    {
        bossInstance = Toggle(bossInstance, boss);
    }

    // Em campo: mata. Fora de campo: chama (fora da tela, como os outros).
    private Enemy Toggle(Enemy current, EnemyData data)
    {
        if (Time.timeScale <= 0f)
        {
            return current;
        }
        // O pool reaproveita inimigos: confere se ainda é o mesmo
        if (current != null && current.IsAlive && current.Data == data)
        {
            spawner.DamageEnemy(current, current.CurrentHealth + 1f);
            return null;
        }
        // Nasce perto, na frente do jogador (dentro da tela), para o teste ser imediato
        Enemy enemy = spawner.SpawnSpecific(data);
        Vector3 near = spawner.Player.position + new Vector3(Random.Range(-3f, 3f), 0f, 6f);
        near.y = spawner.SampleGroundHeight(near);
        enemy.GroundPosition = near;
        return enemy;
    }
}
