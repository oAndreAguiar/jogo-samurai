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
/// - sombras do sol com borda dura, que combinam com o pixel;
/// - chão da vila com luz em faixas, sombra roxa e textura no tamanho do pixel da tela.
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
        SetupLanternLights(scene);
        SetupSpawner(spriteMat);
        SetupGround();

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

    // Sol de fim de tarde igual ao da cena de teste: mais baixo e vindo da esquerda,
    // para as sombras ficarem longas e aparecerem ao lado dos sprites (não escondidas atrás deles)
    private static void SetupSun()
    {
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional)
            {
                Undo.RecordObject(light, "Pixel Art 3D");
                Undo.RecordObject(light.transform, "Pixel Art 3D");
                light.shadows = LightShadows.Hard;
                light.shadowStrength = 1f;
                light.color = new Color(1f, 0.94f, 0.84f);
                light.intensity = 1.25f;
                light.transform.rotation = Quaternion.Euler(45f, 60f, 0f);
                EditorUtility.SetDirty(light);
            }
        }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.38f, 0.52f);
    }

    // Luz quente nas lanternas de pedra da vila (anéis de luz no chão)
    private static void SetupLanternLights(Scene scene)
    {
        Transform village = FindRoot(scene, "Village");
        if (village == null) return;
        foreach (SpriteRenderer sr in village.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null || !sr.sprite.name.StartsWith("Env_Lantern")) continue;
            if (sr.transform.Find("LanternLight") != null) continue;

            GameObject lightObject = new GameObject("LanternLight");
            lightObject.transform.SetParent(sr.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 1f, -0.3f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.2f);
            light.intensity = 2.5f;
            light.range = 5f;
            light.shadows = LightShadows.None;
        }
    }

    // Chão da vila (GroundSplat): pixel da textura no tamanho do pixel da tela (22 por metro), como na cena de teste
    private static void SetupGround()
    {
        Material ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/M_GroundSplat.mat");
        if (ground == null) return;
        ground.SetFloat("_PixelsPerMeter", 22f);
        ground.SetFloat("_Bands", 3f);
        ground.SetColor("_ShadowTint", PixelArt3DSetup.ShadowTint);
        ground.SetFloat("_Ambient", 0.35f);
        EditorUtility.SetDirty(ground);
        AssetDatabase.SaveAssets();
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

    // ---------- Borda 3D ----------

    private const string MaskPath = "Assets/_Project/Sprites/Environment/Generated/Village_GroundMask.png";
    private const float MapHalf = 50f;

    /// <summary>
    /// Mata 3D em volta da vila (fora da área jogável) e alguns arbustos e pedras na beirada de dentro,
    /// com o kit de natureza no shader PixelToon (luz em faixas e contorno). Chão de grama estendido
    /// por baixo, para a borda do mapa não mostrar o vazio. Onde uma rua sai do mapa fica uma clareira.
    /// Pode rodar de novo: apaga e recria o objeto "Border3D".
    /// </summary>
    [MenuItem("JogoJapones/Setup/Borda 3D (Prototype)")]
    public static void BuildBorder()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform old = FindRoot(scene, "Border3D");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        PixelArt3DSetup.SetKitTexturesToPoint();
        Shader toon = Shader.Find("JogoJapones/PixelToon");
        Texture2D mask = LoadMask();
        Physics.SyncTransforms(); // consultas de colisão no editor

        GameObject root = new GameObject("Border3D");
        BuildOuterGround(root.transform, toon);

        System.Random rng = new System.Random(11);
        string[] trees = { "CommonTree_1", "CommonTree_3", "Pine_1", "Pine_3", "Pine_1", "Pine_3" };
        string[] rocks = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
        string[] small = { "Bush_Common", "Bush_Common_Flowers", "Flower_3_Group", "Flower_4_Group", "Plant_1", "Mushroom_Common" };

        int count = 0;
        // Mata de fora: grade com sorteio, de 51 a 74 m do centro
        const float step = 3.6f;
        for (float x = -74f; x <= 74f; x += step)
        {
            for (float z = -74f; z <= 74f; z += step)
            {
                Vector3 pos = new Vector3(x + Jitter(rng, step), 0f, z + Jitter(rng, step));
                float edge = Mathf.Max(Mathf.Abs(pos.x), Mathf.Abs(pos.z));
                if (edge < MapHalf + 1.2f) continue;
                if (StreetExitsNear(mask, pos)) continue;

                // Pedras na primeira fileira (escondem a parede invisível), árvores atrás.
                // No lado sul (perto da câmera) uma árvore alta cobriria a beirada do mapa na tela,
                // então lá só entram coisas baixas até uns 10 m de distância.
                bool firstRow = edge < MapHalf + 4f;
                bool lowOnly = pos.z < -MapHalf && pos.z > -MapHalf - 10f;
                double roll = rng.NextDouble();
                if (lowOnly)
                {
                    if (roll < 0.35) count += Place(root.transform, toon, rocks[rng.Next(rocks.Length)], pos, rng, 0.5f, 0.9f);
                    else if (roll < 0.8) count += Place(root.transform, toon, small[rng.Next(small.Length)], pos, rng, 0.8f, 1.2f);
                }
                else if (firstRow && roll < 0.45)
                {
                    count += Place(root.transform, toon, rocks[rng.Next(rocks.Length)], pos, rng, 0.6f, 1.1f);
                }
                else if (roll < 0.8)
                {
                    count += Place(root.transform, toon, trees[rng.Next(trees.Length)], pos, rng, 0.8f, 1.2f);
                }
                else
                {
                    count += Place(root.transform, toon, small[rng.Next(small.Length)], pos, rng, 0.8f, 1.2f);
                }
            }
        }
        // Algumas árvores retorcidas grandes, bem no fundo
        for (int i = 0; i < 10; i++)
        {
            float angle = i / 10f * Mathf.PI * 2f + (float)rng.NextDouble();
            Vector3 pos = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 68f;
            if (pos.z < -MapHalf && pos.z > -75f) continue; // longe do lado da câmera
            count += Place(root.transform, toon, i % 2 == 0 ? "TwistedTree_1" : "TwistedTree_3", pos, rng, 0.45f, 0.55f);
        }

        // Beirada de dentro (44 a 49.5 m): arbustos, flores e pedrinhas só na grama, longe de casas e objetos
        for (int i = 0; i < 260; i++)
        {
            float a = (float)rng.NextDouble() * 2f - 1f;
            float d = Mathf.Lerp(44f, 49.5f, (float)rng.NextDouble());
            int side = rng.Next(4);
            Vector3 pos = side == 0 ? new Vector3(a * 49f, 0f, d)
                : side == 1 ? new Vector3(a * 49f, 0f, -d)
                : side == 2 ? new Vector3(d, 0f, a * 49f)
                : new Vector3(-d, 0f, a * 49f);
            if (!IsGrass(mask, pos)) continue;
            if (Physics.CheckSphere(pos + Vector3.up, 1.5f, ~0, QueryTriggerInteraction.Ignore) && !OnlyGroundOrBounds(pos)) continue;
            string model = rng.NextDouble() < 0.15 ? rocks[rng.Next(rocks.Length)] : small[rng.Next(small.Length)];
            count += Place(root.transform, toon, model, pos, rng, 0.35f, 0.6f);
        }

        // Tudo parado: a Unity junta as malhas (static batching), mais leve para desenhar
        foreach (Transform t in root.GetComponentsInChildren<Transform>())
        {
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Borda 3D montada na Prototype: " + count + " modelos.");
    }

    private static float Jitter(System.Random rng, float step)
    {
        return ((float)rng.NextDouble() - 0.5f) * step * 0.8f;
    }

    private static int Place(Transform parent, Shader toon, string model, Vector3 pos, System.Random rng, float min, float max)
    {
        return PixelArt3DSetup.Place(parent, toon, model, pos, rng, min, max, false) != null ? 1 : 0;
    }

    private static void BuildOuterGround(Transform parent, Shader toon)
    {
        Texture grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(PixelArt3DSetup.EnvDir + "/Env_Ground_GrassTile.png");
        Material mat = PixelArt3DSetup.GetOrCreateMaterial(PixelArt3DSetup.MaterialsDir + "/M_PA3D_Grass.mat", toon, m =>
        {
            m.SetTexture("_BaseMap", grassTex);
            m.SetFloat("_WorldTile", 1f);
            m.SetFloat("_TilePixelsPerMeter", 22f);
            m.SetFloat("_OutlineWidth", 0f);
            m.SetColor("_ShadowTint", PixelArt3DSetup.ShadowTint);
        });

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "OuterGround";
        quad.transform.SetParent(parent);
        quad.transform.position = new Vector3(0f, -0.02f, 0f); // logo abaixo do chão da vila
        quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = new Vector3(170f, 170f, 1f);
        quad.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(quad.GetComponent<Collider>());
    }

    private static Texture2D LoadMask()
    {
        string full = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), MaskPath);
        if (!System.IO.File.Exists(full)) return null;
        Texture2D tex = new Texture2D(2, 2);
        tex.LoadImage(System.IO.File.ReadAllBytes(full));
        return tex;
    }

    // Máscara do chão: R = terra, G = pedra (mesma do GroundSplat, de -50 a 50 m)
    private static Color SampleMask(Texture2D mask, Vector3 pos)
    {
        if (mask == null) return Color.black;
        float u = Mathf.Clamp01((pos.x + MapHalf) / (MapHalf * 2f));
        float v = Mathf.Clamp01((pos.z + MapHalf) / (MapHalf * 2f));
        return mask.GetPixelBilinear(u, v);
    }

    private static bool IsGrass(Texture2D mask, Vector3 pos)
    {
        // Confere o ponto e uma folga de 2 m em volta (para não encostar na rua)
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = pos + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 2f);
            Color c = SampleMask(mask, p);
            if (c.r > 0.3f || c.g > 0.3f) return false;
        }
        return true;
    }

    // Uma rua chega na borda perto deste ponto? (deixa uma clareira na saída)
    private static bool StreetExitsNear(Texture2D mask, Vector3 pos)
    {
        for (int i = -2; i <= 2; i++)
        {
            Vector3 p = pos;
            if (Mathf.Abs(pos.x) > Mathf.Abs(pos.z)) p.z += i * 1.5f; else p.x += i * 1.5f;
            Color c = SampleMask(mask, p);
            if (c.r > 0.3f || c.g > 0.3f) return true;
        }
        return false;
    }

    // O que encostou é só o chão ou a parede invisível? (então pode colocar)
    private static bool OnlyGroundOrBounds(Vector3 pos)
    {
        foreach (Collider col in Physics.OverlapSphere(pos + Vector3.up, 1.5f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (col.name != "Ground" && !col.name.StartsWith("Bounds_")) return false;
        }
        return true;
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
