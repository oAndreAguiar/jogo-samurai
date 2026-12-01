using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cuida dos ataques à distância dos inimigos (ex.: o Kage-Oni arremessando a lanterna).
/// Decide quando cada inimigo arremessa, solta o projétil no quadro certo da animação,
/// move os projéteis e faz a explosão (com dano em área no jogador).
/// Projéteis e explosões vêm de um pool: nada é criado ou destruído durante o jogo.
/// </summary>
public class EnemyRangedAttackSystem : MonoBehaviour
{
    [SerializeField] private HordeSpawner spawner;
    [SerializeField] private PlayerHealth playerHealth;

    [Tooltip("Quantos projéteis já ficam prontos no pool ao começar.")]
    [SerializeField] private int prewarm = 6;

    [Tooltip("Tempo máximo de voo de um projétil (segurança), em segundos.")]
    [SerializeField] private float maxFlightTime = 4f;

    // Ordem de desenho: por cima da horda
    private const int SortingOrder = 20;

    private class Shot
    {
        public SpriteRenderer renderer;
        public EnemyRangedAttack data;
        public Vector3 position;
        public Vector3 velocity;
        public float remaining;   // distância que falta até o alvo
        public float time;        // tempo da animação atual
        public bool exploding;
    }

    private readonly List<Shot> activeShots = new List<Shot>();
    private readonly Stack<Shot> pool = new Stack<Shot>();
    private Transform cameraTransform;

    private void Start()
    {
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
        for (int i = 0; i < prewarm; i++)
        {
            pool.Push(CreateShot());
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
        {
            return; // pausado
        }
        UpdateEnemies(dt);
        UpdateShots(dt);
    }

    // ---------------- inimigos ----------------

    private void UpdateEnemies(float dt)
    {
        IReadOnlyList<Enemy> enemies = spawner.ActiveEnemies;
        Vector3 playerPos = spawner.Player.position;

        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy enemy = enemies[i];
            EnemyRangedAttack attack = enemy.Data.rangedAttack;
            if (attack == null || !enemy.IsAlive)
            {
                continue;
            }

            // Segunda fase: abaixo de uma fração da vida pisca como aviso e passa a lançar um leque
            if (!enemy.RangedPhase2 && attack.phase2HealthFraction > 0f
                && enemy.CurrentHealth <= enemy.MaxHealth * attack.phase2HealthFraction)
            {
                enemy.RangedPhase2 = true;
                enemy.PlayPhaseSignal(attack.phase2SignalTime);
                // Anda mais rápido (se o modo furioso do Santuário já acelerou, fica o maior dos dois)
                enemy.SpeedMultiplier = Mathf.Max(enemy.SpeedMultiplier, attack.phase2SpeedMultiplier);
                if (!enemy.RangedPending)
                {
                    // O primeiro leque sai logo depois do aviso
                    enemy.RangedCooldown = attack.phase2SignalTime;
                }
            }

            // Já está arremessando: espera o quadro em que a lanterna sai da mão
            if (enemy.RangedPending)
            {
                float castTime = enemy.CastTime;
                if (castTime < 0f)
                {
                    enemy.RangedPending = false; // foi interrompido
                }
                else if (castTime >= attack.releaseFrame / Mathf.Max(1f, attack.throwClip.fps))
                {
                    enemy.RangedPending = false;
                    Launch(enemy, attack, playerPos);
                }
                continue;
            }

            // Furioso (SpeedMultiplier maior) também arremessa mais rápido
            enemy.RangedCooldown -= dt * enemy.SpeedMultiplier;
            if (enemy.RangedCooldown > 0f || playerHealth.IsDead)
            {
                continue;
            }

            Vector3 offset = playerPos - enemy.GroundPosition;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance < attack.minRange || distance > attack.maxRange)
            {
                enemy.RangedCooldown = 0.3f; // tenta de novo daqui a pouco
                continue;
            }

            enemy.StartCast(attack.throwClip);
            if (enemy.IsCasting)
            {
                enemy.RangedPending = true;
                enemy.RangedCooldown = attack.interval;
            }
        }
    }

    private void Launch(Enemy enemy, EnemyRangedAttack attack, Vector3 playerPos)
    {
        Vector3 flat = playerPos - enemy.GroundPosition;
        flat.y = 0f;
        Vector3 dir = flat.sqrMagnitude > 0.001f ? flat.normalized : Vector3.forward;

        // Sai da mão do inimigo, um pouco à frente dele, e vai até onde o jogador estava
        Vector3 start = enemy.GroundPosition + dir * enemy.BodyRadius + Vector3.up * attack.launchHeight;

        // Segunda fase: leque de projéteis, todos com o mesmo alcance, abertos em ângulo
        int count = enemy.RangedPhase2 ? Mathf.Max(1, attack.phase2Count) : 1;
        float distance = flat.magnitude;
        for (int k = 0; k < count; k++)
        {
            float angle = count > 1 ? Mathf.Lerp(-attack.phase2SpreadAngle / 2f, attack.phase2SpreadAngle / 2f, k / (count - 1f)) : 0f;
            Vector3 shotDir = Quaternion.Euler(0f, angle, 0f) * dir;
            Vector3 target = enemy.GroundPosition + shotDir * distance;
            target.y = playerPos.y + 0.5f;
            LaunchShot(attack, start, target);
        }
    }

    private void LaunchShot(EnemyRangedAttack attack, Vector3 start, Vector3 target)
    {
        Vector3 path = target - start;

        Shot shot = pool.Count > 0 ? pool.Pop() : CreateShot();
        shot.data = attack;
        shot.position = start;
        shot.remaining = path.magnitude;
        shot.velocity = path / Mathf.Max(0.001f, shot.remaining) * attack.projectileSpeed;
        shot.time = 0f;
        shot.exploding = false;
        shot.renderer.transform.localScale = Vector3.one * attack.projectileScale;
        shot.renderer.gameObject.SetActive(true);
        activeShots.Add(shot);
        ShowFrame(shot);
    }

    // ---------------- projéteis ----------------

    private void UpdateShots(float dt)
    {
        Vector3 playerPos = spawner.Player.position;

        for (int i = activeShots.Count - 1; i >= 0; i--)
        {
            Shot shot = activeShots[i];
            shot.time += dt;

            if (shot.exploding)
            {
                if (shot.time >= shot.data.explosionClip.Duration)
                {
                    Release(i);
                    continue;
                }
                ShowFrame(shot);
                continue;
            }

            float step = shot.data.projectileSpeed * dt;
            shot.position += shot.velocity * dt;
            shot.remaining -= step;

            Vector3 toPlayer = playerPos - shot.position;
            toPlayer.y = 0f;
            bool hitPlayer = toPlayer.sqrMagnitude <= shot.data.hitRadius * shot.data.hitRadius;

            if (hitPlayer || shot.remaining <= 0f || shot.time >= maxFlightTime)
            {
                Explode(shot, playerPos);
            }
            ShowFrame(shot);
        }
    }

    private void Explode(Shot shot, Vector3 playerPos)
    {
        shot.exploding = true;
        shot.time = 0f;
        Vector3 ground = shot.position;
        ground.y = spawner.SampleGroundHeight(ground);
        shot.position = ground + Vector3.up * 0.8f;
        shot.renderer.transform.localScale = Vector3.one * shot.data.explosionScale;

        // Dano em área no jogador
        Vector3 offset = playerPos - ground;
        offset.y = 0f;
        if (offset.magnitude <= shot.data.explosionRadius && !playerHealth.IsDead && !playerHealth.IsInvulnerable)
        {
            playerHealth.TakeDamage(shot.data.damage);
        }
    }

    private void ShowFrame(Shot shot)
    {
        SpriteClip clip = shot.exploding ? shot.data.explosionClip : shot.data.projectileClip;
        if (clip != null && !clip.IsEmpty)
        {
            shot.renderer.sprite = clip.FrameAt(shot.time);
        }

        Quaternion faceCamera = cameraTransform != null ? cameraTransform.rotation : Quaternion.identity;
        if (shot.exploding || cameraTransform == null)
        {
            shot.renderer.flipX = false;
            shot.renderer.transform.SetPositionAndRotation(shot.position, faceCamera);
            return;
        }

        // O desenho aponta para a direita: gira para apontar na direção do voo vista na tela
        float sx = Vector3.Dot(shot.velocity, cameraTransform.right);
        float sy = Vector3.Dot(shot.velocity, cameraTransform.up);
        bool left = sx < 0f;
        float angle = left ? Mathf.Atan2(-sy, -sx) : Mathf.Atan2(sy, sx);
        shot.renderer.flipX = left;
        shot.renderer.transform.SetPositionAndRotation(shot.position, faceCamera * Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg));
    }

    private void Release(int index)
    {
        Shot shot = activeShots[index];
        int last = activeShots.Count - 1;
        activeShots[index] = activeShots[last];
        activeShots.RemoveAt(last);
        shot.renderer.gameObject.SetActive(false);
        pool.Push(shot);
    }

    private Shot CreateShot()
    {
        GameObject go = new GameObject("EnemyShot");
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = SortingOrder;
        go.SetActive(false);
        return new Shot { renderer = sr };
    }
}
