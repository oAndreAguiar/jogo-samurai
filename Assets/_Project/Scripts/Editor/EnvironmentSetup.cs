using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Monta o cenário da vila (Floresta de Bambu / vila Edo) na cena Prototype usando só a folha de
/// assets do desenvolvedor (recortes em Sprites/Environment). Não recria a cena: só troca o chão,
/// tira os blocos cinza provisórios e coloca construções e objetos.
/// Menu: JogoJapones > Setup > Montar vila (cenário)
/// </summary>
public static class EnvironmentSetup
{
    private const string Root = "Assets/_Project";
    private const string EnvDir = Root + "/Sprites/Environment";
    private const string ScenePath = Root + "/Scenes/Prototype.unity";

    // Pixels por metro: construções e árvores maiores, objetos pequenos um pouco menores na tela
    private const float BuildingPpu = 34f;
    private const float PropPpu = 48f;

    // Canal com ponte ao sul da vila
    private const bool BuildCanal = false;

    // Chão: o mapa vai de -MapHalf a +MapHalf; a máscara tem MaskPixelsPerMeter pixels por metro
    private const float MapHalf = 50f;
    private const int MaskPixelsPerMeter = 4;
    private const string GeneratedDir = EnvDir + "/Generated";
    private const string MaskPath = GeneratedDir + "/Village_GroundMask.png";
    private const string NoisePath = GeneratedDir + "/Village_GroundNoise.png";

    // Traçado das ruas (metros). Cada rua é uma linha com largura; a pedra fica por cima da terra.
    private struct StreetLine
    {
        public Vector2 from;
        public Vector2 to;
        public float width;
        public StreetLine(float x1, float z1, float x2, float z2, float width)
        {
            from = new Vector2(x1, z1);
            to = new Vector2(x2, z2);
            this.width = width;
        }
    }

    private static readonly StreetLine[] DirtStreets =
    {
        new StreetLine(-52f, 0f, 52f, 0f, 5f),       // rua de terra principal (leste-oeste)
        new StreetLine(-52f, -26f, 52f, -26f, 3.5f), // viela sul
        new StreetLine(-48f, 14f, 48f, 14f, 3.5f),   // viela norte, em frente ao bairro do santuário
        new StreetLine(-22f, -46f, -22f, 14f, 3.5f), // viela oeste
        new StreetLine(22f, -46f, 22f, 14f, 3.5f),   // viela leste
    };

    private static readonly StreetLine[] StoneStreets =
    {
        new StreetLine(0f, -52f, 0f, 16f, 6f),       // rua de pedra (norte-sul) até a praça
        new StreetLine(-11f, 20.5f, 11f, 20.5f, 11f),  // praça em frente ao santuário
    };

    [MenuItem("JogoJapones/Setup/Montar vila (cenário)")]
    public static void BuildVillage()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        ImportGroundTextures();
        ImportSprites();

        // ---- Chão: grama, terra e pedra num material só, escolhidos pela máscara do mapa ----
        GameObject groundObject = GameObject.Find("Ground");
        Material ground = BuildGroundMaterial();
        if (groundObject != null)
        {
            groundObject.GetComponent<MeshRenderer>().sharedMaterial = ground;
        }

        // Tira os blocos cinza provisórios (degrau, rampa, torii de cubos)
        GameObject oldBlocks = GameObject.Find("Blocks");
        if (oldBlocks != null)
        {
            Object.DestroyImmediate(oldBlocks);
        }
        GameObject oldVillage = GameObject.Find("Village");
        if (oldVillage != null)
        {
            Object.DestroyImmediate(oldVillage);
        }

        Transform village = new GameObject("Village").transform;
        Quaternion faceCamera = Quaternion.Euler(50f, 0f, 0f); // mesma inclinação da câmera do jogo

        // ---- Bordas do mapa: paredes invisíveis (o chão vai de -50 a +50) ----
        Transform bounds = Child(village, "MapBounds");
        const float half = MapHalf;
        BoundsWall(bounds, "North", new Vector3(0f, 0f, half + 0.5f), new Vector3(half * 2f + 2f, 6f, 1f));
        BoundsWall(bounds, "South", new Vector3(0f, 0f, -half - 0.5f), new Vector3(half * 2f + 2f, 6f, 1f));
        BoundsWall(bounds, "East", new Vector3(half + 0.5f, 0f, 0f), new Vector3(1f, 6f, half * 2f + 2f));
        BoundsWall(bounds, "West", new Vector3(-half - 0.5f, 0f, 0f), new Vector3(1f, 6f, half * 2f + 2f));

        // ---- Canal (leste-oeste, ao sul) com ponte na rua principal ----
        // Desligado em 01/12/2026 (estava bugando). As peças continuam em Sprites/Environment;
        // para voltar, troque BuildCanal para true e rode o menu de novo.
        if (BuildCanal)
        {
            Transform water = Child(village, "Water");
            const float canalZ = -32f;
            const float canalWidth = 6f;
            Material canal = StreetMaterial("M_Canal", "Env_Ground_CanalStraight");
            Street(water, "Canal", new Vector3(0f, 0.03f, canalZ), new Vector2(100f, canalWidth), canal, canalWidth);
            // Paredes invisíveis na água (não dá para atravessar a nado), com passagem na ponte
            const float bridgeGap = 1.8f;
            CanalWall(water, "CanalWall_West", -50f, -bridgeGap, canalZ);
            CanalWall(water, "CanalWall_East", bridgeGap, 50f, canalZ);
            // Ponte vertical sobre o canal: pé na margem sul, desenhada por baixo dos personagens
            GameObject bridge = Place(water, "Bridge_Vertical", new Vector3(0f, 0f, canalZ - 4f), faceCamera, 42f);
            bridge.GetComponentInChildren<SpriteRenderer>().sortingOrder = -5;
            bridge.isStatic = true;
        }

        // ---- Construções (com colisão na base) ----
        // As casas ficam de frente para a rua ao sul delas (a câmera olha para o norte).
        Transform buildings = Child(village, "Buildings");
        // Praça do santuário, no fim da rua de pedra
        Building(buildings, "Shrine_Torii", new Vector3(0f, 0f, 28f), faceCamera, 3f);
        // Fileira ao norte da rua de terra (z = 0)
        Building(buildings, "Longhouse", new Vector3(-36f, 0f, 4.5f), faceCamera, 3.5f);
        Building(buildings, "House_Blue1", new Vector3(-16.5f, 0f, 4.5f), faceCamera, 3.5f);
        Building(buildings, "Shop_Wood1", new Vector3(-8.5f, 0f, 4.5f), faceCamera, 3.5f);
        Building(buildings, "Shop_Wood2", new Vector3(8.5f, 0f, 4.5f), faceCamera, 3.5f);
        Building(buildings, "House_Blue2", new Vector3(16.5f, 0f, 4.5f), faceCamera, 3.5f);
        Building(buildings, "Storehouse_White", new Vector3(30f, 0f, 4.5f), faceCamera, 3.5f);
        Building(buildings, "House_Blue1", new Vector3(39f, 0f, 4.5f), faceCamera, 3.5f);
        // Fileira ao norte da viela sul (z = -26)
        Building(buildings, "House_Blue2", new Vector3(-42f, 0f, -22.5f), faceCamera, 3.5f);
        Building(buildings, "Shop_Wood2", new Vector3(-32f, 0f, -22.5f), faceCamera, 3.5f);
        Building(buildings, "Storehouse_White", new Vector3(-15.5f, 0f, -22.5f), faceCamera, 3.5f);
        Building(buildings, "House_Blue1", new Vector3(-7.5f, 0f, -22.5f), faceCamera, 3.5f);
        Building(buildings, "Shop_Wood1", new Vector3(8.5f, 0f, -22.5f), faceCamera, 3.5f);
        Building(buildings, "House_Blue2", new Vector3(16.5f, 0f, -22.5f), faceCamera, 3.5f);
        Building(buildings, "Longhouse", new Vector3(37f, 0f, -22.5f), faceCamera, 3.5f);
        // Bairro norte, ao lado da praça (de frente para a viela z = 14)
        Building(buildings, "House_Blue2", new Vector3(-31f, 0f, 17.5f), faceCamera, 3.5f);
        Building(buildings, "Storehouse_White", new Vector3(-40f, 0f, 17.5f), faceCamera, 3.5f);
        Building(buildings, "Shop_Wood1", new Vector3(31f, 0f, 17.5f), faceCamera, 3.5f);
        Building(buildings, "House_Blue1", new Vector3(40f, 0f, 17.5f), faceCamera, 3.5f);

        // Muros e cercas fechando os quintais (atrás das fileiras)
        Building(buildings, "Wall_StoneCorner", new Vector3(-44f, 0f, 30f), faceCamera, 2f);
        Building(buildings, "Wall_StoneSmall", new Vector3(-13f, 0f, 22f), faceCamera, 1.5f);
        Building(buildings, "Wall_StoneSmall", new Vector3(13f, 0f, 22f), faceCamera, 1.5f);
        Building(buildings, "Fence_Wood1", new Vector3(-17f, 0f, 12f), faceCamera, 1.2f);
        Building(buildings, "Fence_Wood2", new Vector3(-9f, 0f, 12f), faceCamera, 1.2f);
        Building(buildings, "Fence_Wood1", new Vector3(9f, 0f, 12f), faceCamera, 1.2f);
        Building(buildings, "Fence_Wood3", new Vector3(17f, 0f, 12f), faceCamera, 1.2f);
        Building(buildings, "Fence_Wood3", new Vector3(-16f, 0f, -15f), faceCamera, 1.2f);
        Building(buildings, "Fence_Wood1", new Vector3(-8f, 0f, -15f), faceCamera, 1.2f);
        Building(buildings, "Fence_Wood2", new Vector3(8f, 0f, -15f), faceCamera, 1.2f);
        Building(buildings, "Fence_Wood1", new Vector3(16f, 0f, -15f), faceCamera, 1.2f);

        // ---- Natureza e objetos ----
        Transform props = Child(village, "Props");
        // Borda do mapa fechada por mata: pinheiros e bordos no norte e nas laterais, bambu e pedras no sul
        for (float x = -45f; x <= 45f; x += 7.5f)
        {
            Prop(props, Mathf.Abs(x) % 15f < 1f ? "Tree_Maple" : "Tree_Pine", new Vector3(x + Jitter(x, 1.5f), 0f, 45.5f + Jitter(x + 3f, 1f)), faceCamera, BuildingPpu, 0.6f);
        }
        for (float z = -38f; z <= 38f; z += 6.5f)
        {
            if (Mathf.Abs(z) < 3.5f || Mathf.Abs(z + 26f) < 3f) continue; // deixa a saída das ruas aberta
            string tree = Mathf.Abs(z) % 13f < 1f ? "Bamboo" : "Tree_Pine";
            Prop(props, tree, new Vector3(-46.5f + Jitter(z, 1f), 0f, z), faceCamera, BuildingPpu, 0.6f);
            Prop(props, tree, new Vector3(46.5f + Jitter(z + 5f, 1f), 0f, z + 2f), faceCamera, BuildingPpu, 0.6f);
        }
        for (float x = -44f; x <= 44f; x += 5f)
        {
            if (Mathf.Abs(x) < 5f) continue; // fim da rua de pedra
            bool rock = Mathf.Abs(x) % 20f < 3f;
            Prop(props, rock ? "Rocks" : "Bamboo", new Vector3(x + Jitter(x, 1f), 0f, -47f), faceCamera, rock ? PropPpu : BuildingPpu, 0.5f);
        }
        // Árvores dentro da vila (quintais e praça)
        Vector3[] pines = { new Vector3(-25f, 0f, 9f), new Vector3(26f, 0f, 9f), new Vector3(-36f, 0f, -12f), new Vector3(36f, 0f, -11f),
                            new Vector3(-28f, 0f, 28f), new Vector3(28f, 0f, 28f), new Vector3(-9f, 0f, -37f), new Vector3(-15f, 0f, 36f), new Vector3(16f, 0f, 38f) };
        foreach (Vector3 p in pines) Prop(props, "Tree_Pine", p, faceCamera, BuildingPpu, 0.6f);
        Vector3[] maples = { new Vector3(-13f, 0f, 18f), new Vector3(13f, 0f, 17f), new Vector3(-27f, 0f, -36f), new Vector3(27f, 0f, -37f),
                             new Vector3(-12f, 0f, -9f), new Vector3(40f, 0f, 30f) };
        foreach (Vector3 p in maples) Prop(props, "Tree_Maple", p, faceCamera, BuildingPpu, 0.5f);
        Vector3[] bamboo = { new Vector3(-38f, 0f, 30f), new Vector3(-35f, 0f, 31f), new Vector3(12f, 0f, -9f), new Vector3(14f, 0f, -11f),
                             new Vector3(-40f, 0f, -36f), new Vector3(40f, 0f, -36f),
                             new Vector3(-6f, 0f, 37f), new Vector3(-3.5f, 0f, 38f), new Vector3(7f, 0f, 36f) };
        foreach (Vector3 p in bamboo) Prop(props, "Bamboo", p, faceCamera, BuildingPpu, 0.4f);
        // Lanternas de pedra em fila na rua principal e em volta da praça
        for (float z = -40f; z <= 8f; z += 12f)
        {
            Prop(props, "Lantern_Stone1", new Vector3(-4.2f, 0f, z), faceCamera, PropPpu, 0.4f);
            Prop(props, "Lantern_Stone2", new Vector3(4.2f, 0f, z), faceCamera, PropPpu, 0.4f);
        }
        Prop(props, "Lantern_Stone1", new Vector3(-6f, 0f, 25f), faceCamera, PropPpu, 0.4f);
        Prop(props, "Lantern_Stone2", new Vector3(6f, 0f, 25f), faceCamera, PropPpu, 0.4f);
        // Carroça, bancos, vasos e pedras nas ruas e quintais
        Prop(props, "Cart", new Vector3(-27f, 0f, -4f), faceCamera, PropPpu, 1f);
        Prop(props, "Bench1", new Vector3(-8f, 0f, 16f), faceCamera, PropPpu, 0f);
        Prop(props, "Bench2", new Vector3(8f, 0f, 16f), faceCamera, PropPpu, 0f);
        Prop(props, "Bench1", new Vector3(26f, 0f, -30f), faceCamera, PropPpu, 0f);
        Prop(props, "Plant_Pot1", new Vector3(-12.5f, 0f, 3.5f), faceCamera, PropPpu, 0f);
        Prop(props, "Plant_Pot2", new Vector3(12.5f, 0f, 3.5f), faceCamera, PropPpu, 0f);
        Prop(props, "Plant_PotSmall", new Vector3(-11.5f, 0f, -23f), faceCamera, PropPpu, 0f);
        Prop(props, "Plant_Pot1", new Vector3(12.5f, 0f, -23f), faceCamera, PropPpu, 0f);
        Prop(props, "Plant_Pot2", new Vector3(35f, 0f, 3.5f), faceCamera, PropPpu, 0f);
        Prop(props, "Rocks", new Vector3(31f, 0f, -6f), faceCamera, PropPpu, 0.6f);
        Prop(props, "Rocks", new Vector3(-31f, 0f, 9f), faceCamera, PropPpu, 0.6f);
        Prop(props, "Rocks", new Vector3(18f, 0f, 30f), faceCamera, PropPpu, 0.6f);
        Prop(props, "Rocks", new Vector3(-24f, 0f, 38f), faceCamera, PropPpu, 0.6f);
        Prop(props, "Cart", new Vector3(30f, 0f, 36f), faceCamera, PropPpu, 1f);

        // ---- Ordem de desenho pelo pé (quem está atrás de uma casa fica escondido) ----
        GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
        GraphicsSettings.transparencySortAxis = new Vector3(0f, 0f, 1f);
        Camera main = Camera.main;
        if (main != null)
        {
            main.transparencySortMode = TransparencySortMode.CustomAxis;
            main.transparencySortAxis = new Vector3(0f, 0f, 1f);
        }
        GameObject player = GameObject.Find("Player");
        if (player != null)
        {
            foreach (SpriteRenderer sr in player.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.spriteSortPoint = SpriteSortPoint.Pivot;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[EnvironmentSetup] Vila montada.");
    }

    // Tira um print da câmera do jogo (para conferir sem abrir o editor)
    public static void CaptureScreenshot()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Camera cam = Camera.main;
        RenderTexture rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        Texture2D shot = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        shot.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        string path = System.Environment.GetEnvironmentVariable("SCREENSHOT_PATH") ?? "Temp/village.png";
        File.WriteAllBytes(path, shot.EncodeToPNG());
    }

    // ---------------- montagem ----------------

    private static Transform Child(Transform parent, string name)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    private static void Street(Transform parent, string name, Vector3 center, Vector2 size, Material material)
    {
        Street(parent, name, center, size, material, 3f);
    }

    // Parede invisível na borda do mapa
    private static void BoundsWall(Transform parent, string name, Vector3 position, Vector3 size)
    {
        GameObject wall = new GameObject("Bounds_" + name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = position;
        BoxCollider box = wall.AddComponent<BoxCollider>();
        box.size = size;
        box.center = new Vector3(0f, size.y * 0.5f, 0f);
        wall.isStatic = true;
    }

    // Caixa invisível ao longo do canal, de xMin a xMax
    private static void CanalWall(Transform parent, string name, float xMin, float xMax, float z)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(parent, false);
        wall.transform.position = new Vector3((xMin + xMax) * 0.5f, 0f, z);
        BoxCollider box = wall.AddComponent<BoxCollider>();
        box.size = new Vector3(xMax - xMin, 1.5f, 4.4f);
        box.center = new Vector3(0f, 0.75f, 0f);
        wall.isStatic = true;
    }

    // tileSize: metros que um ladrilho da textura ocupa no chão
    private static void Street(Transform parent, string name, Vector3 center, Vector2 size, Material material, float tileSize)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        Object.DestroyImmediate(quad.GetComponent<Collider>()); // a rua é só visual; o chão já tem colisão
        quad.transform.SetParent(parent, false);
        quad.transform.position = center;
        quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = new Vector3(size.x, size.y, 1f);
        MeshRenderer mr = quad.GetComponent<MeshRenderer>();
        // Cada rua com o próprio material para o ladrilho acompanhar o tamanho (um a cada 3 m)
        Material instance = new Material(material) { name = material.name + "_" + name };
        instance.SetTextureScale("_BaseMap", new Vector2(size.x / tileSize, size.y / tileSize));
        string path = Root + "/Materials/" + instance.name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(instance, path);
        mr.sharedMaterial = instance;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        quad.isStatic = true;
    }

    // Construção: sprite em pé virado para a câmera + caixa de colisão na base
    private static void Building(Transform parent, string sprite, Vector3 position, Quaternion faceCamera, float colliderHeight)
    {
        GameObject root = Place(parent, sprite, position, faceCamera, BuildingPpu);
        Sprite s = Load<Sprite>("Env_" + sprite);
        float width = s.rect.width / BuildingPpu;
        // A base desenhada (3/4) ocupa mais ou menos metade da altura do desenho em profundidade
        float height = s.rect.height / BuildingPpu;
        // A base do desenho (3/4) ocupa ~metade de baixo da imagem; com a câmera a 50°,
        // cada metro da imagem vira ~1,3 m de chão em profundidade
        float depth = Mathf.Max(1f, height * 0.62f);
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.size = new Vector3(width * 0.92f, colliderHeight, depth);
        box.center = new Vector3(0f, colliderHeight * 0.5f, depth * 0.5f);
        root.isStatic = true;
    }

    // Objeto: sprite em pé; colisão pequena opcional (tronco, lanterna, pedra)
    private static void Prop(Transform parent, string sprite, Vector3 position, Quaternion faceCamera, float ppu, float colliderRadius)
    {
        GameObject root = Place(parent, sprite, position, faceCamera, ppu);
        if (colliderRadius > 0f)
        {
            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.radius = colliderRadius;
            capsule.height = 2f;
            capsule.center = new Vector3(0f, 1f, colliderRadius);
        }
        root.isStatic = true;
    }

    private static GameObject Place(Transform parent, string sprite, Vector3 position, Quaternion faceCamera, float ppu)
    {
        GameObject root = new GameObject(sprite);
        root.transform.SetParent(parent, false);
        root.transform.position = position;
        GameObject visual = new GameObject("Sprite");
        visual.transform.SetParent(root.transform, false);
        visual.transform.rotation = faceCamera;
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = Load<Sprite>("Env_" + sprite);
        sr.spriteSortPoint = SpriteSortPoint.Pivot;
        // Recortes estão em BuildingPpu ou PropPpu; ajusta a escala se este objeto usar outro valor
        float importedPpu = sr.sprite.pixelsPerUnit;
        visual.transform.localScale = Vector3.one * (importedPpu / ppu);
        return root;
    }

    // ---------------- chão ----------------

    // Monta o material do chão: ladrilhos sem emenda + máscara das ruas + ruído das bordas
    private static Material BuildGroundMaterial()
    {
        Directory.CreateDirectory(GeneratedDir);
        WriteGroundMask();
        WriteNoise();
        AssetDatabase.ImportAsset(MaskPath);
        AssetDatabase.ImportAsset(NoisePath);
        SetDataTextureImport(MaskPath, TextureWrapMode.Clamp);
        SetDataTextureImport(NoisePath, TextureWrapMode.Repeat);

        string path = Root + "/Materials/M_GroundSplat.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("JogoJapones/GroundSplat"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("_GrassTex", Load<Texture2D>("Env_Ground_GrassTile"));
        m.SetTexture("_DirtTex", Load<Texture2D>("Env_Ground_DirtTile"));
        m.SetTexture("_StoneTex", Load<Texture2D>("Env_Ground_StoneTile"));
        m.SetTexture("_MaskTex", AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath));
        m.SetTexture("_NoiseTex", AssetDatabase.LoadAssetAtPath<Texture2D>(NoisePath));
        m.SetVector("_MapRect", new Vector4(-MapHalf, -MapHalf, MapHalf * 2f, MapHalf * 2f));
        EditorUtility.SetDirty(m);
        return m;
    }

    // Máscara: R = terra, G = pedra. Valor 0,5 é a borda da rua; a transição suave deixa o ruído
    // do shader entortar a borda.
    private static void WriteGroundMask()
    {
        int size = Mathf.RoundToInt(MapHalf * 2f * MaskPixelsPerMeter);
        Texture2D mask = new Texture2D(size, size, TextureFormat.RGB24, false);
        Color32[] pixels = new Color32[size * size];
        const float softness = 2.5f; // metros de transição dos dois lados da borda
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(-MapHalf + (x + 0.5f) / MaskPixelsPerMeter, -MapHalf + (y + 0.5f) / MaskPixelsPerMeter);
                // Ruas um pouco tortas: a largura varia devagar ao longo do mapa
                float wobble = (Mathf.PerlinNoise(p.x * 0.07f + 13f, p.y * 0.07f + 7f) - 0.5f) * 1.4f;
                float dirt = Mathf.Clamp01(0.5f - (DistanceToStreets(p, DirtStreets) - wobble) / (softness * 2f));
                float stone = Mathf.Clamp01(0.5f - (DistanceToStreets(p, StoneStreets) - wobble * 0.4f) / (softness * 2f));
                pixels[y * size + x] = new Color32((byte)(dirt * 255f), (byte)(stone * 255f), 0, 255);
            }
        }
        mask.SetPixels32(pixels);
        File.WriteAllBytes(MaskPath, mask.EncodeToPNG());
        Object.DestroyImmediate(mask);
    }

    // Distância (com sinal: negativa dentro) até a rua mais próxima
    private static float DistanceToStreets(Vector2 p, StreetLine[] streets)
    {
        float best = float.MaxValue;
        foreach (StreetLine s in streets)
        {
            Vector2 a = s.from;
            Vector2 b = s.to;
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            Vector2 closest = a + ab * t;
            // Ponta reta (retângulo) em vez de arredondada
            Vector2 dir = ab.normalized;
            Vector2 d = p - closest;
            float along = Mathf.Abs(Vector2.Dot(p - (a + b) * 0.5f, dir)) - ab.magnitude * 0.5f;
            float across = Mathf.Abs(dir.x * d.y - dir.y * d.x) - s.width * 0.5f;
            float distance = Mathf.Max(along, across);
            best = Mathf.Min(best, distance);
        }
        return best;
    }

    // Ruído de valor que se repete sem emenda (64x64), para as bordas das ruas
    private static void WriteNoise()
    {
        const int size = 64;
        Texture2D noise = new Texture2D(size, size, TextureFormat.RGB24, false);
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float v = 0f;
                float amplitude = 0.5f;
                for (int octave = 0, cells = 4; octave < 3; octave++, cells *= 2)
                {
                    v += TileableValueNoise(x * cells / (float)size, y * cells / (float)size, cells, octave) * amplitude;
                    amplitude *= 0.5f;
                }
                byte b = (byte)(Mathf.Clamp01(v / 0.875f) * 255f);
                pixels[y * size + x] = new Color32(b, b, b, 255);
            }
        }
        noise.SetPixels32(pixels);
        File.WriteAllBytes(NoisePath, noise.EncodeToPNG());
        Object.DestroyImmediate(noise);
    }

    private static float TileableValueNoise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        float fx = x - x0;
        float fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);
        float a = Hash(x0 % period, y0 % period, seed);
        float b = Hash((x0 + 1) % period, y0 % period, seed);
        float c = Hash(x0 % period, (y0 + 1) % period, seed);
        float d = Hash((x0 + 1) % period, (y0 + 1) % period, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 2147483647;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }

    // Deslocamento fixo (sempre igual para o mesmo valor) para as árvores não ficarem em fila perfeita
    private static float Jitter(float seed, float amount)
    {
        return (Hash(Mathf.RoundToInt(seed * 10f), 7, 3) - 0.5f) * 2f * amount;
    }

    private static void SetDataTextureImport(string path, TextureWrapMode wrap)
    {
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = wrap;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    // ---------------- importação ----------------

    private static void ImportGroundTextures()
    {
        foreach (string name in new[] { "Env_Ground_Grass", "Env_Ground_DirtPlain", "Env_Ground_StonePlain",
                                         "Env_Ground_Dirt", "Env_Ground_Stone", "Env_Ground_GrassDirt", "Env_Ground_Canal",
                                         "Env_Ground_CanalStraight", "Env_Ground_CanalVertical",
                                         "Env_Ground_GrassTile", "Env_Ground_DirtTile", "Env_Ground_StoneTile" })
        {
            string path = EnvDir + "/" + name + ".png";
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) continue;
            importer.textureType = TextureImporterType.Default;
            importer.filterMode = FilterMode.Point;
            // Os ladrilhos novos (*Tile) já não têm emenda e se repetem; os antigos espelham
            importer.wrapMode = name.EndsWith("Tile") ? TextureWrapMode.Repeat : TextureWrapMode.Mirror;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    private static void ImportSprites()
    {
        foreach (string file in Directory.GetFiles(EnvDir, "Env_*.png"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            if (name.StartsWith("Env_Ground_")) continue;
            string path = EnvDir + "/" + name + ".png";
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool small = name.Contains("Bridge_") || name.Contains("Lantern") || name.Contains("Bench") || name.Contains("Plant") || name.Contains("Rocks") || name.Contains("Cart");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = small ? PropPpu : BuildingPpu;
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter; // pivô no pé
            importer.SetTextureSettings(settings);
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    private static Material StreetMaterial(string name, string texture)
    {
        Material m = LoadOrCreateMaterial(name);
        m.SetTexture("_BaseMap", Load<Texture2D>(texture));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.05f);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material LoadOrCreateMaterial(string name)
    {
        string path = Root + "/Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    private static T Load<T>(string name) where T : Object
    {
        return AssetDatabase.LoadAssetAtPath<T>(EnvDir + "/" + name + ".png");
    }
}
