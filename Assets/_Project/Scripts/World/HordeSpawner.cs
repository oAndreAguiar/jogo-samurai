using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Faz nascer a horda ao redor do jogador, sempre fora da tela.
/// O ritmo aumenta com o tempo e, de tempos em tempos, vem uma onda maior.
/// Os inimigos são reaproveitados com ObjectPool (nada de Instantiate/Destroy durante o jogo).
/// </summary>
public class HordeSpawner : MonoBehaviour
{
    [SerializeField] private HordeSettings settings;
    [SerializeField] private Transform player;

    [Tooltip("Camadas consideradas chão (para os inimigos nascerem em cima dos blocos).")]
    [SerializeField] private LayerMask groundMask = ~0;

    [Tooltip("Metade do tamanho do mapa em metros: inimigos não nascem fora dele.")]
    [SerializeField] private float mapHalfSize = 48f;

    [Tooltip("Opcional: material dos sprites dos inimigos (ex.: PixelSprite, com luz e sombra). Vazio = sprite padrão.")]
    [SerializeField] private Material enemyMaterial;

    // Avisos para outros sistemas (combate, contadores, etc.)
    public event Action<Enemy> EnemySpawned;
    public event Action<Enemy> EnemyDespawned;
    public event Action<int> WaveStarted;
    // Inimigo levou dano: (inimigo, dano, morreu com esse golpe?)
    public event Action<Enemy, float, bool> EnemyDamaged;
    // Inimigo morreu (antes de voltar para o pool)
    public event Action<Enemy> EnemyKilled;

    public int KillCount { get; private set; }

    // Multiplicador de vida dos inimigos (zonas mais avançadas são mais fortes)
    public float HealthMultiplier { get; private set; } = 1f;

    // Desligado, não nascem inimigos comuns (ex.: transição entre zonas)
    public bool SpawningEnabled { get; set; } = true;

    public IReadOnlyList<Enemy> ActiveEnemies => activeEnemies;
    public HordeSettings Settings => settings;
    public Transform Player => player;
    public float ElapsedTime { get; private set; }
    public int WaveIndex { get; private set; }

    private readonly List<Enemy> activeEnemies = new List<Enemy>();
    // Inimigos mortos tocando a animação de morte (já fora de activeEnemies)
    private readonly List<Enemy> dyingEnemies = new List<Enemy>();
    private ObjectPool<Enemy> pool;
    private Transform poolRoot;
    private Camera mainCamera;
    private float spawnAccumulator;
    private float nextWaveTime;
    private float totalWeight;

    private void Awake()
    {
        poolRoot = new GameObject("Enemies").transform;
        pool = new ObjectPool<Enemy>(
            CreateEnemy,
            enemy => enemy.gameObject.SetActive(true),
            enemy => enemy.gameObject.SetActive(false),
            enemy => Destroy(enemy.gameObject),
            collectionCheck: false,
            defaultCapacity: settings.poolPrewarm,
            maxSize: settings.maxAlive * 2);

        Prewarm();
        Configure(settings, 1f);
    }

    /// <summary>
    /// Troca o balanceamento da horda (nova zona) e zera tempo e ondas.
    /// O tamanho do pool continua o da configuração inicial.
    /// </summary>
    public void Configure(HordeSettings newSettings, float healthMultiplier)
    {
        settings = newSettings;
        HealthMultiplier = healthMultiplier;
        ElapsedTime = 0f;
        WaveIndex = 0;
        spawnAccumulator = 0f;
        nextWaveTime = settings.waveInterval;
        totalWeight = 0f;
        foreach (EnemyData data in settings.enemyTypes)
        {
            totalWeight += data.spawnWeight;
        }
    }

    /// <summary>Faz nascer um inimigo específico fora da tela (elites, guardiões). Ignora o limite.</summary>
    public Enemy SpawnSpecific(EnemyData data)
    {
        Vector3 position = FindSpawnPosition(UnityEngine.Random.Range(0f, 360f));
        Enemy enemy = pool.Get();
        enemy.Spawn(data, position, HealthMultiplier);
        enemy.ActiveIndex = activeEnemies.Count;
        activeEnemies.Add(enemy);
        EnemySpawned?.Invoke(enemy);
        return enemy;
    }

    /// <summary>Tira todos os inimigos de jogo (sem contar como abate).</summary>
    public void DespawnAll()
    {
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            Despawn(activeEnemies[i]);
        }
    }

    private void Start()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        TickDying();
        RecycleFarEnemies();
        if (!SpawningEnabled)
        {
            return;
        }

        ElapsedTime += Time.deltaTime;

        // Nascimento contínuo: acumula "frações" de inimigo até dar um inteiro
        float minutes = ElapsedTime / 60f;
        spawnAccumulator += settings.spawnsPerSecond.Evaluate(minutes) * Time.deltaTime;
        while (spawnAccumulator >= 1f)
        {
            spawnAccumulator -= 1f;
            TrySpawn(UnityEngine.Random.Range(0f, 360f));
        }

        // Onda: um anel de inimigos de todos os lados ao mesmo tempo
        if (ElapsedTime >= nextWaveTime)
        {
            nextWaveTime += settings.waveInterval;
            WaveIndex++;
            int count = settings.waveBaseCount + settings.waveCountGrowth * (WaveIndex - 1);
            float offset = UnityEngine.Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                TrySpawn(offset + 360f * i / count);
            }
            WaveStarted?.Invoke(WaveIndex);
        }
    }

    /// <summary>Causa dano num inimigo. Se a vida acabar, ele morre e volta para o pool.</summary>
    public void DamageEnemy(Enemy enemy, float amount)
    {
        if (!enemy.IsAlive)
        {
            return;
        }

        bool killed = enemy.ApplyDamage(amount);
        EnemyDamaged?.Invoke(enemy, amount, killed);
        if (killed)
        {
            KillCount++;
            EnemyKilled?.Invoke(enemy);
            // Com animação de morte, o corpo fica um pouco no chão antes de voltar ao pool
            Despawn(enemy, enemy.StartDeath());
        }
    }

    // Avança a morte dos corpos caídos e devolve ao pool os que terminaram
    private void TickDying()
    {
        float dt = Time.deltaTime;
        for (int i = dyingEnemies.Count - 1; i >= 0; i--)
        {
            if (dyingEnemies[i].TickDeath(dt))
            {
                pool.Release(dyingEnemies[i]);
                int last = dyingEnemies.Count - 1;
                dyingEnemies[i] = dyingEnemies[last];
                dyingEnemies.RemoveAt(last);
            }
        }
    }

    /// <summary>Tira um inimigo do jogo e devolve ao pool (morte, distância, fim de zona).</summary>
    public void Despawn(Enemy enemy)
    {
        Despawn(enemy, false);
    }

    // keepCorpse: o inimigo sai de jogo, mas o visual continua tocando a morte
    private void Despawn(Enemy enemy, bool keepCorpse)
    {
        int index = enemy.ActiveIndex;
        if (index < 0)
        {
            return;
        }

        // Remove trocando com o último da lista (rápido, sem deslocar a lista toda)
        int last = activeEnemies.Count - 1;
        Enemy moved = activeEnemies[last];
        activeEnemies[index] = moved;
        moved.ActiveIndex = index;
        activeEnemies.RemoveAt(last);
        enemy.ActiveIndex = -1;

        if (keepCorpse)
        {
            dyingEnemies.Add(enemy);
        }
        else
        {
            pool.Release(enemy);
        }
        EnemyDespawned?.Invoke(enemy);
    }

    private bool TrySpawn(float angleDegrees)
    {
        if (activeEnemies.Count >= settings.maxAlive || settings.enemyTypes.Count == 0)
        {
            return false;
        }

        Vector3 position = FindSpawnPosition(angleDegrees);
        Enemy enemy = pool.Get();
        enemy.Spawn(PickEnemyType(), position, HealthMultiplier);
        enemy.ActiveIndex = activeEnemies.Count;
        activeEnemies.Add(enemy);
        EnemySpawned?.Invoke(enemy);
        return true;
    }

    // Ponto no anel ao redor do jogador. Se cair dentro da tela, empurra mais para longe.
    private Vector3 FindSpawnPosition(float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;
        Vector3 direction = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
        float distance = settings.spawnDistance;
        Vector3 position = player.position + direction * distance;

        for (int i = 0; i < 4 && IsOnScreen(position); i++)
        {
            distance += 6f;
            position = player.position + direction * distance;
        }

        position = ClampToMap(position);
        position.y = SampleGroundHeight(position);

        // Caiu em cima de uma construção (telhado)? Gira um pouco o ângulo e tenta de novo
        for (int i = 0; i < 6 && position.y > 0.6f; i++)
        {
            radians += 25f * Mathf.Deg2Rad;
            direction = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
            position = ClampToMap(player.position + direction * distance);
            position.y = SampleGroundHeight(position);
        }
        return position;
    }

    // Mantém o ponto dentro do chão do mapa
    private Vector3 ClampToMap(Vector3 position)
    {
        position.x = Mathf.Clamp(position.x, -mapHalfSize, mapHalfSize);
        position.z = Mathf.Clamp(position.z, -mapHalfSize, mapHalfSize);
        return position;
    }

    private bool IsOnScreen(Vector3 worldPosition)
    {
        if (mainCamera == null)
        {
            return false;
        }
        Vector3 viewport = mainCamera.WorldToViewportPoint(worldPosition);
        const float margin = 0.1f; // margem para o sprite não "aparecer do nada" na borda
        return viewport.z > 0f
            && viewport.x > -margin && viewport.x < 1f + margin
            && viewport.y > -margin && viewport.y < 1f + margin;
    }

    public float SampleGroundHeight(Vector3 position)
    {
        Vector3 origin = new Vector3(position.x, position.y + 20f, position.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 40f, groundMask, QueryTriggerInteraction.Ignore))
        {
            return hit.point.y;
        }
        return 0f;
    }

    private EnemyData PickEnemyType()
    {
        float roll = UnityEngine.Random.Range(0f, totalWeight);
        foreach (EnemyData data in settings.enemyTypes)
        {
            roll -= data.spawnWeight;
            if (roll <= 0f)
            {
                return data;
            }
        }
        return settings.enemyTypes[settings.enemyTypes.Count - 1];
    }

    private void RecycleFarEnemies()
    {
        float maxSqr = settings.despawnDistance * settings.despawnDistance;
        Vector3 playerPos = player.position;
        // De trás para frente, porque Despawn mexe na lista
        for (int i = activeEnemies.Count - 1; i >= 0; i--)
        {
            if (activeEnemies[i].Data.rank != EnemyRank.Common)
            {
                continue; // elites e guardiões nunca somem por distância
            }
            Vector3 offset = activeEnemies[i].GroundPosition - playerPos;
            offset.y = 0f;
            if (offset.sqrMagnitude > maxSqr)
            {
                Despawn(activeEnemies[i]);
            }
        }
    }

    private void Prewarm()
    {
        Enemy[] temp = new Enemy[settings.poolPrewarm];
        for (int i = 0; i < temp.Length; i++)
        {
            temp[i] = pool.Get();
        }
        for (int i = 0; i < temp.Length; i++)
        {
            pool.Release(temp[i]);
        }
    }

    private Enemy CreateEnemy()
    {
        GameObject go = new GameObject("Enemy");
        go.transform.SetParent(poolRoot, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        if (enemyMaterial != null)
        {
            // Visual pixel art 3D: recebe a luz do sol e projeta sombra no chão
            renderer.sharedMaterial = enemyMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        Enemy enemy = go.AddComponent<Enemy>();
        enemy.Setup(renderer);
        return enemy;
    }
}
