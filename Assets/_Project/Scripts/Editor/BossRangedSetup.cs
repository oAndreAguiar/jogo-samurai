using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Monta o arremesso de lanterna do Boss 1 (Kage-Oni):
/// fatia os sprites (arremesso, lanterna voando, explosão), cria o asset do ataque,
/// liga no Boss_KageOni e coloca o EnemyRangedAttackSystem na cena Prototype.
/// Menu: JogoJapones > Setup > Arremesso de lanterna do boss
/// </summary>
public static class BossRangedSetup
{
    private const string Root = "Assets/_Project";
    private const string ScenePath = Root + "/Scenes/Prototype.unity";
    private const string SpriteDir = Root + "/Sprites/";
    private const string AttackPath = Root + "/ScriptableObjects/Enemies/Animations/Boss_Lantern_Throw.asset";

    [MenuItem("JogoJapones/Setup/Arremesso de lanterna do boss")]
    public static void Setup()
    {
        // Mesma escala de pixels do boss (57 px por unidade, pivô nos pés)
        Sprite[] throwFrames = Slice("Boss_Lantern_Throw", 128, 96, 57f, new Vector2(0.5f, 0f));
        Sprite[] shotFrames = Slice("FX_LanternShot", 112, 32, 20f, new Vector2(0.5f, 0.5f));
        Sprite[] boomFrames = Slice("FX_LanternExplosion", 56, 56, 20f, new Vector2(0.5f, 0.5f));

        EnemyRangedAttack attack = AssetDatabase.LoadAssetAtPath<EnemyRangedAttack>(AttackPath);
        if (attack == null)
        {
            attack = ScriptableObject.CreateInstance<EnemyRangedAttack>();
            AssetDatabase.CreateAsset(attack, AttackPath);
        }
        attack.throwClip = new SpriteClip { frames = throwFrames, fps = 10f, loop = false };
        attack.releaseFrame = 3; // 4º quadro: a mão já está vazia
        // O 1º quadro (lanterna sem chama) fica de fora: em voo ela sempre está pegando fogo
        attack.projectileClip = new SpriteClip { frames = shotFrames.Skip(1).ToArray(), fps = 12f, loop = true };
        attack.explosionClip = new SpriteClip { frames = boomFrames, fps = 12f, loop = false };
        attack.projectileScale = 1.3f;
        attack.explosionScale = 1.3f;
        attack.launchHeight = 1.6f;
        EditorUtility.SetDirty(attack);

        EnemyData boss = AssetDatabase.LoadAssetAtPath<EnemyData>(Root + "/ScriptableObjects/Enemies/Boss_KageOni.asset");
        boss.rangedAttack = attack;
        boss.healthBarHeight = 1.7f; // barra de vida logo acima da cabeça
        EditorUtility.SetDirty(boss);
        AssetDatabase.SaveAssets();

        // Sistema na cena
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EnemyRangedAttackSystem system = Object.FindFirstObjectByType<EnemyRangedAttackSystem>();
        if (system == null)
        {
            system = new GameObject("EnemyRangedAttackSystem").AddComponent<EnemyRangedAttackSystem>();
        }
        SerializedObject so = new SerializedObject(system);
        so.FindProperty("spawner").objectReferenceValue = Object.FindFirstObjectByType<HordeSpawner>();
        so.FindProperty("playerHealth").objectReferenceValue = Object.FindFirstObjectByType<PlayerHealth>();
        // Segunda fase lança leques: deixa projéteis suficientes prontos no pool
        so.FindProperty("prewarm").intValue = 12;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Barra de vida sobre o boss
        EnemyHealthBarSystem bars = Object.FindFirstObjectByType<EnemyHealthBarSystem>();
        if (bars == null)
        {
            bars = new GameObject("EnemyHealthBarSystem").AddComponent<EnemyHealthBarSystem>();
        }
        SerializedObject barsSo = new SerializedObject(bars);
        barsSo.FindProperty("spawner").objectReferenceValue = Object.FindFirstObjectByType<HordeSpawner>();
        barsSo.FindProperty("pixel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "UI_Pixel.png");
        barsSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BossRangedSetup] Arremesso de lanterna pronto.");
    }

    // Fatia uma folha de uma linha só em quadros iguais (nomes: Folha_0, Folha_1...)
    internal static Sprite[] Slice(string name, int cellW, int cellH, float ppu, Vector2 pivot)
    {
        string path = SpriteDir + name + ".png";
        AssetDatabase.ImportAsset(path);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        // Tamanho original do PNG (a textura importada pode ter sido redimensionada)
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        int count = width / cellW;
        importer.npotScale = TextureImporterNPOTScale.None;

#pragma warning disable 0618 // "spritesheet" é antigo, mas simples e ainda funciona
        SpriteMetaData[] meta = new SpriteMetaData[count];
        for (int i = 0; i < count; i++)
        {
            meta[i] = new SpriteMetaData
            {
                name = name + "_" + i,
                rect = new Rect(i * cellW, 0, cellW, cellH),
                alignment = (int)SpriteAlignment.Custom,
                pivot = pivot
            };
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritesheet = meta;
#pragma warning restore 0618
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)))
            .ToArray();
    }
}
