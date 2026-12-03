using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Conversão de navegador/celular para PC (Steam): tira das cenas o joystick virtual
/// e o aviso "gire o celular". Rodado uma vez em 01/12/2026; pode rodar de novo sem problema.
/// Menu: JogoJapones > Setup > Converter cenas para PC
/// </summary>
public static class DesktopConversion
{
    private static readonly string[] Scenes =
    {
        "Assets/_Project/Scenes/MainMenu.unity",
        "Assets/_Project/Scenes/Prototype.unity"
    };

    private static readonly string[] MobileObjects = { "MobileJoystick", "OrientationWatcher", "RotateHint" };

    [MenuItem("JogoJapones/Setup/Converter cenas para PC")]
    public static void Convert()
    {
        BuildWindows.ConfigurePlayer();

        foreach (string path in Scenes)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int removed = 0;
            // Procura também objetos desligados (o aviso de girar começa desligado)
            foreach (Transform t in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (t == null || t.gameObject.scene != scene)
                {
                    continue;
                }
                if (System.Array.IndexOf(MobileObjects, t.name) >= 0)
                {
                    Object.DestroyImmediate(t.gameObject);
                    removed++;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[DesktopConversion] " + path + ": " + removed + " objetos de celular removidos.");
        }
    }
}
