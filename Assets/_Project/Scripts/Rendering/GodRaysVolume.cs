using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Raios de luz (god rays) feitos com camadas horizontais empilhadas que seguem a câmera.
/// Cada camada usa o shader GodRays, que lê a sombra do sol na sua altura; juntas formam feixes.
/// Começa desligado (startEnabled); a tecla V liga/desliga para comparar no teste.
/// </summary>
public class GodRaysVolume : MonoBehaviour
{
    [SerializeField] private Material material;
    [Tooltip("Começa ligado? (desligado por padrão; a tecla V liga no teste)")]
    [SerializeField] private bool startEnabled = false;
    [Tooltip("Quantas camadas (mais camadas = feixes mais contínuos, mais custo).")]
    [SerializeField] private int layerCount = 24;
    [Tooltip("Altura da camada mais baixa e da mais alta (m).")]
    [SerializeField] private float bottomHeight = 0.25f;
    [SerializeField] private float topHeight = 7f;
    [Tooltip("Tamanho de cada camada (m). Precisa cobrir a tela.")]
    [SerializeField] private float size = 70f;
    [Tooltip("Ponto que as camadas seguem (normalmente o jogador).")]
    [SerializeField] private Transform follow;

    private GameObject layersRoot;

    private void Awake()
    {
        layersRoot = new GameObject("GodRayLayers");
        layersRoot.transform.SetParent(transform, false);

        Mesh quad = BuildQuad();
        for (int i = 0; i < layerCount; i++)
        {
            float t = layerCount > 1 ? i / (float)(layerCount - 1) : 0f;
            GameObject layer = new GameObject("Layer" + i);
            layer.transform.SetParent(layersRoot.transform, false);
            layer.transform.localPosition = new Vector3(0f, Mathf.Lerp(bottomHeight, topHeight, t), 0f);
            layer.AddComponent<MeshFilter>().sharedMesh = quad;
            MeshRenderer renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        layersRoot.SetActive(startEnabled);
    }

    private void LateUpdate()
    {
        if (follow != null)
        {
            Vector3 p = follow.position;
            transform.position = new Vector3(p.x, 0f, p.z);
        }

        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
        {
            layersRoot.SetActive(!layersRoot.activeSelf);
        }
    }

    private Mesh BuildQuad()
    {
        float h = size * 0.5f;
        Mesh mesh = new Mesh { name = "GodRayLayer" };
        mesh.vertices = new[]
        {
            new Vector3(-h, 0f, -h), new Vector3(h, 0f, -h), new Vector3(-h, 0f, h), new Vector3(h, 0f, h),
        };
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        mesh.RecalculateBounds();
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, 1f, size));
        return mesh;
    }
}
