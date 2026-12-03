using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Coloca na cena Prototype os atalhos de teste (J = Oni Alfa, K = Boss 1, L = Gueixa) com botões na tela.
/// Menu: JogoJapones > Setup > Atalhos de teste
/// </summary>
public static class DebugSetup
{
    private const string Root = "Assets/_Project";
    private const string ScenePath = Root + "/Scenes/Prototype.unity";

    [MenuItem("JogoJapones/Setup/Atalhos de teste")]
    public static void AddDebugSummon()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Transform canvas = GameObject.Find("HUD Canvas").transform;

        Transform old = canvas.Find("DebugSummon");
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        GameObject root = new GameObject("DebugSummon", typeof(RectTransform));
        root.transform.SetParent(canvas, false);
        RectTransform rt = (RectTransform)root.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -236f);
        rt.sizeDelta = new Vector2(630f, 60f);

        Button alpha = SmallButton(root.transform, "AlphaButton", "Alfa (J)", new Vector2(0f, 0f));
        Button boss = SmallButton(root.transform, "BossButton", "Boss (K)", new Vector2(210f, 0f));
        Button geisha = SmallButton(root.transform, "GeishaButton", "Gueixa (L)", new Vector2(420f, 0f));

        DebugSummon summon = root.AddComponent<DebugSummon>();
        SerializedObject so = new SerializedObject(summon);
        so.FindProperty("spawner").objectReferenceValue = Object.FindFirstObjectByType<HordeSpawner>();
        so.FindProperty("alpha").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyData>(Root + "/ScriptableObjects/Enemies/Elite_RedOni.asset");
        so.FindProperty("boss").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyData>(Root + "/ScriptableObjects/Enemies/Boss_KageOni.asset");
        so.FindProperty("alphaButton").objectReferenceValue = alpha;
        so.FindProperty("bossButton").objectReferenceValue = boss;
        so.FindProperty("geisha").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyData>(Root + "/ScriptableObjects/Enemies/Boss_Geisha.asset");
        so.FindProperty("geishaButton").objectReferenceValue = geisha;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Painéis de pausa continuam por cima
        foreach (string panel in new[] { "LevelUpPanel", "FusionPanel", "MapPanel", "VictoryPanel", "GameOverPanel", "RotateHint" })
        {
            Transform p = canvas.Find(panel);
            if (p != null) p.SetAsLastSibling();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[DebugSetup] Atalhos de teste adicionados.");
    }

    private static Button SmallButton(Transform parent, string name, string label, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(190f, 56f);
        go.AddComponent<Image>().color = new Color(0.35f, 0.08f, 0.08f, 0.85f);
        Button button = go.AddComponent<Button>();

        GameObject textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        RectTransform trt = (RectTransform)textGo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        Text text = textGo.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 28;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = label;
        text.raycastTarget = false;
        return button;
    }
}
