using System;
using System.IO;
using UnityEditor;

[InitializeOnLoad]
public static class ChasquiRetest
{
    static ChasquiRetest() { EditorApplication.update += Run; }
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isUpdating || EditorApplication.isCompiling) return;
        const string marker = "../chasqui-retest.local";
        if (!File.Exists(marker)) return;
        bool delivery = File.ReadAllText(marker).Trim() == "delivery";
        File.Delete(marker);
        Environment.SetEnvironmentVariable("CHASQUI_SCREENSHOTS", Path.GetFullPath("../../outputs"));
        if (delivery) ChasquiArenaCheck.BeginDelivery();
        else ChasquiArenaCheck.Begin();
    }
}
