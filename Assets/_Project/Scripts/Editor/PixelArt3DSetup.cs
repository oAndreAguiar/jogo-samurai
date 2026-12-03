using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Cena de TESTE do visual "pixel art 3D" (não mexe na Prototype nem no MainMenu).
/// Cria Test_PixelArt3D com: câmera de baixa resolução (PixelArtCamera) no mesmo ângulo do jogo,
/// sol de fim de tarde com sombras, modelos 3D do kit de natureza (Quaternius, CC0) com luz em faixas
/// e contorno, chão com a textura de grama da vila, algumas peças da vila em sprite, lanternas
/// com luz, raios de luz (desligados; tecla V liga/desliga) e o ronin andando (WASD).
/// Menu: JogoJapones > Teste > Montar cena Pixel Art 3D
/// </summary>
public static class PixelArt3DSetup
{
    private const string Root = "Assets/_Project";
    private const string ScenePath = Root + "/Scenes/Test_PixelArt3D.unity";
    private const string KitDir = Root + "/Art3D/NatureKit";
    private const string KitMaterialsDir = KitDir + "/Materials";
    internal const string MaterialsDir = Root + "/Materials/PixelArt3D";
    internal const string EnvDir = Root + "/Sprites/Environment";

    // Materiais do kit sem contorno (folhas e plantas em "cartões" ficam estranhas com casco invertido)
    private static readonly string[] NoOutline = { "Leaves", "Grass", "Flowers" };

    // Cores do fim de tarde
    private static readonly Color SunColor = new Color(1f, 0.94f, 0.84f);
    internal static readonly Color ShadowTint = new Color(0.42f, 0.40f, 0.66f);
    private static readonly Color LanternColor = new Color(1f, 0.55f, 0.2f);

    [MenuItem("JogoJapones/Teste/Montar cena Pixel Art 3D")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Directory.CreateDirectory(KitMaterialsDir);
        Directory.CreateDirectory(MaterialsDir);
        SetKitTexturesToPoint();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        SetupLighting();
        Shader toon = Shader.Find("JogoJapones/PixelToon");
        Shader spriteShader = Shader.Find("JogoJapones/PixelSprite");
        Material spriteMat = GetOrCreateMaterial(MaterialsDir + "/M_PixelSprite.mat", spriteShader, m =>
        {
            m.SetColor("_ShadowTint", ShadowTint);
        });

        BuildGround(toon);
        BuildNature(toon);
        BuildVillageProps(spriteMat);
        Transform player = BuildPlayer(spriteMat);
        BuildEnemies(spriteMat);
        BuildCamera(player);
        BuildGodRays(player);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("Cena de teste Pixel Art 3D montada em " + ScenePath + ". Dê Play e ande com WASD.");
    }

    // ---------- Luz ----------

    private static void SetupLighting()
    {
        GameObject sunObject = new GameObject("Sun");
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = SunColor;
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Hard; // borda dura: combina com o pixel
        sun.shadowStrength = 1f;
        // Sol baixo vindo da esquerda e de trás: sombras longas para a direita/frente
        sunObject.transform.rotation = Quaternion.Euler(45f, 60f, 0f);

        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.38f, 0.52f);
        RenderSettings.skybox = null;
        RenderSettings.fog = false;
    }

    // ---------- Chão ----------

    private static void BuildGround(Shader toon)
    {
        Texture grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvDir + "/Env_Ground_GrassTile.png");
        Texture dirtTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvDir + "/Env_Ground_DirtTile.png");
        Texture stoneTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvDir + "/Env_Ground_StoneTile.png");

        Material grass = GroundMaterial(toon, "M_PA3D_Grass", grassTex);
        Material dirt = GroundMaterial(toon, "M_PA3D_Dirt", dirtTex);
        Material stone = GroundMaterial(toon, "M_PA3D_Stone", stoneTex);

        GameObject root = new GameObject("Ground");
        CreateGroundQuad(root.transform, "Grass", grass, new Vector3(0f, 0f, 0f), new Vector2(90f, 90f));
        CreateGroundQuad(root.transform, "DirtRoad", dirt, new Vector3(0f, 0.01f, -2f), new Vector2(90f, 4.5f));
        CreateGroundQuad(root.transform, "StonePlaza", stone, new Vector3(6f, 0.02f, 22f), new Vector2(9f, 6f));

        // Um patamar mais alto (relevo), para ver sombra e contorno em degraus
        GameObject plateau = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plateau.name = "Plateau";
        plateau.transform.SetParent(root.transform);
        plateau.transform.position = new Vector3(-16f, 0.75f, 12f);
        plateau.transform.localScale = new Vector3(10f, 1.5f, 8f);
        plateau.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial(MaterialsDir + "/M_PA3D_Plateau.mat", toon, m =>
        {
            m.SetTexture("_BaseMap", grassTex);
            m.SetTexture("_SideMap", stoneTex); // paredão de pedra nas laterais
            m.SetFloat("_UseSideMap", 1f);
            m.SetFloat("_WorldTile", 1f);
            m.SetFloat("_OutlineWidth", 1f);
            m.SetColor("_ShadowTint", ShadowTint);
        });
    }

    private static Material GroundMaterial(Shader toon, string name, Texture tex)
    {
        return GetOrCreateMaterial(MaterialsDir + "/" + name + ".mat", toon, m =>
        {
            m.SetTexture("_BaseMap", tex);
            m.SetFloat("_WorldTile", 1f);
            m.SetFloat("_TilePixelsPerMeter", 22f);
            m.SetFloat("_OutlineWidth", 0f);
            m.SetColor("_ShadowTint", ShadowTint);
        });
    }

    private static void CreateGroundQuad(Transform parent, string name, Material mat, Vector3 position, Vector2 size)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        quad.transform.SetParent(parent);
        quad.transform.position = position;
        quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = new Vector3(size.x, size.y, 1f);
        quad.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        if (name == "Grass")
        {
            // Chão com colisão para o CharacterController
            BoxCollider box = quad.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 1f, 0.02f);
        }
    }

    // ---------- Natureza (kit 3D) ----------

    private static void BuildNature(Shader toon)
    {
        GameObject root = new GameObject("Nature");
        System.Random rng = new System.Random(7);

        // Árvores em volta, deixando o centro livre
        string[] trees = { "CommonTree_1", "CommonTree_3", "Pine_1", "Pine_3" };
        for (int i = 0; i < 26; i++)
        {
            Vector3 pos = RandomRing(rng, 11f, 34f);
            if (Mathf.Abs(pos.z + 2f) < 4f) continue; // fora da rua de terra
            Place(root.transform, toon, trees[rng.Next(trees.Length)], pos, rng, 0.8f, 1.1f, true);
        }
        Place(root.transform, toon, "TwistedTree_1", new Vector3(14f, 0f, 14f), rng, 0.45f, 0.45f, true);
        Place(root.transform, toon, "TwistedTree_3", new Vector3(-20f, 0f, -14f), rng, 0.45f, 0.45f, true);

        // Pedras grandes (algumas em cima do patamar)
        string[] rocks = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
        for (int i = 0; i < 10; i++)
        {
            Place(root.transform, toon, rocks[rng.Next(rocks.Length)], RandomRing(rng, 6f, 30f), rng, 0.5f, 1f, true);
        }
        Place(root.transform, toon, "Rock_Medium_2", new Vector3(-17f, 1.5f, 13f), rng, 0.7f, 0.7f, true);

        // Arbustos, grama, flores, plantas e pedrinhas espalhados
        string[] small =
        {
            "Bush_Common", "Bush_Common_Flowers", "Bush_Common",
            "Flower_3_Group", "Flower_4_Group", "Plant_1", "Mushroom_Common", "Pebble_Round_1", "Pebble_Square_2",
        };
        for (int i = 0; i < 110; i++)
        {
            Vector3 pos = RandomRing(rng, 2.5f, 32f);
            if (Mathf.Abs(pos.z + 2f) < 2.6f) continue;
            Place(root.transform, toon, small[rng.Next(small.Length)], pos, rng, 0.6f, 1f, false);
        }
    }

    private static Vector3 RandomRing(System.Random rng, float minRadius, float maxRadius)
    {
        float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
        float radius = Mathf.Lerp(minRadius, maxRadius, Mathf.Sqrt((float)rng.NextDouble()));
        return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
    }

    internal static GameObject Place(Transform parent, Shader toon, string model, Vector3 position, System.Random rng,
        float minScale, float maxScale, bool collider)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KitDir + "/Models/" + model + ".fbx");
        if (prefab == null)
        {
            Debug.LogWarning("Modelo não encontrado: " + model);
            return null;
        }

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
        go.transform.localScale *= Mathf.Lerp(minScale, maxScale, (float)rng.NextDouble());

        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = ToonFromKit(toon, mats[i]);
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        if (collider)
        {
            // Colisão simples na base (tronco ou pedra)
            CapsuleCollider capsule = go.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f / go.transform.localScale.x;
            capsule.height = 3f;
            capsule.center = new Vector3(0f, 1.5f, 0f);
        }
        return go;
    }

    // Cria (uma vez) a versão "pixel toon" de cada material do kit, com a mesma textura
    private static Material ToonFromKit(Shader toon, Material source)
    {
        if (source == null) return null;
        string path = KitMaterialsDir + "/PA3D_" + source.name + ".mat";
        return GetOrCreateMaterial(path, toon, m =>
        {
            m.SetTexture("_BaseMap", source.mainTexture);
            m.SetColor("_ShadowTint", ShadowTint);
            bool noOutline = false;
            foreach (string key in NoOutline)
            {
                if (source.name.StartsWith(key)) noOutline = true;
            }
            m.SetFloat("_OutlineWidth", noOutline ? 0f : 1f);
        });
    }

    internal static void SetKitTexturesToPoint()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { KitDir + "/Textures" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
        }
    }

    // ---------- Vila (sprites do desenvolvedor) ----------

    private static void BuildVillageProps(Material spriteMat)
    {
        GameObject root = new GameObject("VillageSprites");
        AddSpriteProp(root.transform, spriteMat, "Env_House_Blue1", new Vector3(-6f, 0f, 6f));
        AddSpriteProp(root.transform, spriteMat, "Env_Shrine_Torii", new Vector3(6f, 0f, 22f));
        AddSpriteProp(root.transform, spriteMat, "Env_Cart", new Vector3(-3f, 0f, -6.5f));

        Transform lanternA = AddSpriteProp(root.transform, spriteMat, "Env_Lantern_Stone1", new Vector3(3.2f, 0f, 4f));
        Transform lanternB = AddSpriteProp(root.transform, spriteMat, "Env_Lantern_Stone2", new Vector3(8.8f, 0f, 12f));
        AddLanternLight(lanternA);
        AddLanternLight(lanternB);
    }

    private static Transform AddSpriteProp(Transform parent, Material mat, string spriteName, Vector3 position)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(EnvDir + "/" + spriteName + ".png");
        if (sprite == null)
        {
            Debug.LogWarning("Sprite não encontrado: " + spriteName);
            return null;
        }

        GameObject go = new GameObject(spriteName);
        go.transform.SetParent(parent);
        go.transform.position = position;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sharedMaterial = mat;
        sr.shadowCastingMode = ShadowCastingMode.On;
        go.AddComponent<Billboard>();

        BoxCollider box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(sprite.bounds.size.x * 0.8f, 2f, 1f);
        box.center = new Vector3(0f, 1f, 0f);
        return go.transform;
    }

    private static void AddLanternLight(Transform lantern)
    {
        if (lantern == null) return;
        GameObject lightObject = new GameObject("LanternLight");
        lightObject.transform.SetParent(lantern, false);
        lightObject.transform.localPosition = new Vector3(0f, 1.2f, -0.3f);
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = LanternColor;
        light.intensity = 2.5f;
        light.range = 5f;
        light.shadows = LightShadows.None;
    }

    // ---------- Jogador e inimigos ----------

    private static Transform BuildPlayer(Material spriteMat)
    {
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0f, 0.1f, 0f);

        CharacterController controller = player.AddComponent<CharacterController>();
        controller.height = 1.6f;
        controller.radius = 0.35f;
        controller.center = new Vector3(0f, 0.8f, 0f);

        PlayerMovement movement = player.AddComponent<PlayerMovement>();
        SetField(movement, "settings",
            AssetDatabase.LoadAssetAtPath<ScriptableObject>(Root + "/ScriptableObjects/Player/PlayerMovementSettings.asset"));

        GameObject spriteObject = new GameObject("Sprite");
        spriteObject.transform.SetParent(player.transform, false);
        SpriteRenderer sr = spriteObject.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = spriteMat;
        sr.shadowCastingMode = ShadowCastingMode.On;
        spriteObject.AddComponent<Billboard>();

        PlayerAnimationSet animations =
            AssetDatabase.LoadAssetAtPath<PlayerAnimationSet>(Root + "/ScriptableObjects/Player/RoninAnimations.asset");
        if (animations != null && !animations.idle.IsEmpty)
        {
            sr.sprite = animations.idle.frames[0];
        }

        PlayerSpriteAnimator animator = spriteObject.AddComponent<PlayerSpriteAnimator>();
        SetField(animator, "animations", animations);
        SetField(animator, "spriteRenderer", sr);
        SetField(animator, "movement", movement);
        return player.transform;
    }

    private static void BuildEnemies(Material spriteMat)
    {
        GameObject root = new GameObject("Enemies (estáticos)");
        string[] sheets = { "Enemy_OniRed", "Enemy_OniBlue", "Enemy_OniRed", "Elite_OniAlpha", "Enemy_OniBlue" };
        Vector3[] positions =
        {
            new Vector3(-4f, 0f, 2.5f), new Vector3(-5.5f, 0f, -0.5f), new Vector3(4.5f, 0f, -4.5f),
            new Vector3(-8f, 0f, -5f), new Vector3(2f, 0f, 7f),
        };
        for (int i = 0; i < sheets.Length; i++)
        {
            Sprite first = FirstSprite(Root + "/Sprites/" + sheets[i] + ".png");
            if (first == null) continue;
            GameObject go = new GameObject(sheets[i]);
            go.transform.SetParent(root.transform);
            go.transform.position = positions[i];
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = first;
            sr.sharedMaterial = spriteMat;
            sr.shadowCastingMode = ShadowCastingMode.On;
            sr.flipX = positions[i].x > 0f; // olhando para o jogador
            go.AddComponent<Billboard>();
        }
    }

    private static Sprite FirstSprite(string sheetPath)
    {
        Sprite best = null;
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
        {
            if (asset is Sprite sprite && (best == null || string.CompareOrdinal(sprite.name, best.name) < 0))
            {
                best = sprite;
            }
        }
        return best;
    }

    // ---------- Câmera ----------

    private static void BuildCamera(Transform player)
    {
        GameObject camObject = new GameObject("Main Camera");
        camObject.tag = "MainCamera";
        Camera cam = camObject.AddComponent<Camera>();
        cam.orthographic = true;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 120f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.18f, 0.26f);
        cam.allowMSAA = false;

        UniversalAdditionalCameraData data = camObject.AddComponent<UniversalAdditionalCameraData>();
        data.antialiasing = AntialiasingMode.None;
        data.renderPostProcessing = false;

        PixelArtCamera pixelCam = camObject.AddComponent<PixelArtCamera>();
        SetField(pixelCam, "target", player);
        camObject.transform.rotation = Quaternion.Euler(49.6f, 0f, 0f);
        camObject.transform.position = player.position - camObject.transform.forward * 40f;
    }

    // ---------- Raios de luz ----------

    private static void BuildGodRays(Transform player)
    {
        Material mat = GetOrCreateMaterial(MaterialsDir + "/M_GodRays.mat", Shader.Find("JogoJapones/GodRays"), m =>
        {
            m.SetColor("_Color", new Color(1f, 0.82f, 0.55f));
            m.SetFloat("_Intensity", 0.022f);
            m.SetFloat("_BeamScale", 2.2f);
            m.SetFloat("_BeamThreshold", 0.3f);
        });
        GameObject go = new GameObject("GodRays");
        GodRaysVolume volume = go.AddComponent<GodRaysVolume>();
        SetField(volume, "material", mat);
        SetField(volume, "follow", player);
    }

    // ---------- Utilidades ----------

    internal static Material GetOrCreateMaterial(string path, Shader shader, System.Action<Material> setup)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        setup(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void SetField(Object target, string field, Object value)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(field);
        if (prop == null)
        {
            Debug.LogWarning("Campo não encontrado: " + target.GetType().Name + "." + field);
            return;
        }
        prop.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
