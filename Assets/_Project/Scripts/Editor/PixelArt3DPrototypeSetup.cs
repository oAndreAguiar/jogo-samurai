using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Leva o visual "pixel art 3D" (testado na cena Test_PixelArt3D) para a cena Prototype:
/// - troca a câmera Cinemachine em perspectiva pela PixelArtCamera (baixa resolução, mesmo ângulo, ortográfica);
/// - construções, objetos da vila, jogador e inimigos passam a usar o material PixelSprite
///   (recebem luz do sol e das lanternas, escurecem na sombra e projetam sombra);
/// - sombras do sol com borda dura, que combinam com o pixel.
/// Efeitos, gemas, números de dano, barras de vida e minimapa continuam como estavam (brilhando, sem sombra).
/// Pode rodar de novo sem problema. Menu: JogoJapones > Setup > Visual Pixel Art 3D (Prototype)
/// </summary>
public static class PixelArt3DPrototypeSetup
{
    private const string ScenePath = "Assets/_Project/Scenes/Prototype.unity";
    private const string SpriteMaterialPath = "Assets/_Project/Materials/PixelArt3D/M_PixelSprite.mat";

    [MenuItem("JogoJapones/Setup/Visual Pixel Art 3D (Prototype)")]
    public static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
        if (spriteMat == null)
        {
            Debug.LogError("Material não encontrado: " + SpriteMaterialPath + ". Monte antes a cena de teste (JogoJapones > Teste).");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Transform player = FindRoot(scene, "Player");
        SetupCamera(scene, player);
        int sprites = SetupSprites(scene, player, spriteMat);
        SetupSun();
        SetupSpawner(spriteMat);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Visual Pixel Art 3D aplicado na Prototype (" + sprites + " sprites com luz e sombra).");
    }

    private static void SetupCamera(Scene scene, Transform player)
    {
        Camera cam = null;
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.CompareTag("MainCamera")) cam = c;
        }
        if (cam == null)
        {
            Debug.LogError("Main Camera não encontrada na Prototype.");
            return;
        }

        // Desliga o Cinemachine (a PixelArtCamera passa a mover a câmera)
        CinemachineBrain brain = cam.GetComponent<CinemachineBrain>();
        if (brain != null) brain.enabled = false;
        foreach (CinemachineCamera vcam in Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            vcam.gameObject.SetActive(false);
        }

        cam.orthographic = true;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 120f;
        cam.allowMSAA = false;

        var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        if (data == null) data = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
        data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.None;

        PixelArtCamera pixelCam = cam.GetComponent<PixelArtCamera>();
        if (pixelCam == null) pixelCam = cam.gameObject.AddComponent<PixelArtCamera>();
        SerializedObject so = new SerializedObject(pixelCam);
        so.FindProperty("target").objectReferenceValue = player;
        so.ApplyModifiedPropertiesWithoutUndo();

        cam.transform.rotation = Quaternion.Euler(49.6f, 0f, 0f);
        if (player != null)
        {
            cam.transform.position = player.position - cam.transform.forward * 40f;
        }
    }

    private static int SetupSprites(Scene scene, Transform player, Material spriteMat)
    {
        int count = 0;

        // Vila: construções e objetos
        Transform village = FindRoot(scene, "Village");
        if (village != null)
        {
            foreach (SpriteRenderer sr in village.GetComponentsInChildren<SpriteRenderer>(true))
            {
                ApplySprite(sr, spriteMat);
                count++;
            }
        }

        // Jogador: só o sprite do personagem (não a barra de vida nem o marcador do minimapa)
        if (player != null)
        {
            Transform sprite = player.Find("Sprite");
            if (sprite != null && sprite.TryGetComponent(out SpriteRenderer sr))
            {
                ApplySprite(sr, spriteMat);
                count++;
            }
        }
        return count;
    }

    private static void ApplySprite(SpriteRenderer sr, Material mat)
    {
        Undo.RecordObject(sr, "Pixel Art 3D");
        sr.sharedMaterial = mat;
        sr.shadowCastingMode = ShadowCastingMode.On;
        EditorUtility.SetDirty(sr);
    }

    private static void SetupSun()
    {
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional)
            {
                light.shadows = LightShadows.Hard;
                EditorUtility.SetDirty(light);
            }
        }
    }

    private static void SetupSpawner(Material spriteMat)
    {
        foreach (HordeSpawner spawner in Object.FindObjectsByType<HordeSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SerializedObject so = new SerializedObject(spawner);
            so.FindProperty("enemyMaterial").objectReferenceValue = spriteMat;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static Transform FindRoot(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == name) return root.transform;
        }
        return null;
    }
}
