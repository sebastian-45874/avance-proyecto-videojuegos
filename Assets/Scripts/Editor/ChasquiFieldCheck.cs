using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
internal static class ChasquiFieldCheck
{
    const string Running = "ChasquiFieldCheck.Running";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static IEnumerator check;
    static double deadline;
    static string step;
    static Keyboard keyboard;

    static ChasquiFieldCheck()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.ExitingPlayMode) return;
            SessionState.SetBool(Running, false);
            check = null;
            RemoveKeyboard();
        };
    }

    [MenuItem("Chasqui/Probar la misión completa")]
    static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/LosCultivos.unity");
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        SessionState.SetBool(Running, true);
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!SessionState.GetBool(Running, false) || !EditorApplication.isPlaying || Time.frameCount < 4)
            return;
        if (check == null)
        {
            check = Check();
            deadline = EditorApplication.timeSinceStartup + 185;
        }
        try
        {
            Require(EditorApplication.timeSinceStartup < deadline, "La prueba agotó el tiempo en " + step);
            if (check.MoveNext()) return;
            Debug.Log("CHASQUI MISIÓN OK: tres cartas, dos caminos, atajo y mensaje entregado a la salida.");
        }
        catch (Exception error) { Debug.LogException(error); }
        SessionState.SetBool(Running, false);
        check = null;
        RemoveKeyboard();
    }

    static void RemoveKeyboard()
    {
        if (keyboard == null) return;
        InputSystem.RemoveDevice(keyboard);
        keyboard = null;
    }

    static IEnumerator Check()
    {
        var arena = UnityEngine.Object.FindAnyObjectByType<ChasquiArena>();
        Require(arena != null && arena.EnemyCount == 0, "Los cultivos deben comenzar en calma.");
        foreach (string cue in new[] { "Moneda", "Racion", "LanzaRoca", "LanzaTela", "Quipu",
            "AvisoVigia", "AvisoHondero", "AvisoCentinela", "VientoYHojas", "Entrega", "GolpeChasqui" })
            Require(Resources.Load<AudioClip>("ChasquiAudio/" + cue) != null, "Falta el sonido " + cue + ".");
        var target = GameObject.Find("Diana de práctica");
        Require(target != null, "Falta la diana.");
        var gate = GameObject.Find("Cerca del maizal")?.GetComponent<BoxCollider2D>();
        var returnGate = GameObject.Find("Cerca del atajo")?.GetComponent<BoxCollider2D>();
        var lantern = GameObject.Find("Faroles de La Plaza")?.GetComponentInChildren<SpriteRenderer>();
        Require(gate != null && gate.enabled && lantern != null && returnGate != null && returnGate.enabled,
            "Las dos cercas deben empezar cerradas y los faroles apagados.");
        var firstLetter = GameObject.Find("Carta · Los Cultivos");
        Require(firstLetter != null, "Debe haber una carta junto a la diana.");
        Sprite unlit = lantern.sprite;
        step = "disparo a la diana";
        while (Time.timeSinceLevelLoad < .5f) yield return null;
        Vector2 targetPoint = (Vector2)target.transform.position + Vector2.up * .16f;
        Vector2 origin = (Vector2)arena.player.position + Vector2.up * .45f;
        var obstruction = Physics2D.Linecast(origin, targetPoint, LayerMask.GetMask("Obstaculos"));
        Require(!obstruction, "La diana queda detrás de " + (obstruction ? obstruction.collider.name : "un obstáculo") + ".");
        arena.WorldClick(targetPoint);
        while (GameObject.Find("Impacto en la diana") == null) yield return null;

        step = "camino a los cultivos";
        var movement = arena.player.GetComponent<ChasquiMovement>();
        var playerBody = movement.GetComponent<Rigidbody2D>();
        var entrance = (Vector2)typeof(ChasquiArena).GetField("fieldEntrance", Private).GetValue(arena);
        movement.SetTouchInput(Vector2.right);
        while (playerBody.position.x < entrance.x - .05f) yield return null;
        movement.SetTouchInput(Vector2.down);
        while (target != null) yield return null;
        movement.Stop();
        Require(!firstLetter.activeSelf, "La primera carta se recoge al caminar, sin pausar.");

        var enemies = (IList)typeof(ChasquiArena).GetField("enemies", Private).GetValue(arena);
        step = "aviso de entrada en Los Cultivos";
        var warned = typeof(ChasquiArena).GetField("entryAnnounced", Private);
        while (!(bool)warned.GetValue(arena)) yield return null;
        Require(arena.EnemyCount == 0, "El aviso debe aparecer antes del primer enemigo.");
        while (arena.EnemyCount == 0) yield return null;
        Require(arena.EnemyCount == 1, "El primer enemigo debe entrar antes que el segundo.");
        var entering = enemies[0];
        Vector2 entryHeading = EnemyField<Vector2>(entering, "entryHeading");
        var enteringBody = EnemyField<Rigidbody2D>(entering, "body");
        Vector2 previousEntry = enteringBody.position;
        while (Time.time < EnemyField<float>(entering, "entryUntil"))
        {
            yield return null;
            if (Time.time < EnemyField<float>(entering, "entryUntil"))
                Require(Vector2.Dot(enteringBody.position - previousEntry, entryHeading) >= -.025f,
                    "La entrada guiada no debe saltar hacia atrás.");
            previousEntry = enteringBody.position;
        }
        for (int group = 0; group < 3; group++)
        {
            step = "grupo de enemigos " + (group + 1);
            while (arena.EnemyCount < 2) yield return null;
            Require(arena.EnemyCount == 2 && !arena.Choosing, "Cada grupo debe tener dos enemigos.");
            while (arena.EnemyCount > 0)
                foreach (object frame in Defeat(arena, playerBody, enemies[0], 3f)) yield return frame;
            Require(arena.Quipus == 0 && GameObject.Find("Quipu") == null,
                "Los enemigos de la oleada no llevan quipus.");
        }
        step = "elección de bendición";
        while (!arena.Choosing) yield return null;
        Require(arena.Kills == 6 && Time.timeScale == 0, "Falta la pausa de bendición tras los seis enemigos.");
        arena.ChoosePower(0);
        Require(Time.timeScale == 1 && movement.SpeedMultiplier > 1, "La Coca debe aumentar la velocidad.");
        yield return null;
        yield return null;
        Require(AccessoryVisible(arena, "Bendición en la mano"), "La hoja debe aparecer al elegir Coca.");

        step = "combate del Vigía";
        while (arena.EnemyCount == 0) yield return null;
        var boss = enemies[0];
        var bossObject = EnemyField<GameObject>(boss, "go");
        Require(arena.EnemyCount == 1 && bossObject.name.StartsWith("Vigía del Paso", StringComparison.Ordinal),
            "El Vigía debe aparecer después de elegir.");
        var watcherBody = EnemyField<Rigidbody2D>(boss, "body");
        Place(watcherBody, new Vector2(-4.2f, -1.5f));
        Place(playerBody, new Vector2(-.3f, -1.5f));
        while (GameObject.Find("Polvo de embestida") == null) yield return null;
        RequireWarning(arena, "AvisoVigia");
        Require(VisibleFootmark(), "El Vigía debe dejar una fisura al caminar.");
        var obstacle = new GameObject("Obstáculo de prueba de la embestida");
        obstacle.layer = LayerMask.NameToLayer("Obstaculos");
        Vector2 charge = EnemyField<Vector2>(boss, "lockedAim");
        Vector2 feet = EnemyField<Rigidbody2D>(boss, "body").position;
        obstacle.transform.position = feet + Vector2.up * .25f + charge * 1.35f;
        obstacle.AddComponent<BoxCollider2D>().size = Vector2.one * .84f;
        Physics2D.SyncTransforms();
        Require(Physics2D.Linecast(feet + Vector2.up * .25f, feet + Vector2.up * .25f + charge * 2f,
            LayerMask.GetMask("Obstaculos")), "La roca de prueba debe estar en la línea de carga.");
        DodgeWatcher(playerBody, boss);
        while (EnemyField<float>(boss, "stunnedUntil") <= Time.time)
        {
            Require(Time.timeScale > 0, "El Chasqui cayó durante la embestida.");
            yield return null;
        }
        var crack = GameObject.Find("Grieta temporal del Vigía");
        Require(crack != null, "El choque contra un obstáculo debe marcar el suelo. " +
            $"Salida {feet}, dirección {charge}, llegada {EnemyField<Rigidbody2D>(boss, "body").position}.");
        Require(crack.GetComponent<SpriteRenderer>().sprite != null && crack.GetComponent<Collider2D>() == null,
            "La grieta debe verse sin afectar las colisiones del mapa.");
        Require(crack.transform.parent.GetComponent<AudioSource>().isPlaying, "El golpe debe iniciar el audio.");
        UnityEngine.Object.Destroy(obstacle);
        step = "pisotón del Vigía";
        yield return null;
        PutPlayerNear(playerBody, watcherBody.position, 1.28f);
        while (EnemyField<float>(boss, "stompAt") <= 0) yield return null;
        var stompWarning = GameObject.Find("Aviso de pisotón").GetComponent<SpriteRenderer>();
        Require(stompWarning.enabled, "El pisotón debe mostrar su grieta antes del impacto.");
        var healthState = typeof(ChasquiArena).GetField("health", Private);
        int lifeBeforeStomp = (int)healthState.GetValue(arena);
        PutPlayerNear(playerBody, watcherBody.position, 3.2f);
        while (EnemyField<float>(boss, "stompAt") > 0) yield return null;
        Require(!stompWarning.enabled && (int)healthState.GetValue(arena) == lifeBeforeStomp,
            "Apartarse debe evitar el daño del pisotón.");

        step = "pisotón de seguimiento e impacto al Chasqui";
        // Start at the end of a charge that reached its full range without hitting a wall.
        boss.GetType().GetField("stunnedUntil").SetValue(boss, 0f);
        boss.GetType().GetField("attackAt").SetValue(boss, Time.time + 8f);
        boss.GetType().GetField("chargeUntil").SetValue(boss, Time.time - .01f);
        typeof(ChasquiArena).GetField("hurtUntil", Private).SetValue(arena, 0f);
        int lifeBeforeCombo = Mathf.Max(6, lifeBeforeStomp);
        healthState.SetValue(arena, lifeBeforeCombo);
        PutPlayerNear(playerBody, watcherBody.position, 1.28f);
        while (EnemyField<float>(boss, "stompAt") <= 0) yield return null;
        Require(stompWarning.enabled, "El pisotón tras la embestida debe avisar antes de hacer daño.");
        while (EnemyField<float>(boss, "stompAt") > 0) yield return null;
        var hit = GameObject.Find("Impacto en el Chasqui");
        Require((int)healthState.GetValue(arena) == lifeBeforeCombo - 2 && hit != null &&
            EnemyField<float>(boss, "stunnedUntil") > Time.time,
            "El impacto debe quitar un corazón, emitir partículas y dejar al Vigía recuperándose.");
        yield return null;
        Require(arena.player.GetComponent<SpriteRenderer>().color.g < .75f,
            "El Chasqui debe teñirse brevemente al recibir el golpe.");
        healthState.SetValue(arena, lifeBeforeStomp);
        foreach (object frame in Defeat(arena, playerBody, boss, 3f)) yield return frame;

        step = "recogida del quipu";
        var quipu = GameObject.Find("Quipu");
        Require(quipu != null && quipu.transform.Find("Destellos del quipu") != null,
            "El Vigía debe soltar un quipu visible.");
        while (crack.activeSelf) yield return null;
        Place(playerBody, quipu.transform.position);
        while (arena.Quipus == 0) yield return null;
        Require(arena.Quipus == 1 && arena.Kills == 7 && !arena.Choosing && Time.timeScale == 1,
            "El primer quipu abre el camino sin pausar el juego.");
        Require(!gate.enabled && lantern.sprite == unlit, "El primer quipu abre la cerca y deja los faroles apagados.");
        var marker = GameObject.Find("Luciérnagas de El Sendero");
        Require(marker != null && movement.SpeedMultiplier > 1, "Hace falta la guía y conservar la Coca.");
        var cover = GameObject.Find("Rocas de cobertura de El Sendero");
        Require(cover != null && cover.GetComponent<Collider2D>().enabled, "El sendero debe tener cobertura física.");
        foreach (object frame in BuyRation(arena, playerBody, "Puesto de raciones de El Sendero"))
            yield return frame;

        step = "entrada de El Sendero";
        var secondLetter = GameObject.Find("Carta · El Sendero");
        Require(secondLetter != null, "Falta la carta tras la cerca del maizal.");
        float travelStarted = Time.time;
        foreach (var frame in WalkPath(playerBody, movement, RoutePath("TrailPath"), 0, 7)) yield return frame;
        Require(!marker.activeSelf && !secondLetter.activeSelf && Time.timeScale == 1,
            "El nuevo camino debe activar El Sendero y recoger la segunda carta sin pausar.");
        Require(Time.time - travelStarted >= 7f && Time.time - travelStarted <= 15f,
            $"El paseo al nuevo sector tomó {Time.time - travelStarted:F1} s.");
        Debug.Log($"CHASQUI CAMINATA: Los Cultivos a El Sendero en {Time.time - travelStarted:F1} s.");
        int[] groups = { 3, 3, 2, 2 };
        int defeated = 0;
        foreach (int group in groups)
        {
            step = "oleada de El Sendero, derrotados " + defeated;
            while (arena.EnemyCount < group) yield return null;
            Require(arena.EnemyCount == group && !arena.Choosing, "El grupo tiene un tamaño incorrecto.");
            while (arena.EnemyCount > 0)
                foreach (object frame in Defeat(arena, playerBody, enemies[0], 5.4f)) yield return frame;
            defeated += group;
            Require(arena.Quipus == 1 && arena.Kills == 7 + defeated, "El avance de El Sendero es incorrecto.");
        }

        step = "segunda bendición";
        while (!arena.Choosing) yield return null;
        Require(Time.timeScale == 0 && arena.EnemyCount == 0, "El Hondero debe esperar la bendición.");
        arena.ChoosePower(1);
        Require(Time.timeScale == 1 && movement.SpeedMultiplier > 1, "La segunda bendición debe conservar la primera.");

        step = "ataque del Hondero Mayor";
        while (arena.EnemyCount == 0) yield return null;
        boss = enemies[0];
        var slinger = EnemyField<Rigidbody2D>(boss, "body");
        Require(slinger.name.StartsWith("Hondero Mayor", StringComparison.Ordinal), "Falta el Hondero Mayor.");
        PutPlayerNear(playerBody, slinger.position, 7.6f);
        while (!VisibleFootmark())
        {
            PutPlayerNear(playerBody, slinger.position, 7.6f);
            yield return null;
        }
        Require(AccessoryVisible(arena, "Vasija al costado"), "La Vasija debe aparecer al costado.");
        PutPlayerNear(playerBody, slinger.position, 4.3f);
        while (EnemyField<float>(boss, "throwUntil") <= 0) yield return null;
        RequireWarning(arena, "AvisoHondero");
        Vector2 aim = EnemyField<Vector2>(boss, "lockedAim");
        var shield = new GameObject("Cobertura de prueba contra la pedrada");
        shield.layer = LayerMask.NameToLayer("Obstaculos");
        shield.transform.position = slinger.position + Vector2.up * .4f + aim * 1.9f;
        shield.AddComponent<BoxCollider2D>().size = new Vector2(.35f, 2.1f);
        shield.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        Physics2D.SyncTransforms();
        while (GameObject.Find("Piedra del Hondero Mayor") == null) yield return null;
        var flaming = GameObject.Find("Piedra en llamas del Hondero Mayor");
        Require(flaming != null && flaming.transform.Find("Llamas del proyectil") != null,
            "La piedra central debe llevar llamas visibles.");
        int before = (int)typeof(ChasquiArena).GetField("health", Private).GetValue(arena);
        while (GameObject.Find("Piedra del Hondero Mayor") != null || flaming != null) yield return null;
        Require(before == (int)typeof(ChasquiArena).GetField("health", Private).GetValue(arena),
            "La cobertura debe detener los proyectiles.");
        UnityEngine.Object.Destroy(shield);
        foreach (object frame in Defeat(arena, playerBody, boss, 5.4f)) yield return frame;

        step = "segundo quipu";
        quipu = GameObject.Find("Quipu");
        Require(quipu != null, "El Hondero Mayor debe soltar el segundo quipu.");
        Place(playerBody, quipu.transform.position);
        while (arena.Quipus < 2) yield return null;
        Require(arena.Kills == 18 && Time.timeScale == 1 && !arena.Choosing, "El segundo quipu debe abrir la plaza.");
        Require(lantern.sprite != unlit && !gate.enabled, "El segundo quipu enciende los faroles y la cerca queda abierta.");
        Require(GameObject.Find("Guardiana de los quipus") == null, "La Guardiana debe esperar los tres quipus.");
        marker = GameObject.Find("Luciérnagas de La Plaza");
        Require(marker != null && movement.SpeedMultiplier > 1 &&
            (int)typeof(ChasquiArena).GetField("vase", Private).GetValue(arena) == 1,
            "La plaza debe estar señalizada y conservar Coca y Vasija.");
        foreach (object frame in BuyRation(arena, playerBody, "Puesto de raciones de La Plaza"))
            yield return frame;

        step = "entrada y oleada de la plaza";
        var thirdLetter = GameObject.Find("Carta · La Plaza");
        Require(thirdLetter != null && returnGate.enabled, "La tercera carta debe estar junto a los faroles y el atajo sigue cerrado.");
        travelStarted = Time.time;
        foreach (var frame in WalkPath(playerBody, movement, RoutePath("PlazaPath"), 0, 5)) yield return frame;
        Require(!marker.activeSelf && !thirdLetter.activeSelf && Time.timeScale == 1,
            "Los faroles deben guiar a La Plaza y la tercera carta se recoge al caminar.");
        Require(Time.time - travelStarted >= 7f && Time.time - travelStarted <= 15f,
            $"El paseo a La Plaza tomó {Time.time - travelStarted:F1} s.");
        Debug.Log($"CHASQUI CAMINATA: El Sendero a La Plaza en {Time.time - travelStarted:F1} s.");
        for (int group = 0; group < 4; group++)
        {
            step = "grupo de la plaza " + (group + 1);
            while (arena.EnemyCount < 3) yield return null;
            Require(arena.EnemyCount == 3 && !arena.Choosing, "La plaza debe tener grupos de tres enemigos.");
            while (arena.EnemyCount > 0)
                foreach (object frame in Defeat(arena, playerBody, enemies[0], 5.0f)) yield return frame;
        }

        step = "tercera bendición";
        while (!arena.Choosing) yield return null;
        Require(arena.Kills == 30 && arena.Quipus == 2 && Time.timeScale == 0,
            "La última bendición debe llegar tras derrotar a los 12 enemigos.");
        arena.ChoosePower(2);
        Require(Time.timeScale == 1 && GameObject.Find("Chispas del Inti") != null,
            "La Corona debe activarse antes del combate.");

        step = "fuego anunciado por el Centinela";
        while (arena.EnemyCount == 0) yield return null;
        boss = enemies[0];
        var sentinel = EnemyField<Rigidbody2D>(boss, "body");
        Require(sentinel.name.StartsWith("Centinela del Inti", StringComparison.Ordinal), "Falta el Centinela.");
        PutPlayerNear(playerBody, sentinel.position, 7.0f);
        while (!VisibleFootmark())
        {
            PutPlayerNear(playerBody, sentinel.position, 7.0f);
            yield return null;
        }
        Require(AccessoryVisible(arena, "Corona del Inti puesta"), "La Corona debe permanecer sobre el Chasqui.");
        PutPlayerNear(playerBody, sentinel.position, 4.15f);
        while (EnemyField<float>(boss, "fireAt") <= 0) yield return null;
        RequireWarning(arena, "AvisoCentinela");
        var fire = GameObject.Find("Grietas encendidas").GetComponent<SpriteRenderer>();
        Require(fire.enabled && GameObject.Find("Brasas en la maza") != null,
            "Las grietas y las brasas deben anunciar el fuego.");
        before = (int)typeof(ChasquiArena).GetField("health", Private).GetValue(arena);
        PutPlayerNear(playerBody, sentinel.position, 2.85f);
        if (Vector2.Distance(playerBody.position, fire.transform.position) < 2f)
            Place(playerBody, (Vector2)fire.transform.position + Vector2.right * 2.3f);
        while (EnemyField<float>(boss, "fireAt") > 0) yield return null;
        Require(before == (int)typeof(ChasquiArena).GetField("health", Private).GetValue(arena) &&
            EnemyField<float>(boss, "stunnedUntil") > Time.time,
            "Esquivar el fuego debe evitar el daño y abrir una ventana de ataque.");

        step = "embestida del Centinela";
        PutPlayerNear(playerBody, sentinel.position, 3.2f);
        while (EnemyField<float>(boss, "chargeUntil") <= 0) yield return null;
        while (EnemyField<float>(boss, "chargeUntil") > 0)
        {
            DodgeWatcher(playerBody, boss);
            Require(Time.timeScale > 0, "El Chasqui cayó durante la carga del Centinela.");
            yield return null;
        }
        PutPlayerNear(playerBody, sentinel.position, 3.2f);
        arena.Ultimate();
        foreach (object frame in Defeat(arena, playerBody, boss, 4.3f)) yield return frame;

        step = "entrega final";
        quipu = GameObject.Find("Quipu");
        Require(quipu != null && GameObject.Find("Guardiana de los quipus") == null,
            "El Centinela debe soltar el tercer quipu antes de que aparezca la Guardiana.");
        Place(playerBody, quipu.transform.position);
        while (arena.Quipus < 3) yield return null;
        var guardian = GameObject.Find("Guardiana de los quipus");
        Require(guardian != null && Time.timeScale == 1 && !arena.TryDeliver(),
            "La Guardiana aparece al reunir los tres quipus y exige acercarse.");
        Require(!returnGate.enabled, "El tercer quipu debe abrir el atajo.");
        Vector2 atDoor = (Vector2)guardian.transform.position + Vector2.down * .72f;
        Require(!Physics2D.OverlapCircle(atDoor, .32f, LayerMask.GetMask("Obstaculos")),
            "Debe haber espacio para acercarse a la puerta.");
        step = "cruce del atajo hacia la Guardiana";
        var returnPath = RoutePath("ReturnPath");
        foreach (var frame in WalkPath(playerBody, movement, returnPath, 0, returnPath.Length - 1)) yield return frame;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        while (GameObject.Find("Luciérnagas de la salida") == null) yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        Require(Time.timeScale == 1 && !arena.TryDeliver() && GameObject.Find("Mensaje del Chasqui") != null,
            "La Guardiana entrega el mensaje y la partida continúa.");

        step = "salida de la aldea con el mensaje";
        var exit = GameObject.Find("Luciérnagas de la salida").transform.position;
        Require(!Physics2D.OverlapCircle(exit, .4f, LayerMask.GetMask("Obstaculos")),
            "El hito debe marcar una salida despejada.");
        movement.SetTouchInput(Vector2.down);
        while (playerBody.position.y > exit.y + .15f) yield return null;
        movement.SetTouchInput(Vector2.left);
        while (Time.timeScale > 0) yield return null;
        Require(arena.Kills == 31 && (bool)typeof(ChasquiArena).GetField("won", Private).GetValue(arena),
            "Salir de la aldea con el mensaje completa la misión con 3/3.");
    }

    static void RequireWarning(ChasquiArena arena, string clipName)
    {
        foreach (var source in arena.GetComponents<AudioSource>())
            if (source.isPlaying && source.clip != null && source.clip.name == clipName) return;
        throw new InvalidOperationException("El jefe debe reproducir " + clipName + " antes del ataque.");
    }

    static bool AccessoryVisible(ChasquiArena arena, string label)
    {
        var art = arena.player.Find(label);
        return art != null && art.GetComponent<SpriteRenderer>().enabled;
    }

    static bool VisibleFootmark()
    {
        var parent = GameObject.Find("Efectos del Vigía").transform;
        foreach (Transform child in parent)
            if (child.name == "Fisura de pisada" && child.GetComponent<SpriteRenderer>().enabled) return true;
        return false;
    }

    static IEnumerable BuyRation(ChasquiArena arena, Rigidbody2D player, string standName)
    {
        step = standName;
        var stand = GameObject.Find(standName);
        Require(stand != null, "Falta " + standName + ".");
        var loot = (IList)typeof(ChasquiArena).GetField("loot", Private).GetValue(arena);
        while (arena.Gold < 15)
        {
            GameObject coin = null;
            foreach (object drop in loot)
            {
                if (EnemyField<bool>(drop, "quipu")) continue;
                coin = EnemyField<GameObject>(drop, "go");
                break;
            }
            Require(coin != null, "Deben quedar monedas suficientes para una ración.");
            int previous = arena.Gold;
            Place(player, coin.transform.position);
            while (arena.Gold == previous) yield return null;
            Require(arena.Gold >= previous + 5, "Recoger una moneda debe sumar cinco de oro.");
        }

        Vector2 counter = (Vector2)stand.transform.position + Vector2.down * .64f;
        Require(!Physics2D.OverlapCircle(counter, .38f, LayerMask.GetMask("Obstaculos")),
            "El puesto debe ser accesible.");
        Place(player, counter);
        // Pick up any coins near the counter before comparing the price with the wallet.
        yield return null;
        yield return null;
        var health = typeof(ChasquiArena).GetField("health", Private);
        int life = (int)health.GetValue(arena);
        int gold = arena.Gold;
        var buy = typeof(ChasquiArena).GetMethod("TryBuyRation", Private);
        var wallet = typeof(ChasquiArena).GetField("gold", Private);
        health.SetValue(arena, 10);
        Require(!(bool)buy.Invoke(arena, null) && arena.Gold == gold, "Con la vida llena se debe conservar el oro.");
        health.SetValue(arena, Mathf.Min(life, 8));
        wallet.SetValue(arena, 14);
        Require(!(bool)buy.Invoke(arena, null) && arena.Gold == 14, "Con menos de 15 monedas no se cobra.");
        wallet.SetValue(arena, gold);
        if (keyboard == null) keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        while ((int)health.GetValue(arena) == Mathf.Min(life, 8)) yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        Require(arena.Gold == gold - 15 && (int)health.GetValue(arena) == Mathf.Min(life, 8) + 2,
            "La ración debe cobrar quince monedas y curar un corazón.");
        Require(!(bool)buy.Invoke(arena, null), "Solo se puede comprar una ración por puesto.");
        while (stand.activeSelf) yield return null;
        Require(GameObject.Find(standName) == null, "El puesto comprado debe desaparecer.");
    }

    static IEnumerable Defeat(ChasquiArena arena, Rigidbody2D player, object enemy, float distance)
    {
        var body = EnemyField<Rigidbody2D>(enemy, "body");
        var sprite = EnemyField<SpriteRenderer>(enemy, "sprite");
        while (body != null)
        {
            PutPlayerNear(player, body.position, distance);
            arena.WorldClick(sprite.bounds.center);
            float retry = Time.time + .47f;
            while (body != null && Time.time < retry)
            {
                Require(Time.timeScale > 0, "El Chasqui cayó enfrentando a " + body.name + ".");
                if (EnemyField<bool>(enemy, "fieldWatcher"))
                    DodgeWatcher(player, enemy);
                if (EnemyField<bool>(enemy, "plazaBoss") && EnemyField<float>(enemy, "fireAt") > 0)
                {
                    Vector2 fire = EnemyField<Vector2>(enemy, "fireTarget");
                    if (Vector2.Distance(fire, player.position) < 2f)
                    {
                        Vector2 away = (player.position - body.position).normalized;
                        var spot = fire + away * 2.4f;
                        if (!Physics2D.OverlapCircle(spot, .42f, LayerMask.GetMask("Obstaculos")))
                            Place(player, spot);
                    }
                }
                if (distance > 3f) DodgeStones(player);
                yield return null;
            }
        }
    }

    static void DodgeStones(Rigidbody2D player)
    {
        var stone = GameObject.Find("Piedra del Hondero Mayor") ?? GameObject.Find("Piedra de honda");
        if (stone == null) return;
        Vector2 away = player.position - (Vector2)stone.transform.position;
        if (away.sqrMagnitude > 1.44f) return;
        Vector2 side = new Vector2(-away.y, away.x).normalized;
        int obstacles = LayerMask.GetMask("Obstaculos");
        foreach (float sign in new[] { 1f, -1f })
        {
            Vector2 spot = player.position + side * sign * 1.45f;
            if (Physics2D.CircleCast(player.position, .4f, side * sign, 1.45f, obstacles)) continue;
            Place(player, spot);
            return;
        }
    }

    static void DodgeWatcher(Rigidbody2D player, object enemy)
    {
        float remaining = EnemyField<float>(enemy, "chargeUntil") - Time.time;
        if (remaining <= 0 || remaining > .8f) return;
        Vector2 aim = EnemyField<Vector2>(enemy, "lockedAim");
        Vector2 origin = EnemyField<Rigidbody2D>(enemy, "body").position;
        Vector2 side = new Vector2(-aim.y, aim.x);
        if (Mathf.Abs(Vector2.Dot(player.position - origin, side)) > 1.05f) return;
        foreach (var direction in new[] { side, -side })
        {
            Vector2 spot = origin + direction * 2.5f;
            if (Physics2D.OverlapCircle(spot, .48f, LayerMask.GetMask("Obstaculos"))) continue;
            Place(player, spot);
            return;
        }
    }

    static void PutPlayerNear(Rigidbody2D player, Vector2 point, float distance = 3f)
    {
        int obstacles = LayerMask.GetMask("Obstaculos");
        foreach (var direction in new[] { Vector2.left, Vector2.down, Vector2.right, Vector2.up })
        {
            Vector2 spot = point + direction * distance;
            if (spot.x < -17f || spot.x > 47f || spot.y < -11f || spot.y > 36f ||
                Physics2D.OverlapCircle(spot, .48f, obstacles) ||
                Physics2D.Linecast(spot + Vector2.up * .45f, point + Vector2.up * .4f, obstacles)) continue;
            Place(player, spot);
            return;
        }
    }

    static void Place(Rigidbody2D player, Vector2 spot)
    {
        player.position = spot;
        player.transform.position = new Vector3(spot.x, spot.y, player.transform.position.z);
        Physics2D.SyncTransforms();
    }

    static Vector2[] RoutePath(string field) =>
        (Vector2[])typeof(ChasquiArena).Assembly.GetType("ChasquiRouteMap")
            .GetField(field, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

    static IEnumerable WalkPath(Rigidbody2D player, ChasquiMovement movement, Vector2[] path, int start, int finish)
    {
        Place(player, path[start]);
        for (int index = start + 1; index <= finish; index++)
        {
            float limit = Time.time + 4.5f;
            Vector2 delta = path[index] - player.position;
            while (delta.sqrMagnitude > .22f * .22f)
            {
                Require(Time.time < limit, $"Camino bloqueado hacia {path[index]} desde {player.position}.");
                movement.SetTouchInput(Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
                    ? Vector2.right * Mathf.Sign(delta.x) : Vector2.up * Mathf.Sign(delta.y));
                yield return null;
                delta = path[index] - player.position;
            }
        }
        movement.Stop();
    }

    static T EnemyField<T>(object enemy, string field) => (T)enemy.GetType().GetField(field).GetValue(enemy);

    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
}
