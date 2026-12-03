using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Câmera do visual "pixel art 3D": renderiza a cena numa textura de baixa resolução
/// e amplia na tela sem suavizar (cada pixel vira um quadrado de 2x2, 3x3...).
/// A câmera é ortográfica, num ângulo fixo, e anda de pixel em pixel, para o cenário
/// não "tremer". O resto (menos de 1 pixel) é compensado deslocando a imagem na tela,
/// então o movimento continua suave.
/// </summary>
[RequireComponent(typeof(Camera))]
public class PixelArtCamera : MonoBehaviour
{
    [Header("Alvo")]
    [SerializeField] private Transform target;
    [Tooltip("Suavização do seguimento (0 = gruda no alvo).")]
    [SerializeField] private float followSmoothTime = 0.12f;

    [Header("Ângulo fixo (igual ao jogo: offset 0, 20, -17)")]
    [SerializeField] private float pitch = 49.6f;
    [SerializeField] private float yaw = 0f;
    [SerializeField] private float distance = 40f;

    [Header("Pixels")]
    [Tooltip("Pixels da tela de baixa resolução por metro. 22 = metade dos 44 da arte dos sprites.")]
    [SerializeField] private float pixelsPerUnit = 22f;
    [Tooltip("Altura máxima da imagem em pixels de jogo. A ampliação é sempre um número inteiro.")]
    [SerializeField] private int referenceHeight = 400;

    private Camera cam;
    private RenderTexture renderTexture;
    private RawImage output;
    private Vector3 focus;
    private Vector3 focusVelocity;
    private int lastScreenWidth;
    private int lastScreenHeight;
    private int gameWidth;
    private int gameHeight;

    // 1 pixel extra em cada borda, para o deslocamento de menos de 1 pixel não mostrar a beirada
    private const int Margin = 1;

    /// <summary>Tamanho de um pixel de jogo em metros.</summary>
    private float PixelSize => 1f / pixelsPerUnit;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        CreateOutput();
        if (target != null)
        {
            focus = target.position;
        }
    }

    private void OnDestroy()
    {
        if (renderTexture != null)
        {
            cam.targetTexture = null;
            renderTexture.Release();
            Destroy(renderTexture);
        }
    }

    private void LateUpdate()
    {
        if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
        {
            RebuildRenderTexture();
        }

        if (target != null)
        {
            focus = followSmoothTime > 0f
                ? Vector3.SmoothDamp(focus, target.position, ref focusVelocity, followSmoothTime)
                : target.position;
        }

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 desired = focus - transform.forward * distance;

        // Prende a posição na grade de pixels, medida no plano da própria câmera
        Vector3 right = transform.right;
        Vector3 up = transform.up;
        float x = Vector3.Dot(desired, right);
        float y = Vector3.Dot(desired, up);
        float snappedX = Mathf.Round(x / PixelSize) * PixelSize;
        float snappedY = Mathf.Round(y / PixelSize) * PixelSize;
        float restX = x - snappedX;
        float restY = y - snappedY;
        transform.position = desired - right * restX - up * restY;

        // Compensa o resto deslocando a imagem (movimento suave, sem tremer)
        if (output != null && renderTexture != null)
        {
            float w = renderTexture.width;
            float h = renderTexture.height;
            output.uvRect = new Rect(
                (Margin + restX / PixelSize) / w,
                (Margin + restY / PixelSize) / h,
                gameWidth / w,
                gameHeight / h);
        }
    }

    /// <summary>Troca o alvo seguido (e pula direto para ele).</summary>
    public void SetTarget(Transform newTarget, bool snap = true)
    {
        target = newTarget;
        if (snap && target != null)
        {
            focus = target.position;
            focusVelocity = Vector3.zero;
        }
    }

    private void CreateOutput()
    {
        // Tela de fundo: um Canvas que mostra a textura ampliada atrás de toda a interface
        GameObject canvasObject = new GameObject("PixelArtOutput");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1000;
        canvas.pixelPerfect = true;

        GameObject imageObject = new GameObject("Image");
        imageObject.transform.SetParent(canvasObject.transform, false);
        output = imageObject.AddComponent<RawImage>();
        output.raycastTarget = false;

        // Uma câmera vazia só para limpar a tela (sem ela a Unity avisa que nenhuma câmera desenha)
        GameObject clearObject = new GameObject("ScreenClearCamera");
        clearObject.transform.SetParent(canvasObject.transform, false);
        Camera clear = clearObject.AddComponent<Camera>();
        clear.cullingMask = 0;
        clear.clearFlags = CameraClearFlags.SolidColor;
        clear.backgroundColor = Color.black;
        clear.depth = -100;
    }

    private void RebuildRenderTexture()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        // Menor ampliação inteira que deixa a imagem com no máximo referenceHeight pixels de altura
        // (800 -> 2x = 400, 1080 -> 3x = 360, 1440 -> 4x = 360)
        int scale = Mathf.Max(1, Mathf.CeilToInt(Screen.height / (float)referenceHeight));
        gameWidth = Mathf.CeilToInt(Screen.width / (float)scale);
        gameHeight = Mathf.CeilToInt(Screen.height / (float)scale);

        if (renderTexture != null)
        {
            cam.targetTexture = null;
            renderTexture.Release();
            Destroy(renderTexture);
        }

        renderTexture = new RenderTexture(gameWidth + Margin * 2, gameHeight + Margin * 2, 24)
        {
            name = "PixelArtCamera_RT",
            filterMode = FilterMode.Point,
            antiAliasing = 1,
            useMipMap = false,
        };
        renderTexture.Create();

        cam.targetTexture = renderTexture;
        cam.orthographicSize = renderTexture.height * PixelSize * 0.5f;

        output.texture = renderTexture;
        RectTransform rect = output.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(gameWidth * scale, gameHeight * scale);
    }
}
