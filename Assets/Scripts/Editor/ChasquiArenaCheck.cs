using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class ChasquiArenaCheck
{
    const string Running = "ChasquiArenaCheck.Running";
    const string DeliveryOnly = "ChasquiArenaCheck.DeliveryOnly";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static int stage;
    static ChasquiArena arena;
    static Vector2 start;
    static Keyboard keyboard;
    static double nextCheck;
    static int nextFrame;
    static InputSettings.EditorInputBehaviorInPlayMode previousInput;
    static InputSettings.BackgroundBehavior previousBackground;
    static bool rewardCaptured;

    static ChasquiArenaCheck() { EditorApplication.update += Tick; }

    [MenuItem("Chasqui/Probar arena y recompensas")]
    public static void Begin() => StartCheck(false);

    [MenuItem("Chasqui/Probar entrega a la guardiana")]
    public static void BeginDelivery() => StartCheck(true);

    static void StartCheck(bool deliveryOnly)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SessionState.SetBool(DeliveryOnly, deliveryOnly);
        EditorSceneManager.OpenScene("Assets/Scenes/ArenaDeLosQuipus.unity");
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        SessionState.SetBool(Running, true);
        stage = 0;
        nextFrame = 0;
        nextCheck = 0;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Running, false) || !EditorApplication.isPlaying ||
            (EditorApplication.timeSinceStartup < nextCheck || Time.frameCount < nextFrame)) return;

        try
        {
            switch (stage++)
            {
                case 0:
                    arena = UnityEngine.Object.FindAnyObjectByType<ChasquiArena>();
                    Require(arena != null, "La escena contiene la arena.");
                    CheckFacingStability();
                    start = arena.player.position;
                    previousInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                    previousBackground = InputSystem.settings.backgroundBehavior;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    typeof(ChasquiArena).GetField("nextSpawn", Hidden).SetValue(arena, float.PositiveInfinity);
                    Require(GameObject.Find("Guardiana de los quipus") == null, "La guardiana no aparece al iniciar.");
                    Require(!arena.TryDeliver(), "Sin quipus no se puede entregar.");
                    foreach (string atlas in new[] { "Chasqui", "Vigia", "Hondero", "Guardiana" })
                        Require(Resources.LoadAll<Sprite>("ChasquiSprites/" + atlas).Length == (atlas == "Guardiana" ? 4 : 16),
                            "Sprites importados: " + atlas);
                    Require(arena.player.GetComponent<SpriteRenderer>().sprite.name == "Chasqui_0_0",
                        "El protagonista muestra el sprite nuevo al empezar.");
                    if (SessionState.GetBool(DeliveryOnly, false)) stage = 3;
                    else arena.WorldClick(start + Vector2.right * 2);
                    break;
                case 1:
                    if (SessionState.GetBool(DeliveryOnly, false))
                    {
                        Require(arena.player.position.x > start.x + .15f, "El Chasqui avanza con su atlas nuevo.");
                        Require(arena.player.GetComponent<SpriteRenderer>().sprite.name.StartsWith("Chasqui_1_", StringComparison.Ordinal),
                            "El sprite cambia al perfil derecho al caminar.");
                        arena.player.GetComponent<ChasquiMovement>().ReleaseTouchInput();
                        stage = 3;
                        break;
                    }
                    Require(Vector2.Distance(arena.player.position, start) < .05f, "El clic en el suelo no mueve al Chasqui.");
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                    break;
                case 2:
                    Require(arena.player.position.x > start.x + .15f, "El teclado mueve al Chasqui.");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    break;
                case 3:
                    if (!SessionState.GetBool(DeliveryOnly, false))
                        Require(arena.player.GetComponent<Rigidbody2D>().linearVelocity.sqrMagnitude < .01f, "Soltar el movimiento detiene al Chasqui.");

                    arena.eliteChance = 1;
                    DropAndCollect();
                    break;
                case 4:
                case 5:
                case 6:
                    int collected = stage - 4;
                    if (collected == 2 && !rewardCaptured)
                    {
                        rewardCaptured = true;
                        if (!SessionState.GetBool(DeliveryOnly, false)) Capture("Progreso-y-recompensa.png");
                        stage--;
                        break;
                    }
                    Require(arena.Quipus == collected && arena.Choosing && Time.timeScale == 0, "Quipu recogido y elección de mejora " + collected);
                    Require(GameObject.Find("Guardiana de los quipus") == null, "La guardiana espera a que se cierre la última bendición.");
                    arena.ChoosePower(collected - 1);
                    Require(Time.timeScale == 1, "La mejora reanuda la partida.");
                    if (collected < 3) DropAndCollect();
                    else
                    {
                        var guardian = GameObject.Find("Guardiana de los quipus");
                        Require(guardian != null, "La guardiana aparece tras la tercera bendición.");
                        Require(guardian.GetComponent<SpriteRenderer>().sprite.name == "Guardiana_0_1", "La guardiana aparece saludando con su sprite nuevo.");
                        Vector2 point = guardian.transform.position;
                        Require(!Physics2D.OverlapCircle(point, .35f, LayerMask.GetMask("Obstaculos")), "La entrada de la casa está despejada.");
                        arena.player.position = point + Vector2.down * 3f;
                        Require(!arena.TryDeliver(), "La entrega exige acercarse a la guardiana.");
                        arena.player.position = point + Vector2.down * .65f;
                    }
                    break;
                case 7:
                    Require(!(bool)typeof(ChasquiArena).GetField("won", Hidden).GetValue(arena), "Acercarse no completa la misión automáticamente.");
                    Require(GameObject.Find("Guardiana de los quipus").GetComponent<SpriteRenderer>().sprite.name == "Guardiana_0_0",
                        "La guardiana conserva el diseño aprobado cuando el jugador se acerca.");
                    Capture("Guardiana-integrada.png");
                    break;
                case 8:
                    Require(arena.TryDeliver(), "La interacción entrega los tres quipus.");
                    Require((bool)typeof(ChasquiArena).GetField("won", Hidden).GetValue(arena), "La entrega completa la misión.");
                    Finish(null);
                    break;
            }
            nextCheck = EditorApplication.timeSinceStartup + .8;
            nextFrame = Time.frameCount + 4;
        }
        catch (Exception error) { Finish(error); }
    }

    static void CheckFacingStability()
    {
        Type gait = typeof(ChasquiArena).Assembly.GetType("ChasquiEnemyGait", true);
        MethodInfo facing = gait.GetMethod("StableFacing", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (int initial in new[] { 1, 2 })
        {
            int current = initial;
            for (int tick = 0; tick < 30; tick++)
                current = (int)facing.Invoke(null, new object[] { new Vector2(1f, tick % 2 == 0 ? .98f : 1.02f), current });
            Require(current == initial, "El enemigo mantiene su orientación cerca de una diagonal.");
        }
        Require((int)facing.Invoke(null, new object[] { Vector2.left, 1 }) == 3,
            "Un giro real a la izquierda cambia la dirección del enemigo.");
    }

    static void DropAndCollect()
    {
        Require(arena.SpawnEnemy(), "Aparece un portador.");
        var enemies = (IList)typeof(ChasquiArena).GetField("enemies", Hidden).GetValue(arena);
        var enemy = enemies[enemies.Count - 1];
        var go = (GameObject)enemy.GetType().GetField("go").GetValue(enemy);
        Require(go.GetComponentInChildren<SpriteRenderer>().sprite.name.EndsWith("_0_0", StringComparison.Ordinal),
            "El enemigo aparece con el reposo de su atlas nuevo.");
        Vector3 drop = go.transform.position + Vector3.up * .2f;
        typeof(ChasquiArena).GetMethod("DamageEnemy", Hidden).Invoke(arena, new object[] { enemies.Count - 1, 100 });
        arena.player.position = drop;
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        Debug.Log("CHASQUI OK: " + message);
    }

    static void Capture(string name)
    {
        string directory = Environment.GetEnvironmentVariable("CHASQUI_SCREENSHOTS");
        if (!string.IsNullOrEmpty(directory))
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, name));
    }

    static void Finish(Exception error)
    {
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        InputSystem.settings.editorInputBehaviorInPlayMode = previousInput;
        InputSystem.settings.backgroundBehavior = previousBackground;
        rewardCaptured = false;
        SessionState.SetBool(Running, false);
        stage = 0;
        if (error != null) Debug.LogException(error);
        if (Application.isBatchMode) EditorApplication.Exit(error == null ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }
}
