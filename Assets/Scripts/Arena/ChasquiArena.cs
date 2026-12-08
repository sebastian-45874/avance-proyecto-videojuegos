using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Single-scene prototype. All session state belongs to this component.
public sealed class ChasquiArena : MonoBehaviour
{
    [SerializeField] bool firstEncounter;
    [SerializeField] Vector2 fieldEntrance = new Vector2(-10f, -3.9f);
    [SerializeField] Vector2 watcherPosition = new Vector2(-5.7f, -3.9f);
    [SerializeField] Vector2 trailEntrance = new Vector2(23.5f, -5f);
    [SerializeField] Vector2 slingerPosition = new Vector2(32f, -5f);
    [SerializeField] Vector2 plazaEntrance = new Vector2(34f, 22f);
    [SerializeField] Vector2 sentinelPosition = new Vector2(34f, 26.8f);
    [SerializeField] Vector2 trailStandPoint = new Vector2(11.5f, -7.15f);
    [SerializeField] Vector2 plazaStandPoint = new Vector2(41f, 4.3f);
    [SerializeField] GameObject coverRockPrefab;
    const int WatcherHealth = 8;
    const int SlingerHealth = 12;
    const int SentinelHealth = 16;
    const int MaxHalfHearts = 10;
    const int FieldEnemyGoal = 6;
    const int TrailEnemyGoal = 10;
    const int PlazaEnemyGoal = 12;
    const int CoinValue = 5;
    const float RationRange = 1.42f;
    const float StompRadius = 1.97f;
    const float HitPulseDuration = .34f;
    enum FieldPhase { Practice, Wave, Blessing, Boss, RecoverQuipu, Travel, Deliver, CarryMessage }
    FieldPhase fieldPhase;
    int fieldSpawned, waveKillsAtStart;
    int entrantsRemaining;
    Vector2 entryPoint;
    bool entryAnnounced;
    int round;
    float quipuNoticeUntil;
    float goldNoticeUntil, rationGlowUntil;
    int goldJustCollected, healthBeforeRation;
    int WaveGoal => round == 2 ? PlazaEnemyGoal : round == 1 ? TrailEnemyGoal : FieldEnemyGoal;
    string ZoneName => round == 2 ? "La Plaza" : round == 1 ? "El Sendero" : "Los Cultivos";
    string BossName => round == 2 ? "Centinela del Inti" : round == 1 ? "Hondero Mayor" : "Vigía del Paso";
    Vector2 NextEntrance => quipus == 1 ? trailEntrance : plazaEntrance;
    string NextZone => quipus == 1 ? "El Sendero" : "La Plaza";
    GameObject fieldMarker, travelMarker, trainingTarget;
    Sprite trainingSprite;
    float launchAt;
    Vector2 pendingAim;
    public Transform player;
    public Sprite enemySprite;
    public Sprite stoneSprite, slingerSprite;
    public Material spriteMaterial;
    [Range(0,1)] public float eliteChance = .25f;
    public int maxEnemies = 18;
    public float spawnInterval = 2.5f;
    class Enemy
    {
        public GameObject go;
        public Rigidbody2D body;
        public SpriteRenderer sprite, weapon;
        public int hp, rangeMotion;
        public bool elite, ranged, fieldWatcher, trailBoss, plazaBoss, nextAttackFire;
        public float stunnedUntil, attackAt, chargeUntil, throwUntil, nextDust, fireAt, entryUntil, stompAt;
        public float detourUntil, followUpUntil;
        public Vector2 lockedAim, fireTarget, entryHeading, detourHeading;
        public ChasquiSparks warning, weaponEmbers;
        public ChasquiEnemyGait gait;
    }
    class Shot { public GameObject go; public Vector2 velocity; public float life, nextDust; public bool hostile, dusty, clayTrail, flaming; }
    class Loot { public GameObject go; public bool quipu; }
    readonly List<Enemy> enemies = new List<Enemy>();
    readonly List<Shot> shots = new List<Shot>();
    readonly List<Loot> loot = new List<Loot>();
    float nextSpawn, nextShot, hurtUntil, ultimateReady, elapsed;
    float hitEffectsAt = float.NegativeInfinity;
    int healthBeforeHit;
    SpriteRenderer playerArt;
    Color playerTint;
    int health = MaxHalfHearts, gold, kills, quipus, coca, vase, crown;
    bool choosing, ended;
    const int RequiredQuipus = 3;
    static readonly Rect BossHud = new Rect(18, 78, 250, 51);
    // Door of the thatched house on the west side of ArenaDeLosQuipus.
    [SerializeField] Vector2 deliveryPoint = new Vector2(-11f, 1.55f);
    [SerializeField] Vector2 exitPoint = new Vector2(-15.2f, -2f);
    ChasquiRoute route;
    readonly List<GameObject> routeLights = new List<GameObject>();
    const float DeliveryRange = 1.35f;
    GameObject guardian;
    Sprite guardianSprite;
    SpriteRenderer guardianRenderer;
    ChasquiSpriteSet vigiaSprites, honderoSprites, guardianaSprites;
    bool guardianSpoke;
    GameObject deliveryMarker;
    bool won;
    int regularSpawns;
    float clickGuard;
    ChasquiMovement movement;
    Sprite sparkSprite, spearSprite, goldSprite, quipuSprite;
    GameObject aura;
    ChasquiWatcherEffects watcherEffects;
    ChasquiPlazaArt plazaArt;
    ChasquiFeedback feedback;
    ChasquiBlessingArt blessingArt;
    ChasquiBlessingMenu blessingMenu;
    ChasquiRationStand trailStand, plazaStand;
    Sprite standSprite;
    ChasquiHudStyle hud;

    public int EnemyCount => enemies.Count;
    public int Gold => gold;
    public int Quipus => quipus;
    public int Kills => kills;
    public bool Choosing => choosing;
    void Start()
    {
        Time.timeScale = 1;
        movement = player.GetComponent<ChasquiMovement>();
        playerArt = player.GetComponent<SpriteRenderer>();
        playerTint = playerArt.color;
        movement.UseArenaSprites(ChasquiSpriteSet.Load("Chasqui"));
        vigiaSprites = ChasquiSpriteSet.Load("Vigia");
        honderoSprites = ChasquiSpriteSet.Load("Hondero");
        guardianaSprites = ChasquiSpriteSet.Load("Guardiana", 2);
        sparkSprite = DrawSprite(0); spearSprite = DrawSprite(1); goldSprite = DrawSprite(2); quipuSprite = DrawSprite(3);
        aura = Sparks("Chispas del Inti", player, new Vector2(0,.15f), new Color(1,.75f,.12f,.72f), .48f, 1.1f).gameObject;
        aura.SetActive(false);
        deliveryMarker = Sparks("Luciérnagas del puesto", transform, deliveryPoint, new Color(1f,.84f,.3f,.9f),
            .61f, 1.27f, scale: firstEncounter ? 1.45f : 1f).gameObject;
        deliveryMarker.SetActive(false);
        nextSpawn = Time.time + 1;
        if (firstEncounter)
        {
            feedback = gameObject.AddComponent<ChasquiFeedback>();
            feedback.Configure(player);
            standSprite = ChasquiRationStand.MakeSprite();
            trailStand = CreateStand("Puesto de raciones de El Sendero", trailStandPoint);
            plazaStand = CreateStand("Puesto de raciones de La Plaza", plazaStandPoint);
            clickGuard = Time.unscaledTime + .35f;
            trainingSprite = DrawSprite(4);
            var effects = new GameObject("Efectos del Vigía");
            effects.transform.SetParent(transform, false);
            watcherEffects = effects.AddComponent<ChasquiWatcherEffects>();
            var camera = Camera.main;
            watcherEffects.Configure(spriteMaterial, camera != null ? camera.GetComponent<ChasquiCameraFollow>() : null);
            var extension = new GameObject("Recorrido ampliado de la aldea");
            extension.transform.SetParent(transform, false);
            extension.AddComponent<ChasquiRouteMap>().Configure(spriteMaterial);
            if (camera != null && camera.TryGetComponent(out ChasquiCameraFollow follow))
                follow.SetWorldBounds(ChasquiRouteMap.Bounds);
            route = gameObject.AddComponent<ChasquiRoute>();
            route.Configure(spriteMaterial, player);
            blessingArt = player.gameObject.AddComponent<ChasquiBlessingArt>();
            blessingArt.Configure(movement, spriteMaterial, watcherEffects);
            var plaza = new GameObject("La Plaza del Inti");
            plaza.transform.SetParent(transform, false);
            plazaArt = plaza.AddComponent<ChasquiPlazaArt>();
            plazaArt.Configure(spriteMaterial, sentinelPosition + Vector2.down * 1.45f);
            var practicePoint = (Vector2)player.position + new Vector2(3f, .15f);
            trainingTarget = Visual("Diana de práctica", trainingSprite, practicePoint, Color.white, 1.4f);
            trainingTarget.GetComponent<SpriteRenderer>().sortingOrder = 1000 - Mathf.RoundToInt(practicePoint.y * 10);
            fieldMarker = Sparks("Luciérnagas de los cultivos", transform, fieldEntrance,
                new Color(1f,.88f,.36f,1f), .83f, 1.5f, scale: 1.35f).gameObject;
            if (coverRockPrefab != null)
            {
                Vector2 coverPoint = slingerPosition + new Vector2(-2.65f, -1.9f);
                var cover = Instantiate(coverRockPrefab, coverPoint, Quaternion.identity, transform);
                cover.name = "Rocas de cobertura de El Sendero";
                cover.GetComponent<SpriteRenderer>().sortingOrder = 1000 - Mathf.RoundToInt(coverPoint.y * 10);
            }
        }
    }

    ChasquiRationStand CreateStand(string standName, Vector2 position)
    {
        var stand = Visual(standName, standSprite, position, Color.white, 1f);
        stand.GetComponent<SpriteRenderer>().sortingOrder = 1000 - Mathf.RoundToInt(position.y * 10);
        return stand.AddComponent<ChasquiRationStand>();
    }

    ChasquiRationStand AvailableStand =>
        firstEncounter && fieldPhase == FieldPhase.Travel ? (quipus == 1 ? trailStand : plazaStand) : null;

    bool NearStand(ChasquiRationStand stand, float range) =>
        stand != null && ((Vector2)(stand.transform.position - player.position)).sqrMagnitude <= range * range;

    internal bool TryBuyRation()
    {
        var stand = AvailableStand;
        if (ended || choosing || !NearStand(stand, RationRange) || stand.Sold ||
            health >= MaxHalfHearts || gold < ChasquiRationStand.Price)
            return false;

        gold -= ChasquiRationStand.Price;
        healthBeforeRation = health;
        health = Mathf.Min(MaxHalfHearts, health + 2);
        rationGlowUntil = Time.unscaledTime + .9f;
        watcherEffects.Steam(stand.BowlPosition);
        stand.Sell();
        feedback.Play(ChasquiFeedback.Cue.Racion);
        return true;
    }
    // Small original procedural icons, no third-party art.
    Sprite DrawSprite(int kind)
    {
        var t = new Texture2D(64,64,TextureFormat.RGBA32,false); t.filterMode = FilterMode.Bilinear;
        for(int y=0;y<64;y++) for(int x=0;x<64;x++) {
            float dx=x-31.5f,dy=y-31.5f,r=Mathf.Sqrt(dx*dx+dy*dy); Color c=Color.clear;
            if (kind == 0 && Mathf.Abs(dx) + Mathf.Abs(dy) < 31) c = Color.white;
            if(kind==1 && ((Mathf.Abs(dy)<2 && x>4 && x<49)||(x>=44 && x<61 && Mathf.Abs(dy)<(61-x)*.55f))) c=x<44?new Color(.48f,.28f,.12f):new Color(.85f,.93f,.9f);
            if(kind==2 && r<23) c=r>18?new Color(.65f,.36f,.06f):new Color(1,.8f,.16f);
            if(kind==3 && ((y>45&&y<50&&x>10&&x<55)||(y>10&&y<49&&(Mathf.Abs(x-17)<2||Mathf.Abs(x-31)<2||Mathf.Abs(x-46)<2))||((y==18||y==27||y==36)&&x>13&&x<50))) c=new Color(1,.66f,.3f);
            if (kind == 4)
            {
                float ring = Vector2.Distance(new Vector2(dx, y - 39), Vector2.zero);
                if (Mathf.Abs(dx) < 3 && y >= 2 && y < 40) c = new Color(.34f, .19f, .09f);
                if (ring < 21) c = ring > 19 ? new Color(.42f, .24f, .12f) :
                    ring < 5 || (ring > 9 && ring < 14) ? new Color(.64f, .27f, .15f) :
                    new Color(.93f, .72f, .39f);
            }
            t.SetPixel(x,y,c);
        }
        t.Apply(); return Sprite.Create(t,new Rect(0,0,64,64),new Vector2(.5f,.5f),64);
    }
    GameObject Visual(string name, Sprite sprite, Vector3 position, Color color, float size)
    {
        var go=new GameObject(name); go.transform.position=position; go.transform.localScale=Vector3.one*size;
        var sr=go.AddComponent<SpriteRenderer>(); sr.sprite=sprite; sr.sharedMaterial=spriteMaterial; sr.color=color; sr.sortingOrder=1200;
        go.transform.SetParent(transform); return go;
    }
    ChasquiSparks Sparks(string name, Transform parent, Vector2 position, Color color, float width, float rise,
        float duration = 0f, float scale = 1f, bool unscaledBurst = false)
    {
        var effect = new GameObject(name);
        effect.transform.SetParent(parent, false);
        effect.transform.localPosition = position;
        var sparks = effect.AddComponent<ChasquiSparks>();
        sparks.Configure(sparkSprite, spriteMaterial, color, width, rise, duration, scale, unscaledBurst);
        return sparks;
    }

    void Update()
    {
        if (feedback != null)
            feedback.SetAmbience(fieldPhase == FieldPhase.Practice || fieldPhase == FieldPhase.Travel ||
                fieldPhase == FieldPhase.Deliver || fieldPhase == FieldPhase.CarryMessage, ended);
        if(ended || choosing) return;
        elapsed+=Time.deltaTime;
        if (route != null) route.CollectLetters(player.position);
        if (firstEncounter) AdvanceFieldEncounter();
        if (ended || choosing) return;
        if (!firstEncounter && quipus < RequiredQuipus && Time.time >= nextSpawn)
        {
            SpawnEnemy();
            nextSpawn = Time.time + Mathf.Max(1.4f, spawnInterval - elapsed / 160);
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Time.unscaledTime > clickGuard)
        {
            Vector2 screen = Mouse.current.position.ReadValue();
            Vector2 ui = new Vector2(screen.x / Screen.width * 1280, (1 - screen.y / Screen.height) * 720);
            var camera = Camera.main;
            if (camera != null && camera.pixelRect.Contains(screen) &&
                !HudContains(ui))
                WorldClick(camera.ScreenToWorldPoint(screen));
        }

        if (launchAt > 0 && Time.time >= launchAt)
        {
            launchAt = 0;
            LaunchSpears(pendingAim);
        }

        for(int i=shots.Count-1;i>=0;i--) {
            var s=shots[i];
            if (s.life <= 0)
            {
                Destroy(s.go);
                shots.RemoveAt(i);
                continue;
            }
            Vector2 from=s.go.transform.position; Vector2 to=from+s.velocity*Time.deltaTime;
            var hit = Physics2D.Linecast(from, to, LayerMask.GetMask("Obstaculos"));
            bool consumed = hit;
            if (!consumed && s.hostile && Reaches(from, to, (Vector2)player.position + Vector2.up * .35f, .5f))
            { Hurt(2); consumed = true; }
            if (!consumed && !s.hostile && trainingTarget != null &&
                Reaches(from, to, TrainingCenter, .43f))
            {
                Burst("Impacto en la diana", TrainingCenter, new Color(.99f,.83f,.38f,1f), .65f);
                consumed = true;
            }
            if(!consumed && !s.hostile) for(int j=enemies.Count-1;j>=0;j--) {
                Vector2 center=(Vector2)enemies[j].go.transform.position+Vector2.up*.4f;
                if (Reaches(from, to, center, .5f))
                {
                    ApplyEnemyDamage(j, 1, to);
                    consumed = true;
                    break;
                }
            }
            if (s.flaming)
            {
                if (consumed || s.life <= Time.deltaTime) watcherEffects.EmberImpact(hit ? hit.point : to);
                else if (Time.time >= s.nextDust)
                {
                    watcherEffects.EmberTrail(from, s.velocity.normalized);
                    s.nextDust = Time.time + .037f;
                }
            }
            else if (s.dusty)
            {
                if (consumed || s.life <= Time.deltaTime) watcherEffects.StoneImpact(hit ? hit.point : to);
                else if (Time.time >= s.nextDust)
                {
                    watcherEffects.StoneTrail(from, s.velocity.normalized);
                    s.nextDust = Time.time + .05f;
                }
            }
            if (s.clayTrail && Time.time >= s.nextDust)
            {
                watcherEffects.ClayTrail(from, s.velocity.normalized);
                s.nextDust = Time.time + .045f;
            }
            s.go.transform.position=to; s.life-=Time.deltaTime;
            if(consumed||s.life<=0) { Destroy(s.go); shots.RemoveAt(i); }
            if (ended) return;
        }
        for(int i=loot.Count-1;i>=0;i--) if(Vector2.Distance(player.position,loot[i].go.transform.position)<.85f) {
            var drop = loot[i];
            loot.RemoveAt(i);
            if (!drop.quipu)
            {
                gold += CoinValue;
                if (feedback != null)
                {
                    float now = Time.unscaledTime;
                    goldJustCollected = (now < goldNoticeUntil ? goldJustCollected : 0) + CoinValue;
                    goldNoticeUntil = now + .68f;
                    feedback.CollectCoin(drop.go.transform);
                }
                else Destroy(drop.go);
                continue;
            }
            Destroy(drop.go);
            if (quipus >= RequiredQuipus) continue;
            quipus++;
            if (!firstEncounter) PauseForBlessing();
            else
            {
                feedback.Play(ChasquiFeedback.Cue.Quipu);
                ClearShots();
                if (quipus == RequiredQuipus)
                {
                    fieldPhase = FieldPhase.Deliver;
                    SummonGuardian();
                    route.OpenReturn();
                    LightRoute(ChasquiRouteMap.ReturnPath, 1, ChasquiRouteMap.ReturnPath.Length - 1);
                }
                else
                {
                    health = Mathf.Min(MaxHalfHearts, health + 2);
                    quipuNoticeUntil = Time.time + 3.5f;
                    fieldPhase = FieldPhase.Travel;
                    if (quipus == 1) route.OpenGate();
                    else route.LightLanterns();
                    if (quipus == 1) LightRoute(ChasquiRouteMap.TrailPath, 1, 7);
                    travelMarker = Sparks("Luciérnagas de " + NextZone, transform, NextEntrance,
                        new Color(1f,.92f,.42f,1f), .95f, 1.65f, scale: 1.55f).gameObject;
                }
                Burst("Quipu recuperado", (Vector2)player.position + Vector2.up * .45f,
                    new Color(1f,.86f,.34f,1f), 1.6f);
            }
            return;
        }
        if (guardianRenderer != null && guardianaSprites != null)
            guardianRenderer.sprite = CanDeliver ? guardianaSprites.Pose(0, 0) : guardianaSprites.Pose(0, 1);
        if (Keyboard.current?.eKey.wasPressedThisFrame == true && !TryDeliver())
            TryBuyRation();
        if (crown > 0 && !aura.activeSelf) aura.SetActive(true);
    }

    Vector2 TrainingCenter => (Vector2)trainingTarget.transform.position + Vector2.up * .16f;

    static bool Reaches(Vector2 from, Vector2 to, Vector2 center, float radius)
    {
        Vector2 travel = to - from;
        float along = travel.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(center - from, travel) / travel.sqrMagnitude) : 0;
        return (center - from - travel * along).sqrMagnitude < radius * radius;
    }

    void AdvanceFieldEncounter()
    {
        if (fieldPhase == FieldPhase.CarryMessage)
        {
            Vector2 position = player.position;
            if (position.x <= exitPoint.x + .08f && Vector2.Distance(position, exitPoint) <= .85f)
                Finish(true);
            return;
        }

        bool atCultivos = fieldPhase == FieldPhase.Practice && Vector2.Distance(player.position, fieldEntrance) <= 1.3f;
        bool atNextZone = fieldPhase == FieldPhase.Travel && Vector2.Distance(player.position, NextEntrance) <= 1.4f;
        if (atCultivos || atNextZone)
        {
            round = quipus;
            fieldPhase = FieldPhase.Wave;
            fieldSpawned = 0;
            entrantsRemaining = 0;
            entryAnnounced = false;
            waveKillsAtStart = kills;
            if (atNextZone)
            {
                travelMarker.SetActive(false);
                ClearRouteLights();
            }
            else
            {
                fieldMarker.SetActive(false);
                Destroy(trainingTarget);
                trainingTarget = null;
            }
            nextSpawn = Time.time + .65f;
        }

        if (fieldPhase == FieldPhase.Wave && Time.time >= nextSpawn)
        {
            if (entrantsRemaining > 0)
            {
                AdvanceEntry();
                return;
            }
            if (enemies.Count != 0) return;
            if (fieldSpawned == WaveGoal)
            {
                fieldPhase = FieldPhase.Blessing;
                PauseForBlessing();
                ClearShots();
                return;
            }
            entrantsRemaining = round == 2 || (round == 1 && fieldSpawned < 6) ? 3 : 2;
            AdvanceEntry();
        }
        else if (fieldPhase == FieldPhase.Boss && enemies.Count == 0 && Time.time >= nextSpawn)
        {
            AdvanceEntry();
        }
    }

    Vector2 WaveCenter => round == 2 ? sentinelPosition : round == 1 ? slingerPosition : watcherPosition;

    Vector2 EntryAnchor()
    {
        if (fieldPhase == FieldPhase.Boss) return WaveCenter;
        bool alternate = fieldSpawned % 2 != 0;
        if (round == 0) return alternate ? new Vector2(-8.6f, -7.15f) : new Vector2(-4.1f, -5.8f);
        if (round == 1) return slingerPosition + ((fieldSpawned / 3) % 2 == 0 ? new Vector2(4.6f, -.1f) : new Vector2(-4.1f, .75f));
        return sentinelPosition + (alternate ? new Vector2(-3.25f, -2.5f) : new Vector2(4.3f, .8f));
    }

    void AdvanceEntry()
    {
        bool boss = fieldPhase == FieldPhase.Boss;
        int blocked = LayerMask.GetMask("Obstaculos", "Personaje");
        if (entryAnnounced)
        {
            entryAnnounced = false;
            if (EntryClear(entryPoint, blocked, 1.7f))
            {
                bool ranged = boss ? round == 1 : fieldSpawned % 2 == 1;
                Enemy enemy = CreateEnemy(entryPoint, boss, ranged, boss && round != 1, boss && round == 1, boss && round == 2);
                if (!boss)
                {
                    Vector2 inward = WaveCenter - entryPoint;
                    Vector2 heading = inward.sqrMagnitude > .04f ? inward.normalized : ((Vector2)player.position - entryPoint).normalized;
                    enemy.entryHeading = Steer(enemy, heading, .9f);
                    enemy.entryUntil = Time.time + .48f;
                    enemy.gait.BeginEntry(enemy.entryHeading);
                    fieldSpawned++;
                    entrantsRemaining--;
                }
                nextSpawn = Time.time + (round == 0 ? .57f : round == 1 ? .26f : .16f);
                return;
            }
        }
        Vector2 anchor = EntryAnchor();
        for (int i = 0; i < 29; i++)
        {
            float angle = (i + fieldSpawned * 3) * 2.39996f;
            Vector2 point = anchor + (i == 0 ? Vector2.zero :
                new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (.58f + .16f * i));
            if (!EntryClear(point, blocked, 3.1f)) continue;
            entryPoint = point;
            entryAnnounced = true;
            nextSpawn = Time.time + (round == 0 ? .78f : .62f);
            watcherEffects.ArrivalDust(point);
            return;
        }
        nextSpawn = Time.time + .23f;
    }

    bool EntryClear(Vector2 point, int blocked, float minimumDistance) =>
        ChasquiRouteMap.Bounds.Contains(point) &&
        Vector2.Distance(player.position, point) >= minimumDistance &&
        !Physics2D.OverlapCircle(point + Vector2.up * .25f, .53f, blocked) &&
        !enemies.Exists(enemy => Vector2.Distance(enemy.body.position, point) < 1.15f);

    void PauseForBlessing()
    {
        choosing = true;
        movement.Stop();
        Time.timeScale = 0;
    }

    void LightRoute(Vector2[] path, int start, int end)
    {
        for (int i = start; i < end; i++)
            routeLights.Add(Sparks("Guía del camino", transform, path[i],
                new Color(1f, .86f, .38f, .9f), .54f, 1.04f).gameObject);
    }

    void ClearRouteLights()
    {
        foreach (var light in routeLights) Destroy(light);
        routeLights.Clear();
    }

    void ClearShots()
    {
        foreach (var shot in shots) Destroy(shot.go);
        shots.Clear();
        launchAt = 0;
    }
    void FixedUpdate()
    {
        if(ended||choosing) return;
        foreach(var e in enemies) {
            Vector2 d=(Vector2)player.position-e.body.position;
            if (Time.time < e.entryUntil)
            {
                e.body.linearVelocity = Vector2.MoveTowards(e.body.linearVelocity, e.entryHeading * 1.75f,
                    12f * Time.fixedDeltaTime);
                e.gait.Step(e.body.position, e.entryHeading, false, false);
                e.sprite.sortingOrder = 1000 - Mathf.RoundToInt(e.body.position.y * 10);
                continue;
            }
            Vector2 direction = Steer(e, d.normalized, 1f);
            if (e.trailBoss) UpdateTrailSlinger(e, d, direction);
            else if(e.ranged) {
                float distance = d.magnitude;
                if (distance < 3f) e.rangeMotion = -1;
                else if (distance > 6f) e.rangeMotion = 1;
                else if ((e.rangeMotion < 0 && distance >= 3.5f) ||
                         (e.rangeMotion > 0 && distance <= 5.5f)) e.rangeMotion = 0;
                direction = e.rangeMotion < 0 ? -d.normalized :
                    e.rangeMotion > 0 ? direction : Vector2.zero;
                if(d.magnitude<9 && Time.time>=e.attackAt && !Physics2D.Linecast(e.go.transform.position,player.position,LayerMask.GetMask("Obstaculos"))) {
                    var stone=Visual("Piedra de honda",goldSprite,e.go.transform.position+Vector3.up*.4f,new Color(.5f,.47f,.42f),.3f);
                    shots.Add(new Shot{go=stone,velocity=d.normalized*4,life=3,hostile=true});
                    e.attackAt = Time.time + (firstEncounter ? 2.73f - round * .28f : 2.5f);
                    e.throwUntil = Time.time + .18f;
                }
                bool throwing = Time.time < e.throwUntil;
                e.body.linearVelocity = throwing ? Vector2.zero : direction * (firstEncounter ? 1.42f + round * .17f : 1.5f);
                e.gait.Step(e.body.position, throwing ? d : e.body.linearVelocity, throwing, false);
            }
            else if (e.plazaBoss)
            {
                UpdateSentinel(e, d, direction);
            }
            else if (e.fieldWatcher)
            {
                UpdateFieldWatcher(e, d, direction);
            }
            else {
                if(d.magnitude<4 && Time.time>=e.attackAt) { e.lockedAim=d.normalized; e.chargeUntil=Time.time+1.15f; e.attackAt=Time.time+3.5f; }
                float phase=e.chargeUntil-Time.time;
                float speed = firstEncounter ? .95f + round * .18f : .95f;
                e.body.linearVelocity=phase>.55f?Vector2.zero:phase>0?e.lockedAim*4:direction*speed;
                e.sprite.color=phase>.55f?new Color(1,.55f,.35f):Color.white;
                e.gait.Step(e.body.position, phase > 0 ? e.lockedAim : e.body.linearVelocity, phase > .55f, phase > 0);
            }
            e.sprite.sortingOrder=1000-Mathf.RoundToInt(e.body.position.y*10);
            if (e.weapon != null) e.weapon.sortingOrder = e.sprite.sortingOrder + 1;
            if (d.magnitude < .8f && Time.time >= e.stunnedUntil)
            {
                float charge = e.chargeUntil - Time.time;
                if (!e.fieldWatcher || (charge > 0 && charge <= .65f))
                    Hurt(e.fieldWatcher || !firstEncounter ? 2 : 1);
            }
        }
    }

    static Vector2 Steer(Enemy enemy, Vector2 heading, float distance)
    {
        if (heading == Vector2.zero) return Vector2.zero;
        int obstacles = LayerMask.GetMask("Obstaculos");
        Vector2 feet = enemy.body.position + Vector2.up * .25f;
        if (Time.time < enemy.detourUntil &&
            !Physics2D.CircleCast(feet, .30f, enemy.detourHeading, .34f, obstacles))
            return enemy.detourHeading;
        if (!Physics2D.CircleCast(feet, .30f, heading, distance, obstacles))
            return heading;

        Vector2 left = new Vector2(-heading.y, heading.x);
        var leftHit = Physics2D.CircleCast(feet, .30f, left, distance, obstacles);
        var rightHit = Physics2D.CircleCast(feet, .30f, -left, distance, obstacles);
        enemy.detourHeading = !leftHit || (rightHit && leftHit.distance >= rightHit.distance) ? left : -left;
        enemy.detourUntil = Time.time + .30f;
        return enemy.detourHeading;
    }
    void UpdateTrailSlinger(Enemy enemy, Vector2 toPlayer, Vector2 approach)
    {
        float now = Time.time;
        Vector2 origin = enemy.body.position + Vector2.up * .4f;
        Vector2 target = (Vector2)player.position + Vector2.up * .35f;
        int obstacles = LayerMask.GetMask("Obstaculos");
        bool shielded = Physics2D.Linecast(origin, target, obstacles);
        float distance = toPlayer.magnitude;

        if (enemy.throwUntil > 0 && now >= enemy.throwUntil)
        {
            enemy.throwUntil = 0;
            enemy.stunnedUntil = now + 1.25f;
            enemy.attackAt = now + 3.1f;
            for (int degrees = -18; degrees <= 18; degrees += 18)
            {
                Vector2 aim = Quaternion.Euler(0, 0, degrees) * enemy.lockedAim;
                bool flaming = degrees == 0;
                var rock = Visual(flaming ? "Piedra en llamas del Hondero Mayor" : "Piedra del Hondero Mayor",
                    watcherEffects.StoneSprite, origin, flaming ? new Color(1f,.60f,.25f) : new Color(.84f,.74f,.60f), .43f);
                if (flaming) watcherEffects.AttachFlame(rock.transform, spriteMaterial);
                shots.Add(new Shot { go = rock, velocity = aim * 5.7f, life = 1.6f, hostile = true, dusty = !flaming, flaming = flaming });
            }
            watcherEffects.StoneImpact(origin);
        }
        else if (enemy.throwUntil == 0 && now >= enemy.attackAt && distance < 8f && !shielded)
        {
            enemy.lockedAim = (target - origin).normalized;
            if (enemy.lockedAim == Vector2.zero) enemy.lockedAim = Vector2.down;
            enemy.throwUntil = now + .75f;
            watcherEffects.Telegraph(enemy.body.position, enemy.lockedAim);
            feedback.Play(ChasquiFeedback.Cue.AvisoHondero);
        }

        bool preparing = enemy.throwUntil > 0;
        bool recovering = now < enemy.stunnedUntil;
        Vector2 velocity = Vector2.zero;
        if (!preparing && !recovering)
        {
            if (distance > 6f || shielded) velocity = approach * 1.75f;
            else if (distance < 3.65f &&
                !Physics2D.CircleCast(enemy.body.position + Vector2.up * .25f, .42f, -toPlayer.normalized, .8f, obstacles))
                velocity = -toPlayer.normalized * 1.55f;
        }
        enemy.body.linearVelocity = velocity;
        enemy.sprite.color = preparing ? new Color(1f,.66f,.38f) : Color.white;
        StepBoss(enemy, preparing ? enemy.lockedAim : velocity, preparing, false, 1);
    }

    void UpdateSentinel(Enemy enemy, Vector2 toPlayer, Vector2 path)
    {
        float now = Time.time;
        if (enemy.fireAt <= 0 && enemy.nextAttackFire && enemy.chargeUntil <= 0 &&
            now >= enemy.attackAt && now >= enemy.stunnedUntil && toPlayer.magnitude < 6.3f)
        {
            enemy.fireTarget = player.position;
            enemy.lockedAim = toPlayer.sqrMagnitude > .01f ? toPlayer.normalized : Vector2.down;
            enemy.fireAt = now + 1.16f;
            enemy.nextAttackFire = false;
            plazaArt.Warn(enemy.fireTarget);
            feedback.Play(ChasquiFeedback.Cue.AvisoCentinela);
        }

        if (enemy.fireAt > 0)
        {
            enemy.body.linearVelocity = Vector2.zero;
            enemy.gait.Step(enemy.body.position, enemy.lockedAim, now < enemy.fireAt, true);
            enemy.sprite.color = new Color(1f, .63f, .29f);
            enemy.weapon.color = new Color(1f, .91f, .53f);
            enemy.weaponEmbers.gameObject.SetActive(true);
            if (now < enemy.fireAt) return;

            plazaArt.Ignite();
            watcherEffects.FireBurst(enemy.fireTarget);
            enemy.weaponEmbers.gameObject.SetActive(false);
            enemy.fireAt = 0;
            enemy.stunnedUntil = now + 1.55f;
            enemy.attackAt = enemy.stunnedUntil + .72f;
            if (ChasquiPlazaArt.IsInsideFire((Vector2)player.position - enemy.fireTarget)) Hurt(3);
            return;
        }

        enemy.weapon.color = Color.white;
        bool wasCharging = enemy.chargeUntil > 0;
        UpdateFieldWatcher(enemy, toPlayer, path);
        if (!wasCharging && enemy.chargeUntil > 0) enemy.nextAttackFire = true;
        if (now >= enemy.stunnedUntil && enemy.chargeUntil <= now)
            enemy.sprite.color = new Color(.87f, .67f, .56f);
    }

    void UpdateFieldWatcher(Enemy enemy, Vector2 toPlayer, Vector2 path)
    {
        float now = Time.time;
        if (!enemy.plazaBoss && UpdateStomp(enemy, toPlayer, now)) return;
        if (enemy.followUpUntil > now)
        {
            enemy.body.linearVelocity = Vector2.zero;
            enemy.warning.gameObject.SetActive(false);
            enemy.sprite.color = Color.white;
            enemy.gait.Step(enemy.body.position, enemy.lockedAim, false, false);
            return;
        }
        if (enemy.followUpUntil > 0f)
        {
            enemy.followUpUntil = 0f;
            enemy.stunnedUntil = now + 1.05f;
        }
        if (!enemy.nextAttackFire && now >= enemy.attackAt && now >= enemy.stunnedUntil && toPlayer.magnitude < 4.5f)
        {
            enemy.lockedAim = toPlayer.sqrMagnitude > .01f ? toPlayer.normalized : Vector2.down;
            enemy.chargeUntil = now + (enemy.plazaBoss ? 1.45f : 1.36f);
            enemy.attackAt = now + 3.5f;
            enemy.nextDust = now + .18f;
            watcherEffects.Telegraph(enemy.body.position, enemy.lockedAim);
            feedback.Play(ChasquiFeedback.Cue.AvisoVigia);
        }

        float remaining = enemy.chargeUntil - now;
        if (enemy.chargeUntil > 0 && remaining <= 0)
        {
            enemy.chargeUntil = 0;
            if (enemy.plazaBoss) enemy.stunnedUntil = now + 1.15f;
            else
            {
                enemy.followUpUntil = now + .65f;
                enemy.body.linearVelocity = Vector2.zero;
                enemy.warning.gameObject.SetActive(false);
                enemy.sprite.color = Color.white;
                enemy.gait.Step(enemy.body.position, enemy.lockedAim, false, false);
                return;
            }
        }
        bool preparing = remaining > .65f;
        bool charging = remaining > 0 && !preparing;
        Vector2 velocity = path * (enemy.plazaBoss ? 1.35f : 1.05f);
        if (preparing && now >= enemy.nextDust)
        {
            watcherEffects.Telegraph(enemy.body.position, enemy.lockedAim);
            enemy.nextDust = now + .25f;
        }
        if (charging)
        {
            float chargeSpeed = enemy.plazaBoss ? 6.2f : 6.7f;
            var collider = enemy.body.GetComponent<CircleCollider2D>();
            Vector2 center = enemy.body.position + collider.offset;
            if (Physics2D.CircleCast(center, collider.radius, enemy.lockedAim, watcherContact, chargeHits,
                chargeSpeed * Time.fixedDeltaTime + .08f) > 0)
            {
                Vector2 impact = chargeHits[0].centroid - collider.offset + enemy.lockedAim * .16f;
                watcherEffects.Impact(impact, enemy.lockedAim);
                enemy.chargeUntil = 0;
                enemy.stunnedUntil = now + 1.75f;
                enemy.attackAt = enemy.stunnedUntil + .8f;
                charging = false;
            }
            else
            {
                velocity = enemy.lockedAim * chargeSpeed;
                if (now >= enemy.nextDust)
                {
                    watcherEffects.Trail(enemy.body.position, enemy.lockedAim);
                    enemy.nextDust = now + .055f;
                }
            }
        }

        bool stunned = now < enemy.stunnedUntil;
        if (preparing || stunned) velocity = Vector2.zero;
        enemy.body.linearVelocity = velocity;
        enemy.warning.gameObject.SetActive(preparing || stunned);
        enemy.warning.Tint = stunned ?
            new Color(.95f,.82f,.3f,.75f) : new Color(.83f,.62f,.36f,.67f);
        enemy.sprite.color = stunned ? new Color(.75f,.87f,1f) : preparing ?
            new Color(1f,.58f,.35f) : Color.white;
        StepBoss(enemy, preparing || charging ? enemy.lockedAim : velocity, preparing, charging, enemy.plazaBoss ? 2 : 0);
    }

    bool UpdateStomp(Enemy enemy, Vector2 toPlayer, float now)
    {
        if (enemy.stompAt <= 0)
        {
            bool followUp = now < enemy.followUpUntil;
            float reach = followUp ? StompRadius : 1.68f;
            if (enemy.chargeUntil > 0 || now < enemy.stunnedUntil ||
                (!followUp && now < enemy.attackAt) || toPlayer.sqrMagnitude > reach * reach)
                return false;
            enemy.followUpUntil = 0f;
            enemy.stompAt = now + (followUp ? .65f : .78f);
            enemy.lockedAim = toPlayer.sqrMagnitude > .01f ? toPlayer.normalized : Vector2.down;
            watcherEffects.ShowStomp(enemy.body.position, StompRadius);
            feedback.Play(ChasquiFeedback.Cue.AvisoVigia);
        }

        enemy.body.linearVelocity = Vector2.zero;
        enemy.sprite.color = new Color(1f,.67f,.37f);
        enemy.gait.StompPose(enemy.body.position, enemy.lockedAim);
        if (now < enemy.stompAt) return true;

        watcherEffects.LandStomp(enemy.body.position, StompRadius);
        enemy.stompAt = 0;
        enemy.stunnedUntil = now + 1.35f;
        enemy.attackAt = now + 2.85f;
        if (toPlayer.sqrMagnitude <= StompRadius * StompRadius &&
            !Physics2D.Linecast(enemy.body.position + Vector2.up * .25f, (Vector2)player.position + Vector2.up * .25f,
                LayerMask.GetMask("Obstaculos"))) Hurt(2);
        return true;
    }

    void StepBoss(Enemy enemy, Vector2 direction, bool preparing, bool attacking, int ground)
    {
        int foot = enemy.gait.Step(enemy.body.position, direction, preparing, attacking);
        if (foot >= 0) watcherEffects.BossFootstep(enemy.body.position, direction.normalized, foot, ground);
    }

    ContactFilter2D watcherContact;
    readonly RaycastHit2D[] chargeHits = new RaycastHit2D[4];

    public bool SpawnEnemy()
    {
        if (firstEncounter) return false;
        int availableQuipus = quipus + enemies.FindAll(enemy => enemy.elite).Count + loot.FindAll(drop => drop.quipu).Count;
        bool needsCarrier = availableQuipus < RequiredQuipus;
        bool forceCarrier = needsCarrier && regularSpawns >= 2;
        if (enemies.Count >= maxEnemies) return false;
        if (needsCarrier && maxEnemies - enemies.Count <= RequiredQuipus - availableQuipus) forceCarrier = true;
        Vector2 pos=Vector2.zero; bool found=false;
        for(int i=0;i<40;i++) {
            pos=new Vector2(Random.Range(-16f,16f),Random.Range(-10f,10f));
            if(Vector2.Distance(pos,player.position)>6 && !Physics2D.OverlapCircle(pos+Vector2.up*.3f,.65f,LayerMask.GetMask("Obstaculos","Personaje"))) { found=true; break; }
        }
        if(!found) return false;
        bool elite = needsCarrier && (forceCarrier || Random.value < eliteChance);
        regularSpawns = elite ? 0 : regularSpawns + 1;
        bool ranged=Random.value<.5f;
        CreateEnemy(pos, elite, ranged, false);
        return true;
    }

    Enemy CreateEnemy(Vector2 pos, bool elite, bool ranged, bool fieldWatcher, bool trailBoss = false, bool plazaBoss = false)
    {
        Sprite design=ranged?slingerSprite:stoneSprite;
        var go = new GameObject((plazaBoss ? "Centinela del Inti" : trailBoss ? "Hondero Mayor" : fieldWatcher ? "Vigía del Paso" : ranged ? "Hondero de Sombra" : "Vigia de Piedra") +
            (elite ? " - portador de quipu" : ""));
        go.transform.SetParent(transform);
        go.transform.position = pos;
        var art = Visual("Sprite", design != null ? design : enemySprite, pos, Color.white, 1f);
        art.transform.SetParent(go.transform, false);
        art.transform.localPosition = Vector3.zero;
        var renderer = art.GetComponent<SpriteRenderer>();
        if (trailBoss) art.transform.localScale = Vector3.one * 1.22f;
        if (plazaBoss) art.transform.localScale = Vector3.one * 1.27f;
        var gait = new ChasquiEnemyGait(renderer, pos, ranged, ranged ? honderoSprites : vigiaSprites);
        var rb=go.AddComponent<Rigidbody2D>(); rb.gravityScale=0; rb.freezeRotation=true; rb.interpolation=RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        var collider=go.AddComponent<CircleCollider2D>(); collider.radius=.35f; collider.offset=new Vector2(0,.25f);
        if (elite && !fieldWatcher && !trailBoss)
            Sparks("Chispas del portador", go.transform, Vector2.up * .28f,
                new Color(.74f,.27f,1f,.9f), .58f, 1.05f);
        ChasquiSparks warning = null;
        if (fieldWatcher)
        {
            watcherContact = new ContactFilter2D { useTriggers = false };
            watcherContact.SetLayerMask(LayerMask.GetMask("Obstaculos"));
            warning = Sparks("Polvo de embestida", go.transform, Vector2.zero, Color.white, .64f, .39f);
            warning.gameObject.SetActive(false);
        }
        SpriteRenderer weapon = null;
        ChasquiSparks embers = null;
        if (plazaBoss)
        {
            var maul = new GameObject("Maza del Inti");
            maul.transform.SetParent(go.transform, false);
            maul.transform.localPosition = new Vector2(.60f, .47f);
            weapon = maul.AddComponent<SpriteRenderer>();
            weapon.sprite = plazaArt.Maul;
            weapon.sharedMaterial = spriteMaterial;
            embers = Sparks("Brasas en la maza", maul.transform, new Vector2(.12f,.39f),
                new Color(1f,.48f,.10f,1f), .23f, .64f, scale: 1.65f);
            embers.gameObject.SetActive(false);
        }
        var enemy = new Enemy { go = go, body = rb, sprite = renderer, gait = gait, weapon = weapon, weaponEmbers = embers,
            elite = elite, ranged = ranged, fieldWatcher = fieldWatcher, trailBoss = trailBoss, plazaBoss = plazaBoss,
            nextAttackFire = plazaBoss, warning = warning,
            attackAt = Time.time + (firstEncounter ? 1.8f : 2f),
            hp = plazaBoss ? SentinelHealth : trailBoss ? SlingerHealth : fieldWatcher ? WatcherHealth :
                (ranged ? 2 : firstEncounter ? 3 : 4) + (elite ? 2 : 0) };
        enemies.Add(enemy);
        return enemy;
    }
    void Attack(Vector2 center)
    {
        if (Time.time < nextShot) return;
        Vector2 origin = (Vector2)player.position + Vector2.up * .45f;
        Vector2 aim = center - origin;
        if (aim.sqrMagnitude > 81.01f ||
            (!firstEncounter && Physics2D.Linecast(origin, center, LayerMask.GetMask("Obstaculos")))) return;
        if (aim.sqrMagnitude < .01f) aim = Vector2.right;
        aim.Normalize();

        nextShot = Time.time + .42f;
        if (firstEncounter)
        {
            pendingAim = aim;
            launchAt = Time.time + ChasquiMovement.SpearWindup;
            movement.ShowWoundUpThrow(aim);
            return;
        }
        movement.ShowAttack(aim);
        LaunchSpears(aim);
    }
    void LaunchSpears(Vector2 aim)
    {
        Vector2 origin = (Vector2)player.position + Vector2.up * .45f;
        bool clay = vase > 0 && blessingArt != null && blessingArt.ConsumeVaseTrail();
        Fire(origin, aim, clay);
        if (vase > 0) Fire(origin + new Vector2(-aim.y, aim.x) * .32f, aim, clay);
    }
    void Fire(Vector2 origin, Vector2 direction, bool clay)
    {
        var go=Visual("Lanza",spearSprite,origin,Color.white,1.05f); go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
        shots.Add(new Shot{go=go,velocity=direction*12,life=1.4f,clayTrail=clay});
    }
    void DamageEnemy(int index, int amount)
    {
        ApplyEnemyDamage(index, amount, null);
    }

    void ApplyEnemyDamage(int index, int amount, Vector2? spearImpact)
    {
        var e = enemies[index];
        if (spearImpact.HasValue && feedback != null)
        {
            watcherEffects.SpearImpact(spearImpact.Value, !e.ranged);
            feedback.Play(e.ranged ? ChasquiFeedback.Cue.LanzaTela : ChasquiFeedback.Cue.LanzaRoca);
        }
        e.hp -= amount;
        if (e.hp > 0) return;
        float dropSize = firstEncounter && !e.elite ? .44f : .7f;
        var drop=Visual(e.elite?"Quipu":"Oro",e.elite?quipuSprite:goldSprite,e.go.transform.position+Vector3.up*.2f,Color.white,dropSize);
        loot.Add(new Loot{go=drop,quipu=e.elite}); Destroy(e.go); enemies.RemoveAt(index); kills++;
        if (e.fieldWatcher || e.trailBoss)
        {
            feedback.StopWarning();
            if (e.plazaBoss) plazaArt.CancelWarning();
            if (e.stompAt > 0) watcherEffects.CancelStomp();
            fieldPhase = FieldPhase.RecoverQuipu;
            ClearHostileShots();
            var glint = Sparks("Destellos del quipu", drop.transform, Vector2.zero, new Color(1f,.86f,.27f,1f),
                .67f, 1.24f, scale: 1.65f);
            glint.transform.localScale = Vector3.one / .7f;
            Burst("Destello del quipu al caer", drop.transform.position, new Color(1f,.84f,.21f,1f), 1.75f);
        }
        else if (firstEncounter && enemies.Count == 0 && entrantsRemaining == 0)
            nextSpawn = Time.time + (fieldSpawned == WaveGoal ? .45f : 1.05f);
    }
    void ClearHostileShots()
    {
        // A spear may defeat the boss while the projectile loop is running.
        foreach (var shot in shots)
            if (shot.hostile) shot.life = 0;
    }
    void Burst(string name, Vector2 point, Color color, float size)
    {
        const float duration = .52f;
        var sparks = Sparks(name, transform, transform.InverseTransformPoint(point), color, size, .45f, duration, 1.42f);
        Destroy(sparks.gameObject, duration);
    }
    public void ChoosePower(int index)
    {
        if (!choosing || index < 0 || index > 2) return;
        if(index==0) { coca++; movement.SpeedMultiplier=1+Mathf.Min(coca,5)*.15f; }
        if(index==1) { vase=1; health=Mathf.Min(MaxHalfHearts,health+2); }
        if(index==2) { crown++; ultimateReady=Time.time; }
        choosing=false; Time.timeScale=1; clickGuard=Time.unscaledTime+.25f;
        if (firstEncounter)
        {
            blessingArt.Show(index);
            Color tint = index == 0 ? new Color(.5f,.96f,.29f) :
                index == 1 ? new Color(.98f,.63f,.34f) : new Color(1f,.83f,.27f);
            Burst("Bendición elegida", (Vector2)player.position + Vector2.up * .48f, tint, 2.1f);
            if (crown > 0) aura.SetActive(true);
            fieldPhase = FieldPhase.Boss;
            nextSpawn = Time.time + .9f;
            return;
        }
        if (quipus == RequiredQuipus) SummonGuardian();
    }

    void SummonGuardian()
    {
        if (guardian != null) return;
        Sprite greeting = guardianaSprites?.Pose(0, 1);
        if (greeting == null) guardianSprite = greeting = ChasquiGuardianArt.Create();
        guardian = Visual("Guardiana de los quipus", greeting, deliveryPoint, Color.white, 1f);
        guardianRenderer = guardian.GetComponent<SpriteRenderer>();
        guardianRenderer.sortingOrder = 1000 - Mathf.RoundToInt(deliveryPoint.y * 10);
        deliveryMarker.SetActive(true);
    }
    public void Ultimate()
    {
        if(crown==0||choosing||ended||Time.time<ultimateReady)return;
        ultimateReady=Time.time+ChasquiHudStyle.CrownRecharge;
        if (blessingArt != null) blessingArt.Cooldown(ultimateReady);
        for(int i=enemies.Count-1;i>=0;i--) if(Vector2.Distance(player.position,enemies[i].go.transform.position)<6) DamageEnemy(i,4+crown);
        const float duration = .45f;
        var flash = Sparks("Destello del Inti", transform, transform.InverseTransformPoint(player.position + Vector3.up * .4f),
            new Color(1,.8f,.19f,1f), 5.8f, 0f, duration, firstEncounter ? 1.55f : 1f);
        Destroy(flash.gameObject, duration);
    }
    public void WorldClick(Vector2 point)
    {
        if (choosing || ended) return;
        Enemy target = null;
        foreach (var enemy in enemies)
        {
            var bounds = enemy.sprite.bounds;
            if (bounds.Contains(new Vector3(point.x, point.y, bounds.center.z)) &&
                (target == null || enemy.sprite.sortingOrder > target.sprite.sortingOrder))
                target = enemy;
        }
        if (target != null)
            Attack((Vector2)target.go.transform.position + Vector2.up * .4f);
        else if (firstEncounter)
        {
            Vector2 origin = (Vector2)player.position + Vector2.up * .45f;
            Vector2 aim = trainingTarget != null && Vector2.Distance(point, TrainingCenter) <= .48f
                ? TrainingCenter - origin : point - origin;
            if (aim.sqrMagnitude >= .01f) Attack(origin + Vector2.ClampMagnitude(aim, 9f));
        }
    }

    bool CanDeliver => guardian != null && !ended && !choosing &&
        (!firstEncounter || fieldPhase == FieldPhase.Deliver) &&
        Vector2.Distance(player.position, deliveryPoint) <= DeliveryRange;

    public bool TryDeliver()
    {
        if (!CanDeliver) return false;
        if (!firstEncounter)
        {
            Finish(true);
            return true;
        }

        feedback.Play(ChasquiFeedback.Cue.Entrega);
        fieldPhase = FieldPhase.CarryMessage;
        guardianSpoke = false;
        deliveryMarker.SetActive(false);
        ClearRouteLights();
        route.OpenExit(exitPoint);
        var turn = new Vector2(deliveryPoint.x, exitPoint.y);
        var goldLight = new Color(1f, .88f, .4f, 1f);
        Sparks("Luciérnagas del mensaje", transform, Vector2.Lerp(deliveryPoint, turn, .55f), goldLight, .6f, 1.2f);
        Sparks("Luciérnagas del mensaje", transform, Vector2.Lerp(turn, exitPoint, .42f), goldLight, .6f, 1.2f);
        Sparks("Luciérnagas de la salida", transform, exitPoint, goldLight, .6f, 1.2f, scale: 1.6f);
        return true;
    }

    void DrawGuardianDialogue()
    {
        if (guardian == null || ended || choosing || Camera.main == null) return;
        Vector3 screen = Camera.main.WorldToViewportPoint((Vector3)deliveryPoint + Vector3.up * 1.4f);
        if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1) return;

        bool dispatch = firstEncounter && fieldPhase == FieldPhase.CarryMessage;
        if ((!guardianSpoke || CanDeliver) && (!dispatch || Vector2.Distance(player.position, deliveryPoint) < 2.5f))
        {
            var speaker = new Vector2(screen.x * 1280f, (1f - screen.y) * 720f);
            hud.Speech(speaker, dispatch ? "Lleva este mensaje a las aldeas vecinas." : CanDeliver
                ? "Pulsa E para entregar los quipus"
                : "¡Chasqui, por aquí! Tráeme los quipus.");
            if (CanDeliver) guardianSpoke = true;
        }
    }

    void Finish(bool delivered)
    {
        if (feedback != null) feedback.StopWarning();
        won = delivered;
        ended = true;
        movement.Stop();
        Time.timeScale = 0;
    }

    void Hurt(int damage)
    {
        if(Time.time<hurtUntil||ended)return;
        healthBeforeHit = health;
        health = Mathf.Max(0, health - damage);
        hurtUntil = Time.time + 1.2f;
        hitEffectsAt = Time.unscaledTime;
        Vector2 hit = transform.InverseTransformPoint(player.position + Vector3.up * .48f);
        Sparks("Impacto en el Chasqui", transform, hit, new Color(1f, .19f, .22f, 1f), .81f, 0f,
            duration: HitPulseDuration, unscaledBurst: true);
        if (feedback != null) feedback.Play(ChasquiFeedback.Cue.GolpeChasqui);
        if (health <= 0) Finish(false);
    }

    void LateUpdate()
    {
        if (playerArt == null) return;
        float flash = 1f - Mathf.Clamp01((Time.unscaledTime - hitEffectsAt) / .23f);
        playerArt.color = Color.Lerp(playerTint, new Color(1f, .29f, .32f, playerTint.a), flash);
    }

    void OnGUI()
    {
        hud ??= new ChasquiHudStyle();
        var previous = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity,
            new Vector3(Screen.width / 1280f, Screen.height / 720f, 1f));

        float rationGlow = Mathf.Clamp01((rationGlowUntil - Time.unscaledTime) / .9f);
        float step = Mathf.Clamp01((Time.unscaledTime - hitEffectsAt) / HitPulseDuration);
        float hitPulse = Mathf.Sin(step * Mathf.PI) * (1f - step) * 1.55f;
        hud.DrawCounters(health, healthBeforeRation, rationGlow, healthBeforeHit, hitPulse, quipus, RequiredQuipus, gold);
        if (Time.unscaledTime < goldNoticeUntil)
            hud.WoodenLabel(new Rect(405, 20, 64, 30), $"+{goldJustCollected}");

        if (hud.DrawBlessings(coca > 0, vase > 0, crown > 0, ultimateReady - Time.time, !choosing && !ended))
            Ultimate();

        DrawObjectives();
        if ((firstEncounter ? fieldPhase == FieldPhase.Practice : elapsed < 12) && !ended)
            hud.Note(new Rect(210, 664, 860, 36), firstEncounter
                ? "WASD / flechas: caminar   ·   Clic: lanzar   ·   Prueba tu lanza con la diana"
                : "WASD / flechas: caminar   ·   Clic en enemigo: lanzar   ·   Pasa sobre el botín: recoger");
        if (firstEncounter && fieldPhase == FieldPhase.Practice && elapsed < 10f)
            hud.Note(new Rect(315, 609, 650, 36), "Recupera los tres quipus para reabrir la ruta de la aldea.");
        DrawGuardianDialogue();
        DrawStandPrompt();
        if (!ended && !choosing && route != null) route.DrawLetter(hud);
        if (firstEncounter && !ended && !choosing && quipuNoticeUntil > Time.time)
            hud.Note(new Rect(370, 659, 540, 36), quipus == 1
                ? "Primer quipu · Se abrió la cerca del maizal"
                : "Segundo quipu · Los faroles de La Plaza están encendidos");

        if (choosing)
        {
            blessingMenu ??= new ChasquiBlessingMenu();
            string context = firstEncounter ? "Antes de enfrentar al " + BossName : "¡Quipu recuperado!";
            int selected = blessingMenu.Draw(context, hud);
            if (selected >= 0) ChoosePower(selected);
        }

        string summary = won && firstEncounter ? "Mensaje en camino · Ruta de la aldea recuperada" :
            $"{quipus}/{RequiredQuipus} quipus · {kills} enemigos";
        if (ended && hud.Result(won, summary))
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        GUI.matrix = previous;
    }

    bool BossHudVisible => firstEncounter && enemies.Count > 0 &&
        (enemies[0].fieldWatcher || enemies[0].trailBoss);

    bool HudContains(Vector2 point)
    {
        if (ChasquiHudStyle.Counters.Contains(point) || ChasquiHudStyle.Blessings.Contains(point))
            return true;
        return BossHudVisible
            ? new Rect(BossHud.x, BossHud.y, 320, 94).Contains(point)
            : (!firstEncounter || fieldPhase != FieldPhase.Boss) && ChasquiHudStyle.Objective.Contains(point);
    }

    void DrawObjectives()
    {
        if (ended || choosing)
            return;

        if (!firstEncounter)
        {
            hud.Mission(guardian != null ? "Entrega los quipus a la Guardiana" :
                "Recupera los quipus de los enemigos morados");
            return;
        }

        if (BossHudVisible)
        {
            var boss = enemies[0];
            hud.Boss(BossHud, BossName, boss.hp, round == 2 ? SentinelHealth : round == 1 ? SlingerHealth : WatcherHealth);
            string warning = null;
            if (boss.stompAt > Time.time)
                warning = "¡Aléjate del pisotón!";
            else if (boss.fireAt > Time.time)
                warning = "¡Sal de las grietas encendidas!";
            else if (boss.trailBoss && boss.throwUntil > Time.time)
                warning = "¡Busca refugio detrás de las rocas!";
            else if (boss.chargeUntil - Time.time > .65f)
                warning = "¡Esquiva la embestida!";
            if (warning != null)
                hud.Note(new Rect(18, 136, 320, 36), warning);
            return;
        }

        if (fieldPhase == FieldPhase.Boss)
            return;

        string objective = fieldPhase switch
        {
            FieldPhase.Practice => "Sigue las luciérnagas hacia los cultivos",
            FieldPhase.Wave => $"{ZoneName} · {kills - waveKillsAtStart}/{WaveGoal}",
            FieldPhase.Travel => quipus == 1 ? "Cruza el paso hacia El Sendero" : "Sigue los faroles hacia La Plaza",
            FieldPhase.Deliver => CanDeliver ? "E · Entregar los quipus" : "Vuelve con la Guardiana por el atajo",
            FieldPhase.CarryMessage => "Lleva el mensaje por la salida de la aldea",
            _ => "Recoge el quipu"
        };
        hud.Mission(objective);
    }
    void DrawStandPrompt()
    {
        var stand = AvailableStand;
        if (ended || choosing || !NearStand(stand, 4.4f) || stand.Sold || Camera.main == null) return;
        Vector3 screen = Camera.main.WorldToViewportPoint(stand.transform.position + Vector3.up * 1.55f);
        if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1) return;
        string prompt = "Puesto de raciones";
        if (NearStand(stand, RationRange))
        {
            if (health == MaxHalfHearts) prompt = "Tienes la vida al máximo";
            else if (gold < ChasquiRationStand.Price) prompt = $"Ración · Te faltan {ChasquiRationStand.Price - gold} monedas";
            else prompt = $"E · Comprar ración · {ChasquiRationStand.Price} monedas";
        }
        hud.StandPrompt(new Vector2(screen.x * 1280f, (1f - screen.y) * 720f), prompt);
    }

    void OnDestroy()
    {
        Time.timeScale = 1;
        foreach (var sprite in new[] { sparkSprite, spearSprite, goldSprite, quipuSprite, trainingSprite, guardianSprite, standSprite })
        {
            if (sprite == null) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
    }
}
