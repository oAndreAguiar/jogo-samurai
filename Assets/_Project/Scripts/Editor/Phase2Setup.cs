using UnityEditor;
using UnityEngine;

/// <summary>
/// Cria a Fase 2 (região da Gueixa) no mesmo esquema da Fase 1: Zona 1 → 2 → 3 → Santuário.
/// Por enquanto usa as mesmas zonas, inimigos e mapa da Fase 1 (ainda não há arte própria);
/// o que muda é o chefe do Santuário (Gueixa do Vento) e a luz do Santuário.
/// Também põe as duas fases no GameCatalog, para aparecerem na escolha do menu.
/// Menu: JogoJapones > Setup > Fase 2 (Gueixa)
/// </summary>
public static class Phase2Setup
{
    private const string Root = "Assets/_Project/ScriptableObjects";
    private const string Region1Path = Root + "/World/Region_BambooForest.asset";
    private const string Region2Path = Root + "/World/Region_Phase2.asset";

    [MenuItem("JogoJapones/Setup/Fase 2 (Gueixa)")]
    public static void Setup()
    {
        RegionData region1 = AssetDatabase.LoadAssetAtPath<RegionData>(Region1Path);
        region1.menuLabel = "Fase 1";
        EditorUtility.SetDirty(region1);

        RegionData region2 = AssetDatabase.LoadAssetAtPath<RegionData>(Region2Path);
        if (region2 == null)
        {
            region2 = ScriptableObject.CreateInstance<RegionData>();
            AssetDatabase.CreateAsset(region2, Region2Path);
        }
        region2.menuLabel = "Fase 2";
        region2.displayName = "Bairro das Gueixas"; // nome provisório
        region2.zones = new System.Collections.Generic.List<ZoneData>(region1.zones);
        region2.boss = AssetDatabase.LoadAssetAtPath<EnemyData>(Root + "/Enemies/Boss_Geisha.asset");
        region2.arenaRadius = 15f; // um pouco maior: ela luta de longe
        region2.arenaColor = new Color(0.75f, 0.7f, 0.95f, 0.8f);
        region2.sanctuaryLightColor = new Color(0.8f, 0.78f, 1f);
        region2.sanctuaryAmbientColor = new Color(0.3f, 0.28f, 0.42f);
        region2.bossAttackInterval = 0f; // sem onda de choque: o ataque dela é a rajada de vento
        region2.enrageHealthFraction = 0.5f;
        region2.enrageMultiplier = 1.5f;
        region2.goldMinutes = region1.goldMinutes;
        region2.silverMinutes = region1.silverMinutes;
        EditorUtility.SetDirty(region2);

        GameCatalog catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(Root + "/GameCatalog.asset");
        catalog.regions.Clear();
        catalog.regions.Add(region1);
        catalog.regions.Add(region2);
        // A Gueixa passa a aparecer no Manual de Criaturas
        if (!catalog.creatures.Contains(region2.boss))
        {
            catalog.creatures.Add(region2.boss);
        }
        EditorUtility.SetDirty(catalog);

        AssetDatabase.SaveAssets();
        Debug.Log("[Phase2Setup] Fase 2 pronta (escolha no menu ao apertar Jogar).");
    }
}
