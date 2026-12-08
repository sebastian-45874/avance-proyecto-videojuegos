using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class ChasquiWebBuild
{
    [MenuItem("Chasqui/Generar build web del Avance 2")]
    public static void Build()
    {
        BuildScenes(new[] { "Assets/Scenes/ArenaDeLosQuipus.unity" }, "../El-Pequeno-Chasqui-Web");
    }

    [MenuItem("Chasqui/Generar build web con menú de inicio")]
    public static void BuildWithTitleMenu()
    {
        BuildScenes(new[] { "Assets/Scenes/MenuInicio.unity", "Assets/Scenes/LosCultivos.unity" },
            "../El-Pequeno-Chasqui-Web-Con-Menu");
    }

    static void BuildScenes(string[] scenes, string outputFolder)
    {
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            target = BuildTarget.WebGL,
            locationPathName = Environment.GetEnvironmentVariable("CHASQUI_WEB_PATH") ?? Path.GetFullPath(outputFolder)
        };
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        var result = BuildPipeline.BuildPlayer(options).summary;
        UnityEngine.Debug.Log("CHASQUI WEB BUILD: " + result.result);
        if (UnityEngine.Application.isBatchMode) EditorApplication.Exit(result.result == BuildResult.Succeeded ? 0 : 1);
    }
}
