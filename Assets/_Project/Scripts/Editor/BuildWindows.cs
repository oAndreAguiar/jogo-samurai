using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Build para Steam: Windows 64 bits (roda no Steam Deck pelo Proton).
/// Sai em Builds/Windows/JogoJapones.exe (pasta ignorada pelo Git).
/// Pelo menu "JogoJapones/Build/Windows (Steam)" ou pela linha de comando:
///   Unity.exe -batchmode -quit -projectPath . -buildTarget Win64 -executeMethod BuildWindows.Build
/// </summary>
public static class BuildWindows
{
    public const string OutputFolder = "Builds/Windows";
    public const string ExeName = "JogoJapones.exe";

    [MenuItem("JogoJapones/Build/Windows (Steam)")]
    public static void Build()
    {
        Build(BuildOptions.None);
    }

    // Versão de diagnóstico: mostra erros e permite ligar o Profiler no jogo rodando
    [MenuItem("JogoJapones/Build/Windows (diagnóstico)")]
    public static void BuildDevelopment()
    {
        Build(BuildOptions.Development);
    }

    /// <summary>Configurações de tela e de player para PC e Steam Deck.</summary>
    [MenuItem("JogoJapones/Setup/Configurar Windows (Steam)")]
    public static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "JogoJapones";
        PlayerSettings.productName = "JogoJapones";

        // Abre em tela cheia na resolução do monitor (no Steam Deck: 1280x800, 16:10)
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultIsNativeResolution = true;
        // Em janela (Alt+Enter), começa com o tamanho da tela do Steam Deck e pode ser redimensionada
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 800;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.allowFullscreenSwitch = true;
        PlayerSettings.visibleInBackground = true;
        // Pausa quando a janela perde o foco (Alt+Tab ou o menu do Steam)
        PlayerSettings.runInBackground = false;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
        }
    }

    private static void Build(BuildOptions buildOptions)
    {
        ConfigurePlayer();

        // Apaga o build anterior para não sobrar arquivo velho
        if (System.IO.Directory.Exists(OutputFolder))
        {
            System.IO.Directory.Delete(OutputFolder, true);
        }

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputFolder + "/" + ExeName,
            target = BuildTarget.StandaloneWindows64,
            options = buildOptions
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log(string.Format("[BuildWindows] {0}: {1:0.0} MB em {2:0} s ({3} cenas)",
            summary.result, summary.totalSize / (1024f * 1024f), summary.totalTime.TotalSeconds, scenes.Length));

        if (summary.result != BuildResult.Succeeded && Application.isBatchMode)
        {
            EditorApplication.Exit(1);
        }
    }
}
