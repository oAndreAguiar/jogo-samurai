using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Atalhos de teste: J chama o Oni Alfa, K chama o Boss 1 e L chama a Gueixa (boss da fase 2; apertar de novo deixa com 50% da vida e o 3º aperto mata) (também por botões na tela).
/// Se ele já estiver em campo, apertar de novo mata ele.
/// Ferramenta de desenvolvimento: só existe no editor e na build de diagnóstico.
/// Na build normal (Steam) o objeto se desliga sozinho, com os botões.
/// </summary>
public class DebugSummon : MonoBehaviour
{
    [SerializeField] private HordeSpawner spawner;
    [SerializeField] private EnemyData alpha;
    [SerializeField] private EnemyData boss;
    [SerializeField] private EnemyData geisha;
    [SerializeField] private Button alphaButton;
    [SerializeField] private Button bossButton;
    [SerializeField] private Button geishaButton;

    private Enemy alphaInstance;
    private Enemy bossInstance;
    private Enemy geishaInstance;

    private void Awake()
    {
        // Debug.isDebugBuild é verdadeiro no editor e na build de diagnóstico
        if (!Debug.isDebugBuild)
        {
            gameObject.SetActive(false);
            return;
        }
        alphaButton.onClick.AddListener(ToggleAlpha);
        bossButton.onClick.AddListener(ToggleBoss);
        if (geishaButton != null) geishaButton.onClick.AddListener(ToggleGeisha);
    }

    private void Update()
    {
        if (Keyboard.current == null || Time.timeScale <= 0f)
        {
            return;
        }
        if (Keyboard.current.jKey.wasPressedThisFrame) ToggleAlpha();
        if (Keyboard.current.kKey.wasPressedThisFrame) ToggleBoss();
        if (Keyboard.current.lKey.wasPressedThisFrame) ToggleGeisha();
    }

    public void ToggleAlpha()
    {
        alphaInstance = Toggle(alphaInstance, alpha);
    }

    public void ToggleBoss()
    {
        bossInstance = Toggle(bossInstance, boss);
    }

    public void ToggleGeisha()
    {
        if (geisha != null) geishaInstance = Toggle(geishaInstance, geisha, true);
    }

    // Em campo: mata. Fora de campo: chama (fora da tela, como os outros).
    // halfFirst: o 2º aperto deixa com metade da vida (para ver a segunda fase) e só o 3º mata.
    private Enemy Toggle(Enemy current, EnemyData data, bool halfFirst = false)
    {
        if (Time.timeScale <= 0f)
        {
            return current;
        }
        // O pool reaproveita inimigos: confere se ainda é o mesmo
        if (current != null && current.IsAlive && current.Data == data)
        {
            float half = current.MaxHealth * 0.5f;
            if (halfFirst && current.CurrentHealth > half)
            {
                spawner.DamageEnemy(current, current.CurrentHealth - half + 1f);
                return current;
            }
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
