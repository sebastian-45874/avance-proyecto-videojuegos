using UnityEditor;
using UnityEditor.SceneManagement;

internal static class ChasquiCultivosMenu
{
    [MenuItem("Chasqui/Abrir menú de inicio")]
    static void OpenTitleMenu()
    {
        if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/MenuInicio.unity");
    }

    [MenuItem("Chasqui/Abrir Los Cultivos")]
    static void Open()
    {
        if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene("Assets/Scenes/LosCultivos.unity");
    }
}
