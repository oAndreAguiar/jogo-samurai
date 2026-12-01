using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Barra de vida sobre a cabeça dos inimigos que têm "healthBarHeight" no EnemyData (ex.: o boss).
/// As barras vêm de um pool: entram quando o inimigo nasce e saem quando ele morre ou some.
/// </summary>
public class EnemyHealthBarSystem : MonoBehaviour
{
    [SerializeField] private HordeSpawner spawner;
    [SerializeField] private Sprite pixel;

    [Tooltip("Largura da barra em metros.")]
    [SerializeField] private float width = 3f;
    [Tooltip("Altura da barra em metros.")]
    [SerializeField] private float thickness = 0.28f;

    [SerializeField] private Color backgroundColor = new Color(0.08f, 0.05f, 0.07f, 0.9f);
    [SerializeField] private Color fillColor = new Color(0.85f, 0.15f, 0.12f);
    [Tooltip("Cor da barra na segunda fase (abaixo da fração de vida do ataque à distância).")]
    [SerializeField] private Color phase2Color = new Color(1f, 0.6f, 0.15f);

    private class Bar
    {
        public Transform root;
        public Transform fill;
        public SpriteRenderer fillRenderer;
        public Enemy enemy;
    }

    private readonly List<Bar> active = new List<Bar>();
    private readonly Stack<Bar> pool = new Stack<Bar>();
    private Transform cameraTransform;

    private void OnEnable()
    {
        spawner.EnemySpawned += HandleSpawned;
        spawner.EnemyKilled += HandleGone;
        spawner.EnemyDespawned += HandleGone;
    }

    private void OnDisable()
    {
        spawner.EnemySpawned -= HandleSpawned;
        spawner.EnemyKilled -= HandleGone;
        spawner.EnemyDespawned -= HandleGone;
    }

    private void Start()
    {
        if (Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void HandleSpawned(Enemy enemy)
    {
        if (enemy.Data.healthBarHeight <= 0f)
        {
            return;
        }
        Bar bar = pool.Count > 0 ? pool.Pop() : CreateBar();
        bar.enemy = enemy;
        bar.root.gameObject.SetActive(true);
        active.Add(bar);
    }

    private void HandleGone(Enemy enemy)
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (active[i].enemy == enemy)
            {
                Bar bar = active[i];
                active.RemoveAt(i);
                bar.enemy = null;
                bar.root.gameObject.SetActive(false);
                pool.Push(bar);
            }
        }
    }

    private void LateUpdate()
    {
        Quaternion faceCamera = cameraTransform != null ? cameraTransform.rotation : Quaternion.identity;
        for (int i = 0; i < active.Count; i++)
        {
            Bar bar = active[i];
            Enemy enemy = bar.enemy;
            float height = enemy.Data.healthBarHeight * enemy.Data.scale;
            bar.root.SetPositionAndRotation(enemy.GroundPosition + Vector3.up * height, faceCamera);

            // Encolhe a partir da esquerda
            float ratio = enemy.MaxHealth > 0f ? Mathf.Clamp01(enemy.CurrentHealth / enemy.MaxHealth) : 0f;
            float inner = width - 0.1f;
            bar.fill.localScale = new Vector3(inner * ratio, thickness - 0.1f, 1f);
            bar.fill.localPosition = new Vector3(-inner * (1f - ratio) * 0.5f, 0f, -0.01f);
            bar.fillRenderer.color = enemy.Data.rangedAttack != null && enemy.RangedPhase2 ? phase2Color : fillColor;
        }
    }

    private Bar CreateBar()
    {
        Transform root = new GameObject("EnemyHealthBar").transform;
        root.SetParent(transform, false);

        SpriteRenderer bg = new GameObject("Background").AddComponent<SpriteRenderer>();
        bg.transform.SetParent(root, false);
        bg.transform.localScale = new Vector3(width, thickness, 1f);
        bg.sprite = pixel;
        bg.color = backgroundColor;
        bg.sortingOrder = 60;

        SpriteRenderer fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
        fill.transform.SetParent(root, false);
        fill.sprite = pixel;
        fill.sortingOrder = 61;

        return new Bar { root = root, fill = fill.transform, fillRenderer = fill };
    }
}
