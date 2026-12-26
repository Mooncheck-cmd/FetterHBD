using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Procedural voxel title screen for the project's first scene.</summary>
public sealed class FetterMainMenu : MonoBehaviour
{
    private enum Page { Home, Story, Join, Load, Settings, Lobby, Novel, Gameplay }
    [Serializable] private sealed class LobbyState
    {
        public string[] names = new string[5];
        public string[] characters = new string[5];
        public bool[] confirmed = new bool[5];
        public bool started;
        public bool gameplayStarted;
        public int novelLine;
        public bool victoryNovel;
        public int questStage;
        public int questSpiderKills;
        public int questGoblinKills;
        public bool questSlimeKilled;
        public bool cultistArenaStarted;
        public bool cultistDefeated;
        public float cultistHealth = 100000f;
        public float cultistX;
        public float cultistZ;
        public float cultistYaw;
        public int cultistAttackIndex;
        public float cultistAttackCooldown;
        public float cultistWarningRemaining;
        public float cultistStrikeRemaining;
        public bool[] cultistTargetedPlayers = new bool[5];
        public float[] cultistTargetX = new float[5];
        public float[] cultistTargetZ = new float[5];
        public float[] posX = new float[5];
        public float[] posZ = new float[5];
        public float[] yaw = new float[5];
        public float[] mana = new float[5];
        public float[] health = new float[5];
        public bool[] dead = new bool[5];
        public float[] respawnRemaining = new float[5];
        public bool teamWipeActive;
        public float teamWipeRemaining;
        public float[] shieldRemaining = new float[5];
        public float[] revealRemaining = new float[5];
        public float[] transformRemaining = new float[5];
        public float[] fetterInvulnerableRemaining = new float[5];
        public int[] fetterPermanentAttack = new int[5];
        public int[] fetterPermanentCooldown = new int[5];
        public int[] fetterPermanentResistance = new int[5];
        public int[] fetterConversionBonus = new int[5];
        public bool[] fetterHealthConverted = new bool[5];
        public float[] lvBananaRemaining = new float[5];
        public float[] lvInvisibleRemaining = new float[5];
        public bool[] dogActive = new bool[5];
        public float[] dogRemaining = new float[5];
        public float[] dogHealth = new float[5];
        public int[] attackSequence = new int[5];
        public float[] attackDirX = new float[5];
        public float[] attackDirY = new float[5];
        public float[] attackDirZ = new float[5];
        public float teamBuffRemaining;
        public float teamBuffBonus;
        public bool spiderSpawned;
        public float spiderX;
        public float spiderZ;
        public float spiderYaw;
        public float spiderHealth = 50f;
        public int sharedGold;
        public int[] inventoryItems;
        public bool[] inventoryUpgraded;
        public int[] pendingItem = { -1, -1, -1, -1, -1 };
        public bool slimeCommandSpawned;
        public int shopNoticeSlot = -1;
        public string shopNotice = "";
        public int consoleNoticeSlot = -1;
        public string consoleNotice = "";
        public int spiderRewardAmount;
        public float spiderRewardRemaining;
        public float spiderRewardX;
        public float spiderRewardY;
        public float spiderRewardZ;
        public bool goblinSpawned;
        public float goblinX;
        public float goblinZ;
        public float goblinYaw;
        public float goblinHealth = 150f;
        public int goblinRewardAmount;
        public float goblinRewardRemaining;
        public float goblinRewardX;
        public float goblinRewardY;
        public float goblinRewardZ;
        public bool slimeSpawned;
        public float slimeX;
        public float slimeZ;
        public float slimeYaw;
        public float slimeHealth = 1000f;
        public float slimeAttackCooldownRemaining;
        public float slimeWarningRemaining;
        public float slimeStrikeRemaining;
        public bool[] slimeTargetedPlayers = new bool[5];
        public float[] slimeTargetX = new float[5];
        public float[] slimeTargetZ = new float[5];
        public int slimeRewardAmount;
        public float slimeRewardRemaining;
        public float slimeRewardX;
        public float slimeRewardY;
        public float slimeRewardZ;
        public MobUnitState[] spiderWaveUnits = new MobUnitState[10];
        public MobUnitState[] goblinWaveUnits = new MobUnitState[10];
        public float spiderWaveTimer = 20f;
        public float goblinWaveTimer = 20f;
        public float slimeRespawnRemaining;
    }
    [Serializable] private sealed class MobUnitState
    {
        public bool active;
        public bool dying;
        public bool commandSpawned;
        public float x;
        public float z;
        public float yaw;
        public float health;
        public float deathRemaining;
        public int reward;
        public float rewardRemaining;
        public float rewardY;
    }
    private sealed class Peer
    {
        public TcpClient client;
        public StreamWriter writer;
        public int slot;
    }
    private sealed class Incoming
    {
        public int slot;
        public string line;
    }
    private sealed class WalkRig
    {
        public Transform root;
        public Transform model;
        public Transform[] bones;
        public Quaternion[] baseRotations;
        public Vector3 baseModelPosition;
        public Vector3 lastRootPosition;
        public float phase;
        public float weight;
    }
    private sealed class ProjectileFx
    {
        public Transform transform;
        public Vector3 velocity;
        public float remaining;
    }
    private sealed class SpiderMotion
    {
        public Transform root;
        public Transform[] legs;
        public Quaternion[] baseRotations;
        public Vector3 basePosition;
        public bool dying;
        public float deathStartedAt;
    }
    private Page page;
    private readonly List<Transform> treeLayers = new List<Transform>();
    private readonly List<Transform> grass = new List<Transform>();
    private GUIStyle title, subtitle, button, small, panelTitle;
    private Texture2D panelTexture, buttonTexture, hoverTexture;
    private Transform characterPreviewRoot;
    private GameObject characterPreviewModel;
    private Camera characterPreviewCamera;
    private RenderTexture characterPreviewTexture;
    private Texture2D statsPanelTexture;
    private Texture2D[] statIcons;
    private Texture2D[] abilityIcons;
    private Texture2D[] greyAbilityIcons;
    private Texture2D coinIcon;
    private Texture2D[] shopItemIcons;
    private Texture2D[] upgradedShopItemIcons;
    private readonly float[] abilityCooldowns = new float[4];
    private readonly int[] lastAttackSequence = new int[5];
    private readonly Dictionary<int, GameObject> companionDogs = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, GameObject> transformedDogs = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, GameObject[]> lvQBananas = new Dictionary<int, GameObject[]>();
    private readonly Dictionary<int, GameObject> auraObjects = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, float> dogMaximumHealth = new Dictionary<int, float>();
    private readonly Dictionary<int, float> dogCurrentHealth = new Dictionary<int, float>();
    private readonly Dictionary<int, float> dogAttackDamage = new Dictionary<int, float>();
    private readonly Dictionary<GameObject, Transform[]> dogLegs = new Dictionary<GameObject, Transform[]>();
    private readonly float[] dogNextAttackTime = new float[5];
    private SpiderMotion spider;
    private SpiderMotion goblin;
    private SpiderMotion slime;
    private readonly SpiderMotion[] spiderWaveVisuals = new SpiderMotion[10];
    private readonly SpiderMotion[] goblinWaveVisuals = new SpiderMotion[10];
    private readonly float[] spiderWaveAttackTimes = new float[10];
    private readonly float[] goblinWaveAttackTimes = new float[10];
    private readonly List<ProjectileFx> projectileEffects = new List<ProjectileFx>();
    private readonly float[] dogAttackClocks = new float[5];
    private readonly float[] lvBananaNextAttackTime = new float[5];
    private float previewYaw;
    private float dialogueStartedAt;
    private float transitionStartedAt;
    private bool transitionActive;
    private int lastNovelLine = -1;
    private float movementSendTimer;
    private float cameraYaw;
    private float cameraPitch = 60f;
    private float currentHealth = 100f;
    private float currentMana = 100f;
    private float currentStamina = 100f;
    private float sprintCooldownUntil;
    private bool staminaExhausted;
    private bool targetSelectionMode;
    private float attackCooldownUntil;
    private float hostCombatBroadcastTimer;
    private float spiderNextAttackTime;
    private float lvBeamNextDamageTime;
    private float lvBeamSendTimer;
    private bool spiderCorpseRemoved;
    private bool goblinCorpseRemoved;
    private bool spiderRewardGranted;
    private bool goblinRewardGranted;
    private float goblinNextAttackTime;
    private bool slimeRewardGranted;
    private GameObject[] slimeWarningRings = new GameObject[5];
    private GameObject[] slimeTentacles = new GameObject[5];
    private int hoveredInventoryAbility = -1;
    private Vector2 inventoryAbilityMouse;
    private bool statsVisible;
    private bool gameplayBuilt;
    private bool shopOpen;
    private string shopMessage = "";
    private bool inventoryPlacementOpen;
    private int placementItemIndex = -1;
    private bool consoleOpen;
    private bool consoleFocusRequested;
    private string consoleInput = "";
    private string consoleMessage = "";
    private Transform localPlayer;
    private Transform gameRoot;
    private Transform menuSceneryRoot;
    private Transform gameplayMapRoot;
    private Transform merchantTransform;
    private Transform cultistTransform;
    private TextMesh cultistQuestText;
    private bool cultistArenaBuilt;
    private bool cultistArenaWasStarted;
    private bool cultistBossLookAdded;
    private readonly GameObject[] cultistWarningRings = new GameObject[5];
    private readonly GameObject[] cultistTentacles = new GameObject[5];
    private readonly Dictionary<int, Transform> gamePlayers = new Dictionary<int, Transform>();
    private readonly Dictionary<int, WalkRig> walkRigs = new Dictionary<int, WalkRig>();
    private readonly float[] baseStats = { 100, 100, 100, 100, 100, 100, 100 };
    private static readonly float[] GitanialStats = { 100, 110, 10, 50, 10, 0, 100 };
    private static readonly float[] LVStats = { 100, 110, 25, 50, 10, 0, 100 };
    private static readonly float[] FetterStats = { 100, 60, 20, 30, 5, 5, 120 };
    private static readonly int[] FetterAbilityManaCosts = { 25, 15, 20, 100 };
    private static readonly float[] FetterAbilityCooldowns = { 3f, 45f, 30f, 120f };
    private static readonly string[] FetterAbilityDescriptions = {
        "Длинный рывок вперёд. Противники на пути получают урон, равный урону твоей атаки.",
        "Случайная карта навсегда даёт +7 к урону, либо +7 к скорости перезарядки способностей и +7 к сопротивлению урону.",
        "Переключает обмен здоровья и урона: здоровье опускается до 25%, каждая потерянная единица даёт +20 урона. Повторно: урон опускается до 25%, каждая потерянная единица даёт +20 здоровья. Усиление постоянно.",
        "Надеваешь крест и не можешь умереть 5 секунд."
    };
    private AudioClip fetterDashClip;
    private readonly float[] itemStatModifiers = new float[7];
    private readonly float[] abilityStatModifiers = new float[7];
    private float started;
    private float volume = 0.75f;
    private const int Port = 47777;
    private static readonly Vector3 SpiderSpawnerCenter = new Vector3(-55f,0f,38f);
    private static readonly Vector3 GoblinSpawnerCenter = new Vector3(55f,0f,38f);
    private static readonly Vector3 SlimeSpawnerCenter = new Vector3(0f,0f,70f);
    private static readonly string[] NovelLines =
    {
        "Это приключение начинается в лесу",
        "Где наши герои будут Гриндить",
        "Надеюсь они не забудут",
        "Что на кнопку I — открытие инвентаря",
        "Открытие торговца на C",
        "А деньги у всех общие"
    };
    private static readonly string[] VictoryNovelLines =
    {
        "После жесточайшего гриндсизона",
        "Они смогли одержать победу как команда",
        "А Артура мы хотим отдельно поздравить с его днём рождения",
        "19 лет — не совсем приятная цифра",
        "Для молодого киберспортсмена",
        "Но дорога прокладывается к идущему",
        "И тебе, Артурчик, желаем добра",
        "И хорошей перспективы в жизни <3"
    };
    private static readonly int[] AbilityManaCosts = { 50, 15, 20, 100 };
    private static readonly float[] AbilityCooldownDurations = { 60f, 15f, 30f, 120f };

    private static readonly string[] ShopItemNames =
    {
        "Джинкина Магия", "Кровавая Маска", "SX2 броня", "Рапира",
        "Хелл и Овии", "Демон Каска", "Проказник", "Оранжевый монстр"
    };
    private static readonly int[] ShopItemPrices = { 800, 500, 900, 1000, 1500, 600, 900, 200 };
    // Stat indices: HP, mana, attack, attack speed, resistance, ability damage, movement.
    private static readonly float[,] ShopItemStats =
    {
        {150,300,0,0,0,50,0}, {-30,-50,150,0,0,0,0}, {500,0,0,0,5,0,0},
        {100,0,10,0,0,0,100}, {50,50,0,0,0,0,0}, {100,0,0,0,-10,0,0},
        {0,500,-1,0,0,0,0}, {0,0,0,0,0,20,20}
    };
    private static readonly float[] ShopItemManaRegen = { 10,0,0,0,10,0,-4,0 };
    private static readonly float[] ShopItemCooldownReduction = { 0,0,0,0,30,0,0,0 };

    private static readonly int[] LVAbilityManaCosts = { 35, 1, 50, 100 };
    private static readonly float[] LVAbilityCooldownDurations = { 40f, 0f, 60f, 120f };

    private static readonly string[] AbilityDescriptions =
    {
        "Создаёт рядом светло-коричневую собаку на 60 секунд. Здоровье: 50 + 0,5 за каждую единицу твоего максимального HP. Урон: 15 + 1 за каждую единицу максимального HP. Скорость атаки: 1,5 атаки в секунду. Над собакой отображается полоска здоровья без цифр.",
        "На 5 секунд усиливает урон и скорость атаки всех союзных игроков и существ на 20 + 2 за каждую единицу твоего максимального HP. Вокруг усиленных союзников появляется жёлтая аура.",
        "Подсвечивает всех игроков жёлтым контуром сквозь стены и показывает над ними номера. Выбери цель: 0 — ты, 1–4 — другие игроки. Цель получает щит: +75 к сопротивлению урону на 5 секунд.",
        "На 45 секунд меняет твою модель на модель собаки из способности Q и переводит атаку в ближний бой. Урон атаки: 50 + 1 за каждую единицу максимальной маны. Скорость атаки уменьшается на 20."
    };
    private static readonly string[] LVAbilityDescriptions =
    {
        "Создаёт вращающиеся бананы рядом с LV на 10 секунд. Бананы атакуют врага в радиусе крутилки и наносят урон.",
        "Выстрел концентрированным лучом банана по цели. Прицел следует за курсором мыши.",
        "Создаёт прозрачный барьер вокруг LV на 10 секунд. Барьер снижает получаемый урон на 60%.",
        "LV исчезает из мира на 10 секунд, затем возрождается с полным здоровьем и маной."
    };
    private static readonly string[] CharacterNames = { "gitanial", "Mooncheck", "LV", "Fetter", "Teodoro" };
    private static readonly string[] CharacterModelFiles = { "Character01_Uniform", "Character02_HoodedParka", "Character03_GlassesPortrait", "Character04_BlackTee", "Character05_LongCoat" };
    private string nickname;
    private string address = "127.0.0.1";
    private string hostIpAddress = "";
    private string networkMessage = "";
    private string pendingNetworkMessage;
    private int selectedCharacter;
    private int mySlot = -1;
    private bool isHost;
    private TcpListener listener;
    private TcpClient client;
    private StreamWriter clientWriter;
    private readonly List<Peer> peers = new List<Peer>();
    private readonly Queue<Incoming> incoming = new Queue<Incoming>();
    private readonly object incomingLock = new object();
    private LobbyState lobby = new LobbyState();

    private void Start()
    {
        fetterDashClip=Resources.Load<AudioClip>("FetterDash");
        CleanupOldCharacterPreviews();
        started = Time.time;
        nickname = PlayerPrefs.GetString("FetterHBD.Nickname", "");
        menuSceneryRoot = new GameObject("FetterHBD menu scenery").transform;
        BuildScenery();
        MakeTextures();
        MakeStatIcons();
        MakeAbilityIcons();
        MakeCoinIcon();
        MakeShopItemIcons();
        CreateCharacterPreview();
    }

    private void BuildScenery()
    {
        Camera camera = GetComponent<Camera>();
        if (camera == null) camera = Camera.main;
        if (camera != null)
        {
            // Preview models are rendered only by the transparent UI preview camera.
            camera.cullingMask &= ~(1 << 30);
            camera.orthographic = false;
            camera.fieldOfView = 58f;
            camera.transform.position = new Vector3(0, 0.35f, -7.5f);
            camera.transform.LookAt(new Vector3(0, 2.8f, 5f));
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.47f, 0.75f, 0.83f);
        }

        RenderSettings.ambientLight = new Color(0.78f, 0.82f, 0.72f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.68f, 0.82f, 0.74f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 22;
        RenderSettings.fogEndDistance = 60;
        MakeCube("Meadow", new Vector3(0, -0.75f, 7), new Vector3(45, 0.5f, 38), new Color(0.31f, 0.63f, 0.26f));

        // A single stepped evergreen, with each tier gently swaying at a different phase.
        MakeCube("Tree trunk", new Vector3(5.15f, 0.2f, 1.8f), new Vector3(0.55f, 1.6f, 0.55f), new Color(0.40f, 0.25f, 0.13f));
        AddTier("Lower boughs", 1.35f, 2.7f, new Color(0.10f, 0.40f, 0.23f), 0.0f);
        AddTier("Middle boughs", 2.75f, 2.05f, new Color(0.12f, 0.48f, 0.27f), 0.8f);
        AddTier("Top boughs", 4.0f, 1.35f, new Color(0.17f, 0.56f, 0.31f), 1.6f);

        UnityEngine.Random.State oldState = UnityEngine.Random.state;
        UnityEngine.Random.InitState(241);
        for (int i = 0; i < 80; i++)
        {
            float x = UnityEngine.Random.Range(-11f, 11f), z = UnityEngine.Random.Range(1.0f, 14f);
            if (Mathf.Abs(x - 5.15f) < 1.9f && z < 5f) continue;
            float h = UnityEngine.Random.Range(0.25f, 0.8f);
            Transform tuft = MakeCube("Wind grass", new Vector3(x, -0.46f + h * 0.43f, z),
                new Vector3(UnityEngine.Random.Range(0.13f, 0.24f), h, UnityEngine.Random.Range(0.13f, 0.24f)),
                Color.Lerp(new Color(0.25f, 0.52f, 0.21f), new Color(0.47f, 0.69f, 0.29f), UnityEngine.Random.value));
            grass.Add(tuft);
        }
        UnityEngine.Random.state = oldState;
    }

    private void AddTier(string name, float y, float width, Color color, float phase)
    {
        Transform pivot = new GameObject(name + " (wind pivot)").transform;
        if(menuSceneryRoot!=null)pivot.SetParent(menuSceneryRoot,true);
        pivot.position = new Vector3(5.15f, y, 1.8f);
        int side = 3;
        for (int ix = -side; ix <= side; ix++)
        for (int iz = -side; iz <= side; iz++)
        {
            if (Mathf.Abs(ix) + Mathf.Abs(iz) > side + 1) continue;
            float step = width / (side * 2 + 1);
            MakeCube("Pine voxel", new Vector3(ix * step, 0, iz * step), new Vector3(step * 1.12f, 0.82f, step * 1.12f),
                Color.Lerp(color, new Color(0.07f, 0.30f, 0.19f), (ix + iz + side * 2) * 0.025f), pivot);
        }
        treeLayers.Add(pivot);
    }

    private Transform MakeCube(string name, Vector3 position, Vector3 scale, Color color, Transform parent = null)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        Transform destination=parent!=null?parent:menuSceneryRoot;
        cube.transform.SetParent(destination, destination == null);
        cube.transform.localPosition = position;
        cube.transform.localScale = scale;
        var renderer = cube.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.color = color;
        renderer.sharedMaterial = material;
        return cube.transform;
    }

    private void MakeTextures()
    {
        panelTexture = Solid(new Color(0, 0, 0, 0));
        buttonTexture = Solid(new Color(0.10f, 0.32f, 0.17f, 0.98f));
        hoverTexture = Solid(new Color(0.23f, 0.48f, 0.25f, 1f));
        statsPanelTexture = Solid(new Color(0.025f, 0.055f, 0.05f, 0.92f));
    }

    private Texture2D Solid(Color c)
    {
        var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t;
    }

    private void MakeStatIcons()
    {
        Color[] colors = { new Color(.95f,.25f,.28f), new Color(.3f,.65f,1f), new Color(1f,.72f,.28f), new Color(.95f,.86f,.4f), new Color(.52f,.75f,.95f), new Color(.85f,.55f,1f), new Color(.4f,.9f,.55f) };
        statIcons = new Texture2D[7];
        for (int kind = 0; kind < statIcons.Length; kind++)
        {
            Texture2D icon = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float px = (x - 15.5f) / 12f, py = (y - 15.5f) / 12f;
                float radius = Mathf.Sqrt(px * px + py * py);
                bool mark = false;
                if (kind == 0)
                {
                    float hx = px * 1.15f, hy = py * 1.15f;
                    float q = hx * hx + hy * hy - 1f;
                    mark = q*q*q - hx*hx*hy*hy*hy <= 0;
                }
                else if (kind == 1) mark = (radius < .47f && py > -.1f) || (py <= -.1f && py > -.95f && Mathf.Abs(px) < (.95f + py) * .55f);
                else if (kind == 2) mark = (Mathf.Abs(px + py) < .11f && px > -.65f && py < .65f) || (Mathf.Abs(px - py) < .12f && Mathf.Abs(px) < .42f && Mathf.Abs(py) < .42f);
                else if (kind == 3) mark = (radius > .55f && radius < .76f) || (px > .5f && py > .25f && py < .55f) || (px > .5f && py > .25f && py < .55f && Mathf.Abs(px + py - 1.1f) < .15f);
                else if (kind == 4) mark = InsidePolygon(px, py, new Vector2[] { new Vector2(0, .9f), new Vector2(.7f,.6f), new Vector2(.6f,-.2f), new Vector2(0,-.9f), new Vector2(-.6f,-.2f), new Vector2(-.7f,.6f) });
                else if (kind == 5) mark = Mathf.Abs(px) < .11f || Mathf.Abs(py) < .11f || Mathf.Abs(px-py) < .12f || Mathf.Abs(px+py) < .12f;
                else mark = InsidePolygon(px, py, new Vector2[] { new Vector2(-.8f,-.55f), new Vector2(.2f,-.55f), new Vector2(.45f,-.15f), new Vector2(.85f,-.1f), new Vector2(.85f,-.55f), new Vector2(.6f,-.8f), new Vector2(-.65f,-.8f) });
                pixels[y * 32 + x] = mark ? colors[kind] : new Color(0, 0, 0, 0);
            }
            icon.SetPixels(pixels); icon.Apply(); statIcons[kind] = icon;
        }
    }

    private static bool InsidePolygon(float x, float y, Vector2[] points)
    {
        bool inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            Vector2 a = points[i], b = points[j];
            if ((a.y > y) != (b.y > y) && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
        }
        return inside;
    }

    private void MakeAbilityIcons()
    {
        abilityIcons = new Texture2D[4];
        greyAbilityIcons = new Texture2D[4];
        for (int kind = 0; kind < 4; kind++)
        {
            Color baseColor = kind == 0 ? new Color(.73f,.48f,.27f) : kind == 1 ? new Color(1f,.78f,.15f) : kind == 2 ? new Color(.35f,.75f,1f) : new Color(.8f,.42f,.96f);
            Texture2D icon = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[64*64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float px = (x - 31.5f) / 25f, py = (y - 31.5f) / 25f;
                float radius = Mathf.Sqrt(px*px + py*py);
                bool mark;
                if (kind == 0)
                    mark = InsidePolygon(px, py, new Vector2[] { new Vector2(-.82f,.15f),new Vector2(-.8f,.8f),new Vector2(-.25f,.62f),new Vector2(.25f,.62f),new Vector2(.8f,.8f),new Vector2(.82f,.15f),new Vector2(.65f,-.5f),new Vector2(0,-.8f),new Vector2(-.65f,-.5f) });
                else if (kind == 1) mark = radius < .42f || (radius > .55f && radius < .7f && (Mathf.Abs(px)<.11f || Mathf.Abs(py)<.11f || Mathf.Abs(px-py)<.12f || Mathf.Abs(px+py)<.12f));
                else if (kind == 2) mark = InsidePolygon(px, py, new Vector2[] { new Vector2(0,.95f),new Vector2(.75f,.6f),new Vector2(.62f,-.2f),new Vector2(0,-.95f),new Vector2(-.62f,-.2f),new Vector2(-.75f,.6f) });
                else mark = (radius < .33f && py < -.15f) || (Mathf.Pow(px+.52f,2)+Mathf.Pow(py-.38f,2)<.13f) || (Mathf.Pow(px+.18f,2)+Mathf.Pow(py-.68f,2)<.13f) || (Mathf.Pow(px-.2f,2)+Mathf.Pow(py-.68f,2)<.13f) || (Mathf.Pow(px-.54f,2)+Mathf.Pow(py-.36f,2)<.13f);
                pixels[y*64+x] = mark ? baseColor : new Color(0,0,0,0);
            }
            icon.SetPixels(pixels); icon.Apply(); abilityIcons[kind] = icon;
            Texture2D grey = new Texture2D(64,64,TextureFormat.RGBA32,false);
            Color[] greyPixels = new Color[pixels.Length];
            for (int i=0;i<pixels.Length;i++) greyPixels[i] = pixels[i].a > 0 ? new Color(.45f,.45f,.45f,1) : new Color(0,0,0,0);
            grey.SetPixels(greyPixels); grey.Apply(); greyAbilityIcons[kind] = grey;
        }
    }

    private void MakeCoinIcon()
    {
        coinIcon = new Texture2D(64,64,TextureFormat.RGBA32,false);
        Color[] pixels = new Color[64*64];
        for (int y=0;y<64;y++)
        for (int x=0;x<64;x++)
        {
            float dx=x-31.5f, dy=y-31.5f, radius=Mathf.Sqrt(dx*dx+dy*dy);
            Color color = new Color(0,0,0,0);
            if (radius<=29f) color = radius>25f ? new Color(.62f,.32f,.06f,1f) : new Color(1f,.72f,.12f,1f);
            if (radius<19f && (Mathf.Abs(dx)<3.5f || Mathf.Abs(dy)<3.5f || Mathf.Abs(dx-dy)<3f || Mathf.Abs(dx+dy)<3f))
                color = new Color(1f,.9f,.42f,1f);
            pixels[y*64+x]=color;
        }
        coinIcon.SetPixels(pixels);
        coinIcon.Apply();
    }

    private void MakeShopItemIcons()
    {
        Color[] colors =
        {
            new Color(.55f,.15f,.85f), new Color(.75f,.07f,.13f), new Color(.48f,.51f,.58f), new Color(.80f,.82f,.90f),
            new Color(.36f,.20f,.52f), new Color(.34f,.31f,.29f), new Color(.08f,.75f,.83f), new Color(1f,.42f,.04f)
        };
        shopItemIcons = new Texture2D[ShopItemNames.Length];
        upgradedShopItemIcons = new Texture2D[ShopItemNames.Length];
        for (int item = 0; item < shopItemIcons.Length; item++)
        {
            Texture2D icon = Resources.Load<Texture2D>("ShopItems/Item" + (item + 1));
            upgradedShopItemIcons[item] = Resources.Load<Texture2D>("ShopItems/Upgrade" + (item + 1));
            if (icon != null) { shopItemIcons[item] = icon; continue; }
            icon = new Texture2D(64,64,TextureFormat.RGBA32,false) { filterMode = FilterMode.Bilinear, name = "Shop item placeholder " + (item + 1) };
            for (int y=0;y<64;y++) for (int x=0;x<64;x++)
            {
                float dx=x-31.5f, dy=y-31.5f, radius=Mathf.Sqrt(dx*dx+dy*dy);
                Color c = radius < 27f ? colors[item] : new Color(0,0,0,0);
                if (radius < 27f && dy > 10f) c = Color.Lerp(c,Color.white,Mathf.Clamp01((dy-10f)/42f)*.2f);
                if (radius < 22f && dx < -10f && dy > 12f) c = Color.Lerp(c,Color.white,.45f);
                icon.SetPixel(x,y,c);
            }
            icon.Apply();
            shopItemIcons[item]=icon;
        }
    }

    private void Update()
    {
        ProcessNetwork();
        UpdateProjectileEffects();
        if (characterPreviewRoot != null)
        {
            if (page == Page.Lobby) previewYaw = (previewYaw + 16f * Time.deltaTime) % 360f;
            characterPreviewRoot.rotation = Quaternion.Euler(0, page == Page.Lobby ? previewYaw : 0f, 0);
            bool showPreview = page == Page.Lobby || (page == Page.Gameplay && statsVisible);
            characterPreviewRoot.gameObject.SetActive(showPreview);
            if (characterPreviewCamera != null) characterPreviewCamera.enabled = showPreview;
        }
        if (isHost && gameplayBuilt) TickHostCombatState();
        if (page == Page.Gameplay) { UpdateGameplay(); UpdateCombatVisuals(); }
        float t = Time.time - started;
        for (int i = 0; i < treeLayers.Count; i++)
            treeLayers[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.8f + i * 0.55f) * (3.4f + i * 0.8f));
        for (int i = 0; i < grass.Count; i++)
            grass[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.2f + i * 1.7f) * 12f, 0, Mathf.Sin(t * 1.1f + i) * 18f);
    }

    private void OnGUI()
    {
        if (title == null) SetupStyles();
        float s = Mathf.Clamp(Screen.height / 700f, 0.72f, 1.4f);
        button.fontSize = Mathf.RoundToInt(26 * s);
        small.fontSize = Mathf.RoundToInt(16 * s);
        title.fontSize = Mathf.RoundToInt(54 * s);
        panelTitle.fontSize = Mathf.RoundToInt(34 * s);
        float panelW = Mathf.Min(560 * s, Screen.width - 32);
        float panelH = 500 * s;
        Rect panel = new Rect((Screen.width - panelW) * 0.5f, (Screen.height - panelH) * 0.52f, panelW, panelH);

        if (page == Page.Home)
        {
            Rect heading = new Rect(panel.x + 14, panel.y + 15 * s, panel.width - 28, 72 * s);
            GUI.Label(heading, "FetterHBD", title);
            GUI.Label(new Rect(heading.x, heading.y + 72 * s, heading.width, 32 * s), "HBD  ·  happybirthday", subtitle);
            GUI.color = new Color(0.72f, 0.86f, 0.60f);
            GUI.DrawTexture(new Rect(panel.center.x - 42 * s, panel.y + 125 * s, 84 * s, 2 * s), Texture2D.whiteTexture);
            GUI.color = Color.white;
            string[] labels = { "История", "Загрузиться", "Настройки", "Выход" };
            for (int i = 0; i < labels.Length; i++)
            {
                Rect r = new Rect(panel.x + 42 * s, panel.y + (155 + i * 76) * s, panel.width - 84 * s, 62 * s);
                if (GUI.Button(r, labels[i], button))
                {
                    if (i == 0) page = Page.Story;
                    else if (i == 1) page = Page.Load;
                    else if (i == 2) page = Page.Settings;
                    else if (Application.isPlaying) Application.Quit();
                }
            }
        }
        else if (page == Page.Story) DrawNetworkMenu(s);
        else if (page == Page.Join) DrawJoinMenu(s);
        else if (page == Page.Lobby) DrawLobbyFullScreen(s);
        else if (page == Page.Novel) DrawNovel(s);
        else if (page == Page.Gameplay)
        {
            DrawGameplay(s);
            DrawResourceHud(s);
            DrawAbilityHud(s);
            DrawSharedGold(s);
            DrawSpiderGoldPopup(s);
            DrawGoblinGoldPopup(s);
            DrawSlimeGoldPopup(s);
            DrawWaveRewardPopups(s);
            DrawMerchantPrompt(s);
            DrawCultistPrompt(s);
            if (shopOpen) DrawShop(s);
            if (inventoryPlacementOpen) DrawInventoryPlacement(s);
            if (consoleOpen) DrawDeveloperConsole(s);
        }
        else DrawSubpage(panel, s);
        if (page == Page.Gameplay && statsVisible && hoveredInventoryAbility >= 0)
            DrawAbilityTooltip(hoveredInventoryAbility, inventoryAbilityMouse, s);
        DrawTransition();
        if (page == Page.Gameplay) DrawDeathOverlay(s);
    }

    private void DrawNetworkMenu(float s)
    {
        float w = Screen.width, h = Screen.height;
        float contentW = Mathf.Min(w * .70f, 980 * s), x = (w - contentW) * .5f;
        GUI.Label(new Rect(x, h * .08f, contentW, 62 * s), "Сетевая игра", panelTitle);
        GUI.Label(new Rect(x, h * .28f, contentW, 32 * s), "ТВОЙ НИК", small);
        nickname = GUI.TextField(new Rect(x + contentW * .08f, h * .33f, contentW * .84f, 66 * s), nickname, 20, button);
        float gap = 28 * s, half = (contentW - gap) * .5f;
        float buttonsY = h * .52f;
        if (GUI.Button(new Rect(x, buttonsY, half, 88 * s), "Хост", button)) StartHost();
        if (GUI.Button(new Rect(x + half + gap, buttonsY, half, 88 * s), "Подключиться", button)) page = Page.Join;
        if (!string.IsNullOrEmpty(networkMessage)) GUI.Label(new Rect(x, h * .69f, contentW, 34 * s), networkMessage, small);
        if (GUI.Button(new Rect(w * .32f, h * .88f, w * .36f, 66 * s), "Вернуться", button)) { StopNetwork(); page = Page.Home; }
    }

    private void DrawJoinMenu(float s)
    {
        float w = Screen.width, h = Screen.height;
        float contentW = Mathf.Min(w * .70f, 980 * s), x = (w - contentW) * .5f;
        GUI.Label(new Rect(x, h * .08f, contentW, 62 * s), "Подключиться к лобби", panelTitle);
        GUI.Label(new Rect(x, h * .23f, contentW, 32 * s), "ТВОЙ НИК", small);
        nickname = GUI.TextField(new Rect(x + contentW * .08f, h * .28f, contentW * .84f, 66 * s), nickname, 20, button);
        GUI.Label(new Rect(x, h * .43f, contentW, 32 * s), "IP-АДРЕС ХОСТА", small);
        address = GUI.TextField(new Rect(x + contentW * .08f, h * .48f, contentW * .84f, 66 * s), address, 64, button);
        if (GUI.Button(new Rect(x + contentW * .2f, h * .62f, contentW * .6f, 82 * s), "Войти в лобби", button)) JoinHost();
        if (!string.IsNullOrEmpty(networkMessage)) GUI.Label(new Rect(x, h * .75f, contentW, 38 * s), networkMessage, small);
        if (GUI.Button(new Rect(w * .32f, h * .88f, w * .36f, 66 * s), "Назад", button)) { networkMessage = ""; page = Page.Story; }
    }

    private void DrawNovel(float s)
    {
        float w = Screen.width, h = Screen.height;
        Rect panel = new Rect(w * .055f, h * .70f, w * .89f, h * .25f);
        GUI.DrawTexture(panel, statsPanelTexture);
        string[] lines = lobby.victoryNovel ? VictoryNovelLines : NovelLines;
        string line = lines[Mathf.Clamp(lobby.novelLine, 0, lines.Length - 1)];
        int visible = Mathf.Clamp(Mathf.FloorToInt((Time.time - dialogueStartedAt) * 32f), 0, line.Length);
        GUIStyle dialogue = new GUIStyle(small) { fontSize = Mathf.RoundToInt(28 * s), alignment = TextAnchor.MiddleLeft, wordWrap = true };
        GUI.Label(new Rect(panel.x + 34*s, panel.y + 22*s, panel.width - 68*s, panel.height - 70*s), line.Substring(0, visible), dialogue);
        if (lobby.victoryNovel) DrawVictoryRoster(s);
        if (isHost && GUI.Button(new Rect(panel.xMax - 220*s, panel.yMax - 64*s, 180*s, 46*s), "Далее", button))
        {
            if (visible < line.Length) dialogueStartedAt = Time.time - line.Length / 32f;
            else if (lobby.novelLine + 1 < lines.Length)
            {
                lobby.novelLine++; dialogueStartedAt = Time.time; BroadcastState();
            }
            else
            {
                lobby.gameplayStarted = true;
                lobby.victoryNovel = false;
                BeginTransition(); BroadcastState(); EnterGameplay();
            }
        }
        else if (!isHost)
            GUI.Label(new Rect(panel.x + 34*s, panel.yMax - 58*s, panel.width - 68*s, 36*s), "Хост перелистывает сцену", small);
    }

    private void DrawVictoryRoster(float s)
    {
        float left=Screen.width*.045f, top=Screen.height*.09f;
        float cardW=Screen.width*.91f/5f, cardH=Screen.height*.37f;
        for(int slot=0;slot<5;slot++)
        {
            if(string.IsNullOrEmpty(lobby.names[slot]))continue;
            Rect card=new Rect(left+slot*cardW,top,cardW-8*s,cardH);
            GUI.color=new Color(.01f,.025f,.02f,.78f);GUI.DrawTexture(card,Texture2D.whiteTexture);GUI.color=Color.white;
            string character=string.IsNullOrEmpty(lobby.characters[slot])?"Персонаж":lobby.characters[slot];
            GUI.Label(new Rect(card.x+6*s,card.y+6*s,card.width-12*s,28*s),lobby.names[slot]+" · "+character,small);
            string build="Билд:";
            for(int itemSlot=0;itemSlot<6;itemSlot++)
            {
                int item=GetInventoryItem(slot,itemSlot);
                if(item>=0&&item<ShopItemNames.Length)build+="\n"+ShopItemNames[item]+(IsInventoryItemUpgraded(slot,itemSlot)?" ★":"");
            }
            GUIStyle buildStyle=new GUIStyle(small){alignment=TextAnchor.UpperLeft,wordWrap=true,fontSize=Mathf.Max(10,Mathf.RoundToInt(12*s))};
            GUI.Label(new Rect(card.x+7*s,card.y+38*s,card.width-14*s,card.height-44*s),build,buildStyle);
            if(Camera.main!=null&&gamePlayers.TryGetValue(slot,out Transform player)&&player!=null)
            {
                Vector3 screen=Camera.main.WorldToScreenPoint(player.position+Vector3.up*2.7f);
                if(screen.z>0)GUI.Label(new Rect(screen.x-80*s,Screen.height-screen.y-22*s,160*s,30*s),lobby.names[slot],small);
            }
        }
    }

    private void DrawGameplay(float s)
    {
        if (!statsVisible)
        {
            Mouse cursorMouse = Mouse.current;
            Vector2 cursorPosition = cursorMouse != null ? cursorMouse.position.ReadValue() : new Vector2(Screen.width * .5f, Screen.height * .5f);
            float crosshairX = cursorPosition.x;
            float crosshairY = Screen.height - cursorPosition.y;
            GUI.color = new Color(1f,1f,1f,.30f);
            GUI.DrawTexture(new Rect(crosshairX-2*s,crosshairY-2*s,4*s,4*s),Texture2D.whiteTexture);
            if (selectedCharacter == 2)
            {
                GUI.color = new Color(.55f, 1f, .35f, .95f);
                GUI.DrawTexture(new Rect(crosshairX - 18*s, crosshairY - 1*s, 12*s, 2*s), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(crosshairX + 6*s, crosshairY - 1*s, 12*s, 2*s), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(crosshairX - 1*s, crosshairY - 18*s, 2*s, 12*s), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(crosshairX - 1*s, crosshairY + 6*s, 2*s, 12*s), Texture2D.whiteTexture);
            }
            float interval = 30f/Mathf.Max(1f,GetEffectiveStat(3));
            float ready = Mathf.Clamp01(1f-(attackCooldownUntil-Time.time)/interval);
            GUI.DrawTexture(new Rect(crosshairX-48*s,crosshairY+20*s,96*s,4*s),Texture2D.whiteTexture);
            GUI.color = new Color(1f,1f,1f,.58f);
            GUI.DrawTexture(new Rect(crosshairX-48*s,crosshairY+20*s,96*s*ready,4*s),Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (attackCooldownUntil > Time.time) GUI.Label(new Rect(crosshairX-45*s,crosshairY+28*s,90*s,26*s),(attackCooldownUntil-Time.time).ToString("0.00"),small);
            if (targetSelectionMode) DrawShieldTargetNumbers(s);
            DrawDogHealthBars(s);
            DrawSpiderHealthBar(s);
            DrawGoblinHealthBar(s);
            DrawSlimeHealthBar(s);
            DrawCultistBossHealthBar(s);
            DrawWaveEnemyHealthBars(s);
            GUI.Label(new Rect(Screen.width - 210*s, 14*s, 190*s, 34*s), "I  ·  характеристики", small);
            return;
        }
        float w = Screen.width, h = Screen.height;
        Rect panel = new Rect(w * .045f, h * .07f, w * .91f, h * .86f);
        GUI.DrawTexture(panel, statsPanelTexture);
        GUI.Label(new Rect(panel.x + 16*s, panel.y + 10*s, panel.width - 32*s, 42*s), "Персонаж и характеристики", panelTitle);

        float leftX = panel.x + panel.width * .035f, leftW = panel.width * .245f;
        GUI.Label(new Rect(leftX, panel.y + 62*s, leftW, 36*s), CharacterNames[selectedCharacter], panelTitle);
        if (characterPreviewTexture != null)
            GUI.DrawTexture(new Rect(leftX + leftW*.08f, panel.y + 100*s, leftW*.84f, panel.height*.54f), characterPreviewTexture, ScaleMode.ScaleToFit, true);

        float centerX = panel.x + panel.width * .32f, centerW = panel.width * .34f;
        GUI.Label(new Rect(centerX, panel.y + 62*s, centerW, 34*s), "СПОСОБНОСТИ", small);
        float abilityGap = 9*s, abilityW = (centerW - abilityGap*3) / 4f;
        hoveredInventoryAbility = -1;
        inventoryAbilityMouse = Event.current.mousePosition;
        for (int i = 0; i < 4; i++)
        {
            Rect slot = new Rect(centerX + i*(abilityW+abilityGap), panel.y + 100*s, abilityW, 64*s);
            if ((selectedCharacter == 0 || selectedCharacter == 2 || selectedCharacter == 3) && slot.Contains(inventoryAbilityMouse)) hoveredInventoryAbility = i;
            GUI.DrawTexture(slot, buttonTexture);
            if (selectedCharacter == 0 || selectedCharacter == 2 || selectedCharacter == 3)
            {
                GUI.DrawTexture(new Rect(slot.x+slot.width*.2f,slot.y+4*s,slot.width*.6f,slot.height-8*s),abilityIcons[i],ScaleMode.ScaleToFit,true);
                int manaCost = AbilityManaCost(selectedCharacter,i);
                GUI.Label(new Rect(slot.xMax-34*s,slot.y,32*s,22*s),manaCost.ToString(),small);
            }
            else GUI.Label(slot, new[] { "Q", "ПКМ", "E", "R" }[i], small);
            if (selectedCharacter == 0) GUI.Label(new Rect(slot.x,slot.yMax,slot.width,22*s),new[] { "Q", "ПКМ", "E", "R" }[i],small);
        }
        GUI.Label(new Rect(centerX, panel.y + 186*s, centerW, 34*s), "ПРЕДМЕТЫ", small);
        string[] itemKeys = { "Z", "X", "C", "Space", "V", "B" };
        float itemGap = 12*s, itemW = (centerW - itemGap*2) / 3f, itemH = 64*s;
        for (int i = 0; i < 6; i++)
        {
            int row = i / 3, col = i % 3;
            Rect slot = new Rect(centerX + col*(itemW+itemGap), panel.y + (224 + row*80)*s, itemW, itemH);
            GUI.DrawTexture(slot, buttonTexture);
            int item=mySlot>=0&&mySlot<5?GetInventoryItem(mySlot,i):-1;
            if(item>=0) GUI.DrawTexture(new Rect(slot.x+4*s,slot.y+4*s,42*s,42*s),GetInventoryIcon(mySlot,i),ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(slot.x+48*s,slot.y+3*s,slot.width-50*s,slot.height-6*s),item>=0?ShopItemNames[item]:itemKeys[i],new GUIStyle(small){fontSize=Mathf.RoundToInt(12*s),alignment=TextAnchor.MiddleLeft,wordWrap=true});
        }

        float statX = panel.x + panel.width * .69f, statW = panel.width * .275f;
        GUI.Label(new Rect(statX, panel.y + 62*s, statW, 34*s), "ХАРАКТЕРИСТИКИ", small);
        string[] statNames = { "Здоровье", "Мана", "Урон от атаки", "Скорость атаки", "Сопротивление урону", "Урон способностей", "Скорость передвижения" };
        float rowH = Mathf.Min(50*s, panel.height*.088f);
        for (int i = 0; i < statNames.Length; i++)
        {
            float y = panel.y + (104 + i*rowH/s)*s;
            GUI.DrawTexture(new Rect(statX, y + 5*s, 32*s, 32*s), statIcons[i], ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(statX + 42*s, y, statW - 105*s, rowH), statNames[i], small);
            GUI.Label(new Rect(statX + statW - 58*s, y, 58*s, rowH), Mathf.RoundToInt(GetEffectiveStat(i)).ToString(), small);
        }
        if (GUI.Button(new Rect(panel.xMax - 150*s, panel.yMax - 56*s, 126*s, 42*s), "Закрыть  I", button)) SetStatsVisible(false);
    }

    private void DrawAbilityTooltip(int abilityIndex, Vector2 mousePosition, float s)
    {
        string[] names = { "Q · Призыв собаки", "ПКМ · Боевой клич", "E · Защитный щит", "R · Облик собаки" };
        string[] lvNames = { "Q · Банановая крутилка", "ПКМ · Луч банана", "E · Барьер LV", "R · Исчезновение" };
        string[] fetterNames = { "Q · Рывок", "ПКМ · Карта", "E · Обмен здоровья и урона", "R · Крест" };
        Rect tooltip = new Rect(mousePosition.x + 18*s, mousePosition.y + 18*s, 370*s, 230*s);
        if (tooltip.xMax > Screen.width - 8*s) tooltip.x = mousePosition.x - tooltip.width - 14*s;
        if (tooltip.yMax > Screen.height - 8*s) tooltip.y = Screen.height - tooltip.height - 8*s;
        tooltip.x = Mathf.Clamp(tooltip.x, 8*s, Mathf.Max(8*s, Screen.width - tooltip.width - 8*s));
        tooltip.y = Mathf.Clamp(tooltip.y, 8*s, Mathf.Max(8*s, Screen.height - tooltip.height - 8*s));
        GUI.color = new Color(.015f,.055f,.035f,.97f);
        GUI.DrawTexture(tooltip, Texture2D.whiteTexture);
        GUI.color = Color.white;
        bool lv = selectedCharacter == 2;
        bool fetter=selectedCharacter==3;
        GUI.Label(new Rect(tooltip.x + 13*s, tooltip.y + 9*s, tooltip.width - 26*s, 27*s), fetter?fetterNames[abilityIndex]:lv ? lvNames[abilityIndex] : names[abilityIndex], panelTitle);
        int manaCost = AbilityManaCost(selectedCharacter,abilityIndex);
        float cooldown = selectedCharacter==0||fetter?GetAbilityCooldownDuration(abilityIndex):AbilityCooldownDuration(selectedCharacter,abilityIndex);
        GUI.Label(new Rect(tooltip.x + 13*s, tooltip.y + 38*s, tooltip.width - 26*s, 24*s),
            "Мана: " + manaCost + "   ·   Перезарядка: " + cooldown.ToString("0.#") + " сек.", small);

        GUIStyle descriptionStyle = new GUIStyle(small)
        {
            fontSize = Mathf.Max(11, Mathf.RoundToInt(14*s)),
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        GUI.Label(new Rect(tooltip.x + 13*s, tooltip.y + 66*s, tooltip.width - 26*s, tooltip.height - 76*s), fetter?FetterAbilityDescriptions[abilityIndex]:lv ? LVAbilityDescriptions[abilityIndex] : AbilityDescriptions[abilityIndex], descriptionStyle);
    }

    private bool IsNearMerchant()
    {
        return merchantTransform!=null&&localPlayer!=null&&FlatDistance(merchantTransform.position,localPlayer.position)<=6.75f;
    }

    private void SetShopOpen(bool open)
    {
        shopOpen=open;
        Cursor.lockState=open?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=open;
        if(open)shopMessage="";
    }

    private void DrawMerchantPrompt(float s)
    {
        if(shopOpen||!IsNearMerchant())return;
        GUI.color=new Color(.025f,.055f,.04f,.88f);
        GUI.DrawTexture(new Rect(Screen.width*.5f-112*s,Screen.height*.72f,224*s,38*s),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(new Rect(Screen.width*.5f-108*s,Screen.height*.72f,216*s,38*s),"C  ·  Магазин",small);
    }

    private void DrawCultistPrompt(float s)
    {
        if(!IsNearCultist()||shopOpen)return;
        string prompt=lobby.questStage>=3&&!lobby.cultistArenaStarted?"C  ·  Поговорить с культистом":"Выполняйте задание культиста";
        GUI.color=new Color(.025f,.055f,.04f,.88f);
        GUI.DrawTexture(new Rect(Screen.width*.5f-180*s,Screen.height*.77f,360*s,42*s),Texture2D.whiteTexture);
        GUI.color=Color.white;GUI.Label(new Rect(Screen.width*.5f-176*s,Screen.height*.77f,352*s,42*s),prompt,small);
    }

    private void InteractWithCultist()
    {
        if(lobby.questStage<3||lobby.cultistArenaStarted||lobby.cultistDefeated||!IsNearCultist())return;
        if(isHost)BeginCultistArena(mySlot);else SendToHost("CULTIST");
    }

    private void DrawShop(float s)
    {
        float w=Screen.width,h=Screen.height;
        Rect panel=new Rect(w*.055f,h*.045f,w*.89f,h*.91f);
        GUI.color=new Color(.012f,.035f,.025f,.97f); GUI.DrawTexture(panel,Texture2D.whiteTexture); GUI.color=Color.white;
        GUI.Label(new Rect(panel.x+20*s,panel.y+12*s,panel.width-180*s,45*s),"Торговец  ·  Общая казна",panelTitle);
        GUI.DrawTexture(new Rect(panel.x+panel.width-190*s,panel.y+16*s,32*s,32*s),coinIcon,ScaleMode.ScaleToFit,true);
        GUI.Label(new Rect(panel.x+panel.width-150*s,panel.y+12*s,130*s,42*s),lobby.sharedGold.ToString(),panelTitle);
        float gap=12*s, top=panel.y+68*s, bottom=panel.yMax-58*s;
        float cardW=(panel.width-gap*5)/4f, cardH=(bottom-top-gap)/2f;
        string[] effects=
        {
            "+50 урон способностей  ·  +150 HP  ·  +300 маны  ·  +10 восстановления маны",
            "+150 урон атаки  ·  −30 HP  ·  −50 маны",
            "+500 HP  ·  +5 сопротивления урону",
            "+10 урон атаки  ·  +100 HP  ·  +100 скорости передвижения",
            "−30 сек. перезарядки  ·  +10 восстановления маны  ·  +50 HP  ·  +50 маны",
            "+100 HP  ·  −10 сопротивления урону",
            "−1 урон атаки  ·  −4 восстановления маны  ·  +500 маны",
            "+20 урон способностей  ·  +20 скорости передвижения"
        };
        GUIStyle purchaseStyle=new GUIStyle(button){fontSize=Mathf.RoundToInt(17*s),wordWrap=true};
        for(int item=0;item<ShopItemNames.Length;item++)
        {
            int row=item/4,col=item%4;
            Rect card=new Rect(panel.x+gap+col*(cardW+gap),top+row*(cardH+gap),cardW,cardH);
            GUI.color=new Color(.045f,.095f,.065f,1f); GUI.DrawTexture(card,Texture2D.whiteTexture); GUI.color=Color.white;
            int ownedSlot=FindOwnedItemSlot(mySlot,item);
            bool upgraded=ownedSlot>=0&&IsInventoryItemUpgraded(mySlot,ownedSlot);
            GUI.DrawTexture(new Rect(card.x+10*s,card.y+9*s,54*s,54*s),GetShopItemIcon(item,ownedSlot>=0),ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(card.x+70*s,card.y+7*s,card.width-78*s,56*s),ShopItemNames[item],small);
            string effectText=effects[item]+(upgraded?"\nУлучшенный предмет: характеристики ×5":"");
            GUI.Label(new Rect(card.x+12*s,card.y+68*s,card.width-24*s,card.height-116*s),effectText,new GUIStyle(small){alignment=TextAnchor.UpperLeft,wordWrap=true,fontSize=Mathf.RoundToInt(14*s)});
            int itemCount=CountInventoryItems(mySlot);
            bool waitingForPlacement=lobby.pendingItem[mySlot]>=0;
            bool canBuy=itemCount<6&&!waitingForPlacement;
            Rect buy=new Rect(card.x+12*s,card.yMax-42*s,card.width-24*s,34*s);
            string label;
            bool canClick;
            if(waitingForPlacement){label="Разместите предмет";canClick=false;}
            else if(ownedSlot>=0&&upgraded){label="Улучшено ×5";canClick=false;}
            else if(ownedSlot>=0){label="Улучшить ×5  ·  "+(ShopItemPrices[item]*3);canClick=true;}
            else if(itemCount>=6){label="Инвентарь заполнен";canClick=false;}
            else {label="Купить  ·  "+ShopItemPrices[item];canClick=true;}
            GUI.enabled=canClick;
            if(GUI.Button(buy,label,purchaseStyle))
            {
                if(ownedSlot>=0)RequestItemUpgrade(item);
                else RequestItemPurchase(item);
            }
            GUI.enabled=true;
            if(shopItemIcons[item]!=null) GUI.Label(new Rect(card.xMax-29*s,card.yMax-40*s,18*s,30*s),"◉",small);
        }
        GUI.Label(new Rect(panel.x+18*s,panel.yMax-48*s,panel.width-160*s,34*s),shopMessage,small);
        if(GUI.Button(new Rect(panel.xMax-132*s,panel.yMax-48*s,112*s,34*s),"Закрыть  C",button))SetShopOpen(false);
        if(Event.current.type==EventType.KeyDown&&Event.current.keyCode==KeyCode.Escape){SetShopOpen(false);Event.current.Use();}
    }

    private void DrawInventoryPlacement(float s)
    {
        GUI.color=new Color(0f,0f,0f,.72f);GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);GUI.color=Color.white;
        float w=Screen.width,h=Screen.height,panelW=Mathf.Min(w*.78f,940*s),panelH=360*s;
        Rect panel=new Rect((w-panelW)*.5f,(h-panelH)*.5f,panelW,panelH);
        GUI.color=new Color(.018f,.06f,.04f,.98f);GUI.DrawTexture(panel,Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(panel.x+18*s,panel.y+12*s,panel.width-36*s,48*s),"Инвентарь · поместите предмет",panelTitle);
        if(placementItemIndex>=0)
        {
            GUI.DrawTexture(new Rect(panel.center.x-28*s,panel.y+66*s,56*s,56*s),shopItemIcons[placementItemIndex],ScaleMode.ScaleToFit,true);
            GUI.Label(new Rect(panel.center.x+34*s,panel.y+66*s,220*s,56*s),ShopItemNames[placementItemIndex],small);
        }
        float gap=14*s,slotSize=Mathf.Min(108*s,(panel.width-gap*7)/6f),rowX=(w-(slotSize*6+gap*5))*.5f,rowY=panel.y+146*s;
        for(int i=0;i<6;i++)
        {
            Rect slot=new Rect(rowX+i*(slotSize+gap),rowY,slotSize,slotSize);
            int item=GetInventoryItem(mySlot,i);
            GUI.color=item<0?new Color(.12f,.25f,.16f,1f):new Color(.07f,.13f,.09f,1f);GUI.DrawTexture(slot,Texture2D.whiteTexture);GUI.color=Color.white;
            if(item>=0)
            {
                GUI.DrawTexture(new Rect(slot.x+10*s,slot.y+8*s,slot.width-20*s,slot.height-30*s),GetInventoryIcon(mySlot,i),ScaleMode.ScaleToFit,true);
                GUI.Label(new Rect(slot.x+3*s,slot.yMax-26*s,slot.width-6*s,22*s),ShopItemNames[item],new GUIStyle(small){fontSize=Mathf.RoundToInt(11*s),wordWrap=true});
            }
            else if(GUI.Button(slot,"Слот "+(i+1),button))
            {
                if(isHost)PlacePendingItem(mySlot,i);
                else SendToHost("PLACE_ITEM|"+i);
            }
        }
        GUI.Label(new Rect(panel.x+14*s,panel.yMax-42*s,panel.width-28*s,30*s),"Предметы занимают 6 слотов. Выбери свободный слот.",small);
    }

    private void RequestItemPurchase(int itemIndex)
    {
        if(itemIndex<0||itemIndex>=ShopItemNames.Length||mySlot<0||mySlot>=5)return;
        if(isHost)PurchaseItem(mySlot,itemIndex);
        else {shopMessage="Запрос покупки отправлен";SendToHost("BUY_ITEM|"+itemIndex);}
    }

    private void PurchaseItem(int slot,int itemIndex)
    {
        EnsureStateArrays();
        if(slot<0||slot>=5||itemIndex<0||itemIndex>=ShopItemNames.Length)return;
        if(lobby.pendingItem[slot]>=0){SetShopNotice(slot,"Сначала размести купленный предмет");return;}
        if(FindOwnedItemSlot(slot,itemIndex)>=0){SetShopNotice(slot,"Предмет уже есть — его можно улучшить");return;}
        if(CountInventoryItems(slot)>=6){SetShopNotice(slot,"Инвентарь заполнен");return;}
        int price=ShopItemPrices[itemIndex];
        if(lobby.sharedGold<price){SetShopNotice(slot,"В общей казне недостаточно золота");return;}
        lobby.sharedGold-=price;
        lobby.pendingItem[slot]=itemIndex;
        lobby.shopNoticeSlot=slot;lobby.shopNotice="Куплено: "+ShopItemNames[itemIndex]+". Выбери слот.";
        if(slot==mySlot){shopMessage=lobby.shopNotice;SetShopOpen(false);SetInventoryPlacementOpen(true,itemIndex);}
        BroadcastState();
    }

    private void RequestItemUpgrade(int itemIndex)
    {
        if(itemIndex<0||itemIndex>=ShopItemNames.Length||mySlot<0||mySlot>=5)return;
        if(isHost)UpgradeItem(mySlot,itemIndex);
        else {shopMessage="Запрос улучшения отправлен";SendToHost("UPGRADE_ITEM|"+itemIndex);}
    }

    private void UpgradeItem(int slot,int itemIndex)
    {
        EnsureStateArrays();
        if(slot<0||slot>=5||itemIndex<0||itemIndex>=ShopItemNames.Length)return;
        int inventorySlot=FindOwnedItemSlot(slot,itemIndex);
        if(inventorySlot<0){SetShopNotice(slot,"Сначала купи этот предмет");return;}
        if(IsInventoryItemUpgraded(slot,inventorySlot)){SetShopNotice(slot,"Предмет уже улучшен");return;}
        int price=ShopItemPrices[itemIndex]*3;
        if(lobby.sharedGold<price){SetShopNotice(slot,"Для улучшения нужно "+price+" золота");return;}
        float oldHp=lobby.health[slot],oldMana=lobby.mana[slot];
        lobby.sharedGold-=price;
        lobby.inventoryUpgraded[slot*6+inventorySlot]=true;
        lobby.health[slot]=ClampHealthAfterStatChange(slot,oldHp+ShopItemStats[itemIndex,0]*4f);
        lobby.mana[slot]=Mathf.Clamp(oldMana+ShopItemStats[itemIndex,1]*4f,0f,SlotBaseStat(slot,1));
        lobby.shopNoticeSlot=slot;lobby.shopNotice=ShopItemNames[itemIndex]+" улучшен: характеристики ×5";
        if(slot==mySlot){currentHealth=lobby.health[slot];currentMana=lobby.mana[slot];shopMessage=lobby.shopNotice;}
        BroadcastState();
    }

    private void SetShopNotice(int slot,string message)
    {
        lobby.shopNoticeSlot=slot;lobby.shopNotice=message;
        if(slot==mySlot)shopMessage=message;
        BroadcastState();
    }

    private float ClampHealthAfterStatChange(int slot,float value)
    {
        if(slot<0||slot>=5||lobby.dead[slot])return 0f;
        return Mathf.Clamp(value,1f,Mathf.Max(1f,SlotBaseStat(slot,0)));
    }

    private int GetInventoryItem(int slot,int inventorySlot)
    {
        if(slot<0||slot>=5||inventorySlot<0||inventorySlot>=6||lobby.inventoryItems==null||lobby.inventoryItems.Length!=30)return -1;
        return lobby.inventoryItems[slot*6+inventorySlot];
    }

    private bool IsInventoryItemUpgraded(int slot,int inventorySlot)
    {
        int index=slot*6+inventorySlot;
        return slot>=0&&slot<5&&inventorySlot>=0&&inventorySlot<6&&lobby.inventoryUpgraded!=null&&lobby.inventoryUpgraded.Length==30&&lobby.inventoryUpgraded[index];
    }

    private Texture2D GetInventoryIcon(int slot,int inventorySlot)
    {
        int item=GetInventoryItem(slot,inventorySlot);
        if(item<0||item>=shopItemIcons.Length)return Texture2D.whiteTexture;
        return GetShopItemIcon(item,true);
    }

    private Texture2D GetShopItemIcon(int item,bool upgraded)
    {
        if(item<0||item>=shopItemIcons.Length)return Texture2D.whiteTexture;
        Texture2D icon=upgraded?upgradedShopItemIcons[item]:shopItemIcons[item];
        return icon!=null?icon:shopItemIcons[item];
    }

    private int FindOwnedItemSlot(int slot,int item)
    {
        for(int i=0;i<6;i++)if(GetInventoryItem(slot,i)==item)return i;
        return -1;
    }

    private int CountInventoryItems(int slot)
    {
        int count=0;
        for(int i=0;i<6;i++)if(GetInventoryItem(slot,i)>=0)count++;
        return count;
    }

    private void SetInventoryPlacementOpen(bool open,int itemIndex=-1)
    {
        inventoryPlacementOpen=open;
        placementItemIndex=open?itemIndex:-1;
        Cursor.lockState=open?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=open;
    }

    private void PlacePendingItem(int slot,int destination)
    {
        EnsureStateArrays();
        if(slot<0||slot>=5||destination<0||destination>=6||lobby.pendingItem[slot]<0||GetInventoryItem(slot,destination)>=0)return;
        int item=lobby.pendingItem[slot];
        if(item>=ShopItemNames.Length)return;
        float oldHp=lobby.health[slot],oldMana=lobby.mana[slot];
        lobby.inventoryItems[slot*6+destination]=item;
        lobby.pendingItem[slot]=-1;
        lobby.health[slot]=ClampHealthAfterStatChange(slot,oldHp+ShopItemStats[item,0]);
        lobby.mana[slot]=Mathf.Clamp(oldMana+ShopItemStats[item,1],0f,SlotBaseStat(slot,1));
        lobby.shopNoticeSlot=slot;lobby.shopNotice="Предмет помещён в слот "+(destination+1);
        if(slot==mySlot){currentHealth=lobby.health[slot];currentMana=lobby.mana[slot];SetInventoryPlacementOpen(false);}
        BroadcastState();
    }

    private void SetConsoleOpen(bool open)
    {
        consoleOpen=open;
        if(open){consoleFocusRequested=true;consoleInput="";consoleMessage="";}
        Cursor.lockState=open||statsVisible?CursorLockMode.None:CursorLockMode.Locked;
        Cursor.visible=open||statsVisible;
    }

    private void DrawDeveloperConsole(float s)
    {
        float width=Mathf.Min(Screen.width*.78f,900*s),x=(Screen.width-width)*.5f,y=Screen.height*.12f;
        GUI.color=new Color(.01f,.025f,.02f,.96f);GUI.DrawTexture(new Rect(x,y,width,132*s),Texture2D.whiteTexture);GUI.color=Color.white;
        GUI.Label(new Rect(x+16*s,y+8*s,width-32*s,32*s),"Консоль",small);
        GUI.SetNextControlName("FetterDeveloperConsoleInput");
        consoleInput=GUI.TextField(new Rect(x+16*s,y+44*s,width-32*s,42*s),consoleInput,120,button);
        if(consoleFocusRequested){GUI.FocusControl("FetterDeveloperConsoleInput");consoleFocusRequested=false;}
        if(!string.IsNullOrEmpty(consoleMessage))GUI.Label(new Rect(x+16*s,y+91*s,width-32*s,30*s),consoleMessage,small);
    }

    private void SubmitConsoleCommand()
    {
        string command=(consoleInput??"").Trim().ToLowerInvariant();
        consoleInput="";
        if(command.Length==0)return;
        if(isHost)ExecuteConsoleCommand(mySlot,command);
        else {consoleMessage="Команда отправлена хосту";SendToHost("COMMAND|"+command);}
    }

    private void ExecuteConsoleCommand(int slot,string command)
    {
        if(!isHost||slot<0||slot>=5)return;
        if(command=="getmoney")
        {
            lobby.sharedGold+=1000;
            SetConsoleNotice(slot,"Казна получила 1000 золота");
            BroadcastState();
            return;
        }
        if(command=="completegrind")
        {
            lobby.questSpiderKills=15;lobby.questGoblinKills=20;lobby.questSlimeKilled=true;lobby.questStage=3;
            UpdateCultistQuestText();
            BeginCultistArena(slot);
            SetConsoleNotice(slot,"Задания завершены — начинается бой с культистом");
            BroadcastState();
            return;
        }
        if(command=="spawngoblin"||command=="spawnspider")
        {
            bool goblinGroup=command=="spawngoblin";
            bool success=SpawnCommandMob(slot,goblinGroup);
            SetConsoleNotice(slot,success?(goblinGroup?"Гоблин появился перед тобой":"Паук появился перед тобой"):(goblinGroup?"Зона гоблинов заполнена":"Зона пауков заполнена"));
            BroadcastState();
            return;
        }
        if(command=="spawnslime")
        {
            if(!gamePlayers.TryGetValue(slot,out Transform player)||player==null){SetConsoleNotice(slot,"Игрок не найден");BroadcastState();return;}
            Vector3 position=CommandSpawnPosition(player);
            if(slime!=null&&slime.root!=null&&slime.dying){Destroy(slime.root.gameObject);slime=null;}
            lobby.slimeSpawned=true;lobby.slimeHealth=1000f;lobby.slimeRespawnRemaining=0f;
            lobby.slimeX=position.x;lobby.slimeZ=position.z;lobby.slimeYaw=player.eulerAngles.y;
            lobby.slimeWarningRemaining=0f;lobby.slimeStrikeRemaining=0f;lobby.slimeAttackCooldownRemaining=0f;
            lobby.slimeCommandSpawned=true;slimeRewardGranted=false;
            SyncSlime();SetConsoleNotice(slot,"Слайм появился перед тобой");BroadcastState();return;
        }
        SetConsoleNotice(slot,"Неизвестная команда");
        BroadcastState();
    }

    private bool SpawnCommandMob(int slot,bool goblinGroup)
    {
        EnsureStateArrays();
        if(!gamePlayers.TryGetValue(slot,out Transform player)||player==null)return false;
        if(CountSpawnerUnits(goblinGroup)>=10)return false;
        MobUnitState[] units=goblinGroup?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        int index=-1;
        for(int i=0;i<units.Length;i++)if(!units[i].active){index=i;break;}
        if(index<0)return false;
        Vector3 position=CommandSpawnPosition(player);
        MobUnitState unit=units[index];
        unit.active=true;unit.dying=false;unit.commandSpawned=true;
        unit.x=position.x;unit.z=position.z;unit.yaw=player.eulerAngles.y;
        unit.health=goblinGroup?150f:50f;unit.deathRemaining=0f;unit.reward=0;unit.rewardRemaining=0f;unit.rewardY=-.5f;
        if(goblinGroup)goblinWaveAttackTimes[index]=Time.time;else spiderWaveAttackTimes[index]=Time.time;
        SyncWaveMobs();
        return true;
    }

    private static Vector3 CommandSpawnPosition(Transform player)
    {
        Vector3 forward=player.forward;forward.y=0f;
        if(forward.sqrMagnitude<.001f)forward=Vector3.forward;
        return player.position+forward.normalized*3.5f;
    }

    private void SetConsoleNotice(int slot,string message)
    {
        lobby.consoleNoticeSlot=slot;lobby.consoleNotice=message;
        if(slot==mySlot)consoleMessage=message;
    }

    private void DrawSharedGold(float s)
    {
        Rect panel = new Rect(20*s, 18*s, 190*s, 52*s);
        GUI.color = new Color(.015f,.055f,.035f,.94f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (coinIcon != null) GUI.DrawTexture(new Rect(panel.x+8*s,panel.y+7*s,38*s,38*s),coinIcon,ScaleMode.ScaleToFit,true);
        GUI.Label(new Rect(panel.x+54*s,panel.y+3*s,panel.width-60*s,panel.height-6*s),lobby.sharedGold.ToString(),panelTitle);
    }

    private void DrawSpiderGoldPopup(float s)
    {
        DrawMobGoldPopup(lobby.spiderRewardAmount,lobby.spiderRewardRemaining,
            new Vector3(lobby.spiderRewardX,lobby.spiderRewardY,lobby.spiderRewardZ),s);
    }

    private void DrawGoblinGoldPopup(float s)
    {
        DrawMobGoldPopup(lobby.goblinRewardAmount,lobby.goblinRewardRemaining,
            new Vector3(lobby.goblinRewardX,lobby.goblinRewardY,lobby.goblinRewardZ),s);
    }

    private void DrawSlimeGoldPopup(float s)
    {
        DrawMobGoldPopup(lobby.slimeRewardAmount,lobby.slimeRewardRemaining,
            new Vector3(lobby.slimeRewardX,lobby.slimeRewardY,lobby.slimeRewardZ),s);
    }

    private void DrawDeathOverlay(float s)
    {
        if(mySlot<0||mySlot>=5||lobby.dead==null||lobby.dead.Length!=5||!lobby.dead[mySlot])return;
        float remaining=lobby.teamWipeActive?lobby.teamWipeRemaining:lobby.respawnRemaining[mySlot];
        GUI.color=new Color(.40f,.42f,.45f,.58f);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
        GUI.color=Color.white;
        string titleText=lobby.teamWipeActive?"ВСЯ КОМАНДА ПОГИБЛА":"ВЫ ПОГИБЛИ";
        GUI.Label(new Rect(Screen.width*.2f,Screen.height*.37f,Screen.width*.6f,64*s),titleText,panelTitle);
        GUI.Label(new Rect(Screen.width*.2f,Screen.height*.47f,Screen.width*.6f,52*s),
            "Возрождение через " + Mathf.CeilToInt(Mathf.Max(0f,remaining)) + " сек.",panelTitle);
    }

    private void DrawMobGoldPopup(int amount,float remaining,Vector3 position,float s)
    {
        if (amount <= 0 || remaining <= 0f || Camera.main == null) return;
        float age = 2.2f - remaining;
        float floatOffset = Mathf.Sin(age*3.2f)*.12f + age*.22f;
        Vector3 world = position + Vector3.up*(1.8f+floatOffset);
        Vector3 screen = Camera.main.WorldToScreenPoint(world);
        if (screen.z <= 0f) return;
        float alpha = Mathf.Clamp01(remaining/.55f);
        GUI.color = new Color(1f,.84f,.12f,alpha);
        GUIStyle rewardStyle = new GUIStyle(panelTitle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(32*s) };
        GUI.Label(new Rect(screen.x-72*s,Screen.height-screen.y-24*s,144*s,48*s),"+"+amount,rewardStyle);
        GUI.color = Color.white;
    }

    private void DrawShieldTargetNumbers(float s)
    {
        int number=1;
        for(int slot=0;slot<5;slot++)
        {
            if(!gamePlayers.TryGetValue(slot,out Transform player))continue;
            int shown=slot==mySlot?0:number++;
            Vector3 screen=Camera.main.WorldToScreenPoint(player.position+Vector3.up*3.8f);
            if(screen.z>0) GUI.Label(new Rect(screen.x-24*s,Screen.height-screen.y-18*s,48*s,36*s),shown.ToString(),panelTitle);
        }
        GUI.Label(new Rect(Screen.width*.35f,Screen.height*.16f,Screen.width*.3f,40*s),"Выбери цель: 0 — себя, 1–4 — союзник",small);
    }

    private void DrawDogHealthBars(float s)
    {
        Camera camera=Camera.main;
        if(camera==null)return;
        foreach(KeyValuePair<int,GameObject> pair in companionDogs)
        {
            if(pair.Value==null)continue;
            Vector3 screen=camera.WorldToScreenPoint(pair.Value.transform.position+Vector3.up*1.25f);
            if(screen.z<=0)continue;
            Rect bar=new Rect(screen.x-36*s,Screen.height-screen.y,72*s,8*s);
            GUI.color=new Color(.05f,.05f,.05f,.9f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
            float hp=dogCurrentHealth.TryGetValue(pair.Key,out float current)?current:100f;
            float maxHp=dogMaximumHealth.TryGetValue(pair.Key,out float maximum)?maximum:100f;
            GUI.color=new Color(.34f,.78f,.36f);GUI.DrawTexture(new Rect(bar.x+1*s,bar.y+1*s,(bar.width-2*s)*Mathf.Clamp01(hp/Mathf.Max(1f,maxHp)),bar.height-2*s),Texture2D.whiteTexture);GUI.color=Color.white;
        }
    }

    private void DrawSpiderHealthBar(float s)
    {
        if (spider == null || spider.root == null || lobby.spiderHealth <= 0f) return;
        Camera camera = Camera.main;
        if (camera == null) return;
        Vector3 screen = camera.WorldToScreenPoint(spider.root.position + Vector3.up * 1.65f);
        if (screen.z <= 0f) return;
        Rect bar = new Rect(screen.x - 42*s, Screen.height - screen.y, 84*s, 9*s);
        GUI.color = new Color(.035f,.035f,.035f,.92f);
        GUI.DrawTexture(bar, Texture2D.whiteTexture);
        GUI.color = new Color(.78f,.16f,.18f);
        GUI.DrawTexture(new Rect(bar.x + 1*s, bar.y + 1*s, (bar.width - 2*s)*Mathf.Clamp01(lobby.spiderHealth/50f), bar.height - 2*s), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void DrawGoblinHealthBar(float s)
    {
        if(goblin==null||goblin.root==null||lobby.goblinHealth<=0f)return;
        Camera camera=Camera.main;
        if(camera==null)return;
        Vector3 screen=camera.WorldToScreenPoint(goblin.root.position+Vector3.up*2.35f);
        if(screen.z<=0f)return;
        Rect bar=new Rect(screen.x-48*s,Screen.height-screen.y,96*s,9*s);
        GUI.color=new Color(.035f,.035f,.035f,.92f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
        GUI.color=new Color(.78f,.16f,.18f);
        GUI.DrawTexture(new Rect(bar.x+1*s,bar.y+1*s,(bar.width-2*s)*Mathf.Clamp01(lobby.goblinHealth/150f),bar.height-2*s),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    private void DrawSlimeHealthBar(float s)
    {
        if(slime==null||slime.root==null||lobby.slimeHealth<=0f)return;
        Camera camera=Camera.main;
        if(camera==null)return;
        Vector3 screen=camera.WorldToScreenPoint(slime.root.position+Vector3.up*7.35f);
        if(screen.z<=0f)return;
        Rect bar=new Rect(screen.x-72*s,Screen.height-screen.y,144*s,13*s);
        GUI.color=new Color(.025f,.035f,.025f,.95f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
        GUI.color=new Color(.88f,.12f,.16f);
        GUI.DrawTexture(new Rect(bar.x+2*s,bar.y+2*s,(bar.width-4*s)*Mathf.Clamp01(lobby.slimeHealth/1000f),bar.height-4*s),Texture2D.whiteTexture);
        GUI.color=Color.white;
    }

    private void DrawWaveEnemyHealthBars(float s)
    {
        Camera camera=Camera.main;
        if(camera==null)return;
        DrawWaveEnemyHealthBarsForGroup(false,camera,s);
        DrawWaveEnemyHealthBarsForGroup(true,camera,s);
    }

    private void DrawWaveEnemyHealthBarsForGroup(bool goblinGroup,Camera camera,float s)
    {
        MobUnitState[] units=goblinGroup?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        SpiderMotion[] visuals=goblinGroup?goblinWaveVisuals:spiderWaveVisuals;
        float maxHealth=goblinGroup?150f:50f;
        for(int i=0;i<units.Length;i++)
        {
            if(!units[i].active||units[i].health<=0f||visuals[i]==null||visuals[i].root==null)continue;
            Vector3 screen=camera.WorldToScreenPoint(visuals[i].root.position+Vector3.up*(goblinGroup?2.35f:1.65f));
            if(screen.z<=0f)continue;
            Rect bar=new Rect(screen.x-39*s,Screen.height-screen.y,78*s,8*s);
            GUI.color=new Color(.025f,.025f,.025f,.9f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
            GUI.color=new Color(.79f,.15f,.17f);
            GUI.DrawTexture(new Rect(bar.x+s,bar.y+s,(bar.width-2*s)*Mathf.Clamp01(units[i].health/maxHealth),bar.height-2*s),Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
    }

    private void DrawWaveRewardPopups(float s)
    {
        DrawWaveRewardPopupsForGroup(lobby.spiderWaveUnits,s);
        DrawWaveRewardPopupsForGroup(lobby.goblinWaveUnits,s);
    }

    private void DrawWaveRewardPopupsForGroup(MobUnitState[] units,float s)
    {
        if(units==null)return;
        for(int i=0;i<units.Length;i++)
            if(units[i]!=null&&units[i].reward>0&&units[i].rewardRemaining>0f)
                DrawMobGoldPopup(units[i].reward,units[i].rewardRemaining,new Vector3(units[i].x,units[i].rewardY,units[i].z),s);
    }

    private void CreateSpiderVisual()
    {
        if (spider != null && spider.root != null) return;
        spider=BuildSpiderVisual("Enemy · Cube Spider",new Vector3(lobby.spiderX,-.5f,lobby.spiderZ),lobby.spiderYaw);
    }

    private SpiderMotion BuildSpiderVisual(string objectName,Vector3 position,float yaw)
    {
        GameObject rootObject = new GameObject(objectName);
        rootObject.transform.SetParent(gameRoot, true);
        rootObject.transform.position = position;
        rootObject.transform.rotation = Quaternion.Euler(0f,yaw,0f);
        Color body = new Color(.20f,.22f,.24f), legColor = new Color(.13f,.15f,.17f), eye = new Color(.88f,.18f,.12f);
        AddCubePart(rootObject.transform, "Abdomen", new Vector3(0, .92f, -.28f), new Vector3(.9f,.62f,.95f), body);
        AddCubePart(rootObject.transform, "Head", new Vector3(0, .95f, .48f), new Vector3(.62f,.52f,.55f), body);
        AddCubePart(rootObject.transform, "Eye L", new Vector3(-.17f,1.08f,.77f), new Vector3(.11f,.12f,.07f), eye);
        AddCubePart(rootObject.transform, "Eye R", new Vector3(.17f,1.08f,.77f), new Vector3(.11f,.12f,.07f), eye);
        Transform[] legs = new Transform[8];
        Quaternion[] baseRotations = new Quaternion[8];
        for (int i = 0; i < 8; i++)
        {
            int side = i < 4 ? -1 : 1;
            int row = i % 4;
            float z = .44f - row * .38f;
            GameObject pivotObject = new GameObject("Leg pivot " + (i + 1));
            Transform pivot = pivotObject.transform;
            pivot.SetParent(rootObject.transform, false);
            pivot.localPosition = new Vector3(side * .27f, .78f, z);
            Transform upper = AddCubePart(pivot, "Angular leg", new Vector3(side*.27f,-.04f, row < 2 ? .18f : -.18f), new Vector3(.58f,.13f,.15f), legColor);
            upper.localRotation = Quaternion.Euler(0, 0, side * (row < 2 ? -13f : 13f));
            legs[i] = pivot;
            baseRotations[i] = pivot.localRotation;
        }
        return new SpiderMotion { root = rootObject.transform, legs = legs, baseRotations = baseRotations, basePosition = rootObject.transform.position };
    }

    private void CreateGoblinVisual()
    {
        if (goblin != null && goblin.root != null) return;
        goblin=BuildGoblinVisual("Enemy · Cube Goblin",new Vector3(lobby.goblinX,-.5f,lobby.goblinZ),lobby.goblinYaw);
    }

    private SpiderMotion BuildGoblinVisual(string objectName,Vector3 position,float yaw)
    {
        GameObject rootObject = new GameObject(objectName);
        rootObject.transform.SetParent(gameRoot,true);
        rootObject.transform.position=position;
        rootObject.transform.rotation=Quaternion.Euler(0f,yaw,0f);
        Color skin = new Color(.22f,.62f,.22f), darkSkin = new Color(.12f,.40f,.16f);
        Color cloth = new Color(.22f,.30f,.16f), eye = new Color(1f,.72f,.08f);
        AddCubePart(rootObject.transform,"Goblin body",new Vector3(0,1.08f,0),new Vector3(.72f,.9f,.42f),cloth);
        AddCubePart(rootObject.transform,"Goblin head",new Vector3(0,1.92f,.02f),new Vector3(.78f,.7f,.62f),skin);
        AddCubePart(rootObject.transform,"Goblin ear L",new Vector3(-.55f,2.02f,.02f),new Vector3(.42f,.19f,.22f),darkSkin);
        AddCubePart(rootObject.transform,"Goblin ear R",new Vector3(.55f,2.02f,.02f),new Vector3(.42f,.19f,.22f),darkSkin);
        AddCubePart(rootObject.transform,"Goblin eye L",new Vector3(-.18f,2.02f,.34f),new Vector3(.12f,.12f,.07f),eye);
        AddCubePart(rootObject.transform,"Goblin eye R",new Vector3(.18f,2.02f,.34f),new Vector3(.12f,.12f,.07f),eye);
        AddCubePart(rootObject.transform,"Goblin mouth",new Vector3(0,1.78f,.34f),new Vector3(.27f,.08f,.06f),darkSkin);
        Transform[] limbs = new Transform[4];
        Quaternion[] rotations = new Quaternion[4];
        for(int i=0;i<4;i++)
        {
            bool arm=i<2;
            int side=(i%2==0)?-1:1;
            Transform pivot=new GameObject(arm?"Goblin arm pivot":"Goblin leg pivot").transform;
            pivot.SetParent(rootObject.transform,false);
            pivot.localPosition=arm?new Vector3(side*.43f,1.38f,0):new Vector3(side*.2f,.64f,0);
            AddCubePart(pivot,arm?"Goblin arm":"Goblin leg",new Vector3(0,arm?-.28f:-.28f,0),arm?new Vector3(.22f,.62f,.24f):new Vector3(.26f,.58f,.28f),arm?skin:darkSkin);
            limbs[i]=pivot;
            rotations[i]=pivot.localRotation;
        }
        AddCubePart(rootObject.transform,"Goblin foot L",new Vector3(-.22f,-.1f,.12f),new Vector3(.34f,.18f,.48f),darkSkin);
        AddCubePart(rootObject.transform,"Goblin foot R",new Vector3(.22f,-.1f,.12f),new Vector3(.34f,.18f,.48f),darkSkin);
        return new SpiderMotion{root=rootObject.transform,legs=limbs,baseRotations=rotations,basePosition=rootObject.transform.position};
    }

    private void CreateSlimeVisual()
    {
        if(slime!=null&&slime.root!=null)return;
        GameObject rootObject=new GameObject("Mini boss · Giant Slime");
        rootObject.transform.SetParent(gameRoot,true);
        rootObject.transform.position=new Vector3(lobby.slimeX,-.5f,lobby.slimeZ);
        rootObject.transform.rotation=Quaternion.Euler(0f,lobby.slimeYaw,0f);
        rootObject.transform.localScale=Vector3.one*2f;
        Color green=new Color(.20f,.83f,.27f), darkGreen=new Color(.07f,.36f,.10f), eye=new Color(.015f,.08f,.025f);
        AddCubePart(rootObject.transform,"Slime body",new Vector3(0,1.8f,0),new Vector3(1.8f,3.25f,1.8f),green);
        AddCubePart(rootObject.transform,"Slime inner core",new Vector3(0,1.8f,.92f),new Vector3(1.12f,1.8f,.08f),new Color(.31f,.96f,.32f));
        AddCubePart(rootObject.transform,"Slime eye L",new Vector3(-.44f,2.1f,.96f),new Vector3(.20f,.24f,.1f),eye);
        AddCubePart(rootObject.transform,"Slime eye R",new Vector3(.44f,2.1f,.96f),new Vector3(.20f,.24f,.1f),eye);
        AddCubePart(rootObject.transform,"Slime mouth",new Vector3(0,1.72f,.98f),new Vector3(.50f,.12f,.1f),darkGreen);
        slime=new SpiderMotion{root=rootObject.transform,legs=new Transform[0],baseRotations=new Quaternion[0],basePosition=rootObject.transform.position};
    }

    private Transform AddCubePart(Transform parent, string partName, Vector3 position, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        part.GetComponent<Renderer>().sharedMaterial = CombatMaterial(color);
        return part.transform;
    }

    private void SyncSpider()
    {
        if (!gameplayBuilt || !lobby.spiderSpawned) return;
        if (lobby.spiderHealth <= 0f)
        {
            BeginSpiderDeath();
            return;
        }
        CreateSpiderVisual();
        if (spider == null || spider.root == null) return;
        if (isHost) spider.root.position = new Vector3(lobby.spiderX, -.5f, lobby.spiderZ);
        spider.root.rotation = Quaternion.Euler(0f, lobby.spiderYaw, 0f);
    }

    private void SyncGoblin()
    {
        if (!gameplayBuilt || !lobby.goblinSpawned) return;
        if (lobby.goblinHealth <= 0f) { BeginGoblinDeath(); return; }
        CreateGoblinVisual();
        if (goblin == null || goblin.root == null) return;
        if (isHost) goblin.root.position = new Vector3(lobby.goblinX,-.5f,lobby.goblinZ);
        goblin.root.rotation = Quaternion.Euler(0f,lobby.goblinYaw,0f);
    }

    private void SyncSlime()
    {
        if(!gameplayBuilt||!lobby.slimeSpawned)return;
        if(lobby.slimeHealth<=0f){BeginSlimeDeath();return;}
        if(slime!=null&&slime.root!=null&&slime.dying){Destroy(slime.root.gameObject);slime=null;}
        CreateSlimeVisual();
        if(slime==null||slime.root==null)return;
        if(isHost)slime.root.position=new Vector3(lobby.slimeX,-.5f,lobby.slimeZ);
        slime.root.rotation=Quaternion.Euler(0f,lobby.slimeYaw,0f);
    }

    private void SyncWaveMobs()
    {
        SyncWaveMobGroup(false);
        SyncWaveMobGroup(true);
    }

    private void SyncWaveMobGroup(bool goblinGroup)
    {
        MobUnitState[] units=goblinGroup?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        SpiderMotion[] visuals=goblinGroup?goblinWaveVisuals:spiderWaveVisuals;
        for(int i=0;i<units.Length;i++)
        {
            MobUnitState unit=units[i];
            SpiderMotion visual=visuals[i];
            if(!unit.active)
            {
                if(visual!=null&&visual.root!=null)Destroy(visual.root.gameObject);
                visuals[i]=null;
                continue;
            }
            if(visual==null||visual.root==null)
            {
                Vector3 position=new Vector3(unit.x,-.5f,unit.z);
                visuals[i]=goblinGroup?BuildGoblinVisual("Wave goblin",position,unit.yaw):BuildSpiderVisual("Wave spider",position,unit.yaw);
                visual=visuals[i];
            }
            if(unit.dying)
            {
                if(!visual.dying)
                {
                    visual.dying=true;
                    visual.deathStartedAt=Time.time-(4f-unit.deathRemaining);
                }
            }
            else if(isHost)
            {
                visual.root.position=new Vector3(unit.x,-.5f,unit.z);
                visual.root.rotation=Quaternion.Euler(0f,unit.yaw,0f);
            }
        }
    }

    private void AnimateSpider()
    {
        if (spider == null || spider.root == null) return;
        if (spider.dying)
        {
            spider.root.position += Vector3.down * .65f * Time.deltaTime;
            if (Time.time - spider.deathStartedAt >= 6f || spider.root.position.y <= -5f)
            {
                Destroy(spider.root.gameObject);
                spider = null;
                spiderCorpseRemoved = true;
            }
            return;
        }
        if (lobby.spiderHealth <= 0f) { BeginSpiderDeath(); return; }
        if (!isHost)
        {
            Vector3 target = new Vector3(lobby.spiderX, -.5f, lobby.spiderZ);
            spider.root.position = Vector3.Lerp(spider.root.position, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
            spider.root.rotation = Quaternion.Slerp(spider.root.rotation, Quaternion.Euler(0f,lobby.spiderYaw,0f), 1f - Mathf.Exp(-12f * Time.deltaTime));
        }
        float phase = Time.time * 9f;
        bool moving = isHost && SpiderHasNearbyTarget();
        float bob = moving ? Mathf.Abs(Mathf.Sin(phase * 2f)) * .045f : Mathf.Sin(phase) * .012f;
        spider.root.position = new Vector3(spider.root.position.x, -.5f + bob, spider.root.position.z);
        for (int i = 0; i < spider.legs.Length; i++)
        {
            if (spider.legs[i] == null) continue;
            float swing = moving ? Mathf.Sin(phase + (i % 4) * Mathf.PI * .5f + (i < 4 ? 0f : Mathf.PI)) * 27f : Mathf.Sin(phase*.35f + i) * 2f;
            spider.legs[i].localRotation = spider.baseRotations[i] * Quaternion.Euler(0f, swing, 0f);
        }
    }

    private void AnimateGoblin()
    {
        if(goblin==null||goblin.root==null)return;
        if(goblin.dying)
        {
            goblin.root.position+=Vector3.down*1.15f*Time.deltaTime;
            if(Time.time-goblin.deathStartedAt>=4f||goblin.root.position.y<=-5f)
            {Destroy(goblin.root.gameObject);goblin=null;goblinCorpseRemoved=true;}
            return;
        }
        if(lobby.goblinHealth<=0f){BeginGoblinDeath();return;}
        if(!isHost)
        {
            Vector3 target=new Vector3(lobby.goblinX,-.5f,lobby.goblinZ);
            goblin.root.position=Vector3.Lerp(goblin.root.position,target,1f-Mathf.Exp(-12f*Time.deltaTime));
            goblin.root.rotation=Quaternion.Slerp(goblin.root.rotation,Quaternion.Euler(0f,lobby.goblinYaw,0f),1f-Mathf.Exp(-12f*Time.deltaTime));
        }
        bool moving=isHost&&GoblinHasNearbyTarget();
        float phase=Time.time*8f;
        goblin.root.position=new Vector3(goblin.root.position.x,-.5f+(moving?Mathf.Abs(Mathf.Sin(phase*2f))*.035f:0f),goblin.root.position.z);
        for(int i=0;i<goblin.legs.Length;i++)
        {
            if(goblin.legs[i]==null)continue;
            float swing=moving?Mathf.Sin(phase+(i%2)*Mathf.PI)*24f:Mathf.Sin(phase*.4f+i)*2f;
            goblin.legs[i].localRotation=goblin.baseRotations[i]*Quaternion.Euler(swing,0f,0f);
        }
    }

    private void AnimateSlime()
    {
        if(slime==null||slime.root==null)return;
        if(slime.dying)
        {
            slime.root.position+=Vector3.down*1.15f*Time.deltaTime;
            if(Time.time-slime.deathStartedAt>=4f||slime.root.position.y<=-5f)
            {Destroy(slime.root.gameObject);slime=null;return;}
            return;
        }
        if(lobby.slimeHealth<=0f){BeginSlimeDeath();return;}
        if(!isHost)
        {
            Vector3 target=new Vector3(lobby.slimeX,-.5f,lobby.slimeZ);
            slime.root.position=Vector3.Lerp(slime.root.position,target,1f-Mathf.Exp(-10f*Time.deltaTime));
            slime.root.rotation=Quaternion.Slerp(slime.root.rotation,Quaternion.Euler(0f,lobby.slimeYaw,0f),1f-Mathf.Exp(-10f*Time.deltaTime));
        }
        float bounce=Mathf.Sin(Time.time*2.4f)*.035f;
        float squash=Mathf.Sin(Time.time*2.4f)*.025f;
        slime.root.position=new Vector3(slime.root.position.x,-.5f+bounce,slime.root.position.z);
        slime.root.localScale=new Vector3(2f+squash,2f-squash,2f+squash);
    }

    private void BeginSpiderDeath()
    {
        if (spider == null || spider.root == null || spider.dying || spiderCorpseRemoved) return;
        if (isHost && !spiderRewardGranted)
        {
            spiderRewardGranted = true;
            lobby.spiderRewardAmount = UnityEngine.Random.Range(14,25);
            lobby.sharedGold += lobby.spiderRewardAmount;
            lobby.spiderRewardRemaining = 2.2f;
            lobby.spiderRewardX = spider.root.position.x;
            lobby.spiderRewardY = spider.root.position.y;
            lobby.spiderRewardZ = spider.root.position.z;
            RecordQuestMobKill(false);
        }
        spider.dying = true;
        spider.deathStartedAt = Time.time;
    }

    private void BeginGoblinDeath()
    {
        if(goblin==null||goblin.root==null||goblin.dying||goblinCorpseRemoved)return;
        if(isHost&&!goblinRewardGranted)
        {
            goblinRewardGranted=true;
            lobby.goblinRewardAmount=UnityEngine.Random.Range(30,49);
            lobby.sharedGold+=lobby.goblinRewardAmount;
            lobby.goblinRewardRemaining=2.2f;
            lobby.goblinRewardX=goblin.root.position.x;
            lobby.goblinRewardY=goblin.root.position.y;
            lobby.goblinRewardZ=goblin.root.position.z;
            RecordQuestMobKill(true);
        }
        goblin.dying=true;
        goblin.deathStartedAt=Time.time;
    }

    private void BeginSlimeDeath()
    {
        if(slime==null||slime.root==null||slime.dying)return;
        lobby.slimeWarningRemaining=0f;
        lobby.slimeStrikeRemaining=0f;
        if(lobby.slimeTargetedPlayers!=null)
            for(int i=0;i<lobby.slimeTargetedPlayers.Length;i++)lobby.slimeTargetedPlayers[i]=false;
        if(isHost&&!slimeRewardGranted)
        {
            slimeRewardGranted=true;
            lobby.slimeRewardAmount=1000;
            lobby.sharedGold+=1000;
            lobby.slimeRewardRemaining=2.2f;
            lobby.slimeRespawnRemaining=60f;
            lobby.slimeRewardX=slime.root.position.x;
            lobby.slimeRewardY=slime.root.position.y;
            lobby.slimeRewardZ=slime.root.position.z;
            if(lobby.questStage==2){lobby.questSlimeKilled=true;lobby.questStage=3;}
        }
        slime.dying=true;
        slime.deathStartedAt=Time.time;
        UpdateCultistQuestText();
    }

    private void BeginCultistDeath()
    {
        if(!isHost||lobby.cultistDefeated)return;
        lobby.cultistHealth=0f;lobby.cultistDefeated=true;
        lobby.victoryNovel=true;lobby.novelLine=0;lobby.gameplayStarted=false;lobby.started=true;
        dialogueStartedAt=Time.time;BeginTransition();page=Page.Novel;
        for(int i=0;i<5;i++){lobby.cultistTargetedPlayers[i]=false;}
        UpdateCultistQuestText();UpdateCultistAttackVisuals();
        BroadcastState();
    }

    private bool SpiderHasNearbyTarget()
    {
        if (spider == null || spider.root == null) return false;
        foreach (KeyValuePair<int,Transform> pair in gamePlayers)
            if (pair.Value != null && lobby.health[pair.Key] > 0f && IsInMobZone(pair.Value.position,SpiderSpawnerCenter) && FlatDistance(spider.root.position, pair.Value.position) > 1.4f) return true;
        return false;
    }

    private bool GoblinHasNearbyTarget()
    {
        if(goblin==null||goblin.root==null)return false;
        foreach(KeyValuePair<int,Transform> pair in gamePlayers)
            if(pair.Value!=null&&lobby.health[pair.Key]>0f&&IsInMobZone(pair.Value.position,GoblinSpawnerCenter)&&FlatDistance(goblin.root.position,pair.Value.position)>1.4f)return true;
        foreach(KeyValuePair<int,GameObject> pair in companionDogs)
            if(pair.Value!=null&&lobby.dogHealth[pair.Key]>0f&&IsInMobZone(pair.Value.transform.position,GoblinSpawnerCenter)&&FlatDistance(goblin.root.position,pair.Value.transform.position)>1.4f)return true;
        return false;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private static bool IsInMobZone(Vector3 point,Vector3 center)
    {
        return Mathf.Abs(point.x-center.x)<=17f&&Mathf.Abs(point.z-center.z)<=17f;
    }

    private void TryHitSpider(int slot, Vector3 direction)
    {
        TryHitEnemy(slot,direction,false);
    }

    private void TryHitGoblin(int slot,Vector3 direction)
    {
        TryHitEnemy(slot,direction,true);
    }

    private void TryHitSlime(int slot,Vector3 direction)
    {
        TryHitEnemy(slot,direction,false,true);
    }

    private void TryHitCultist(int slot,Vector3 direction)
    {
        if(!lobby.cultistArenaStarted||lobby.cultistDefeated||lobby.cultistHealth<=0f||cultistTransform==null||!gamePlayers.TryGetValue(slot,out Transform actor)||actor==null)return;
        int character=Array.IndexOf(CharacterNames,lobby.characters[slot]);
        bool ranged=character==0||character==2||character==4;
        if(character==0&&lobby.transformRemaining[slot]>0f)ranged=false;
        Vector3 delta=cultistTransform.position+Vector3.up*1.35f-(actor.position+Vector3.up*1.35f);
        bool hit;
        if(ranged)
        {
            Vector3 aim=direction.normalized;float along=Vector3.Dot(delta,aim);Vector3 nearest=aim*along;
            hit=along>0f&&along<(character==2?154f:22f)&&(delta-nearest).sqrMagnitude<(character==2?8.75f:1.25f)*(character==2?8.75f:1.25f);
        }
        else
        {
            Vector3 flatDelta=new Vector3(delta.x,0f,delta.z),flatDirection=new Vector3(direction.x,0f,direction.z).normalized;
            hit=flatDelta.magnitude<2.8f&&Vector3.Dot(flatDelta.normalized,flatDirection)>.05f;
        }
        if(!hit)return;
        lobby.cultistHealth=Mathf.Max(0f,lobby.cultistHealth-GetSlotEffectiveStat(slot,2));
        if(lobby.cultistHealth<=0f)BeginCultistDeath();
    }

    private void TryHitEnemy(int slot,Vector3 direction,bool isGoblin)
    {
        TryHitEnemy(slot,direction,isGoblin,false);
    }

    private void TryHitEnemy(int slot,Vector3 direction,bool isGoblin,bool isSlime)
    {
        SpiderMotion enemy=isSlime?slime:(isGoblin?goblin:spider);
        float health=isSlime?lobby.slimeHealth:(isGoblin?lobby.goblinHealth:lobby.spiderHealth);
        if(enemy==null||enemy.root==null||health<=0f||!gamePlayers.TryGetValue(slot,out Transform actor))return;
        int character = Array.IndexOf(CharacterNames, lobby.characters[slot]);
        bool ranged = character == 0 || character == 4;
        if (character == 0 && lobby.transformRemaining[slot] > 0f) ranged = false;
        Vector3 delta = enemy.root.position + Vector3.up*.85f - (actor.position + Vector3.up*1.35f);
        bool hit;
        if (ranged)
        {
            Vector3 aim = direction.normalized;
            float along = Vector3.Dot(delta, aim);
            Vector3 nearest = aim * along;
            float shotRange = character == 2 ? 154f : 22f;
            float shotRadius = character == 2 ? 8.75f : 1.25f;
            hit = along > 0f && along < shotRange && (delta-nearest).sqrMagnitude < shotRadius * shotRadius;
        }
        else
        {
            Vector3 flatDelta = new Vector3(delta.x, 0f, delta.z);
            Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z).normalized;
            hit = flatDelta.magnitude < 2.4f && Vector3.Dot(flatDelta.normalized, flatDirection) > .15f;
        }
        if (!hit) return;
        float damage = GetSlotEffectiveStat(slot, 2);
        if(isSlime)
        {
            lobby.slimeHealth=Mathf.Max(0f,lobby.slimeHealth-damage);
            if(lobby.slimeHealth<=0f)BeginSlimeDeath();
        }
        else if(isGoblin)
        {
            lobby.goblinHealth=Mathf.Max(0f,lobby.goblinHealth-damage);
            if(lobby.goblinHealth<=0f)BeginGoblinDeath();
        }
        else
        {
            lobby.spiderHealth=Mathf.Max(0f,lobby.spiderHealth-damage);
            if(lobby.spiderHealth<=0f)BeginSpiderDeath();
        }
    }

    private void TryHitWaveEnemies(int slot,Vector3 direction,bool goblinGroup)
    {
        if(!gamePlayers.TryGetValue(slot,out Transform actor)||actor==null)return;
        MobUnitState[] units=goblinGroup?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        int character=Array.IndexOf(CharacterNames,lobby.characters[slot]);
        bool ranged=character==0||character==2||character==4;
        if(character==0&&lobby.transformRemaining[slot]>0f)ranged=false;
        for(int i=0;i<units.Length;i++)
        {
            MobUnitState unit=units[i];
            if(!unit.active||unit.health<=0f)continue;
            Vector3 delta=new Vector3(unit.x,-.5f,unit.z)+Vector3.up*.85f-(actor.position+Vector3.up*1.35f);
            bool hit;
            if(ranged)
            {
                Vector3 aim=direction.normalized;
                float along=Vector3.Dot(delta,aim);
                Vector3 nearest=aim*along;
                hit=along>0f&&along<22f&&(delta-nearest).sqrMagnitude<1.25f;
            }
            else
            {
                Vector3 flatDelta=new Vector3(delta.x,0f,delta.z);
                Vector3 flatDirection=new Vector3(direction.x,0f,direction.z).normalized;
                hit=flatDelta.magnitude<2.4f&&Vector3.Dot(flatDelta.normalized,flatDirection)>.15f;
            }
            if(!hit)continue;
            unit.health=Mathf.Max(0f,unit.health-GetSlotEffectiveStat(slot,2));
            if(unit.health<=0f)KillWaveMob(unit,goblinGroup);
        }
    }

    private void KillWaveMob(MobUnitState unit,bool goblinGroup)
    {
        if(unit.dying)return;
        unit.health=0f;
        unit.dying=true;
        unit.deathRemaining=4f;
        unit.reward=goblinGroup?UnityEngine.Random.Range(30,49):UnityEngine.Random.Range(14,25);
        unit.rewardRemaining=2.2f;
        unit.rewardY=-.5f;
        lobby.sharedGold+=unit.reward;
        RecordQuestMobKill(goblinGroup);
    }

    private void TriggerBasicAttack()
    {
        if(localPlayer==null || Time.time<attackCooldownUntil)return;
        float speed=Mathf.Max(1f,GetEffectiveStat(3));
        attackCooldownUntil=Time.time+30f/speed;
        Vector3 direction=GetCursorAimDirection(localPlayer.position);
        if(isHost) { RegisterAttack(mySlot,direction); BroadcastState(); }
        else SendToHost("ATTACK|"+direction.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+direction.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"|"+direction.z.ToString("R",System.Globalization.CultureInfo.InvariantCulture));
    }

    private Vector3 GetCursorAimDirection(Vector3 origin)
    {
        Camera camera = Camera.main;
        Mouse cursor = Mouse.current;
        if (camera != null && cursor != null)
            return camera.ScreenPointToRay(cursor.position.ReadValue()).direction.normalized;
        if (camera != null)
            return camera.ScreenPointToRay(new Vector3(Screen.width * .5f, Screen.height * .5f, 0)).direction.normalized;
        return localPlayer != null ? localPlayer.forward : Vector3.forward;
    }

    private void RegisterAttack(int slot,Vector3 direction)
    {
        if(slot<0||slot>=5)return;
        EnsureStateArrays();
        lobby.attackSequence[slot]++;
        lobby.attackDirX[slot]=direction.x;lobby.attackDirY[slot]=direction.y;lobby.attackDirZ[slot]=direction.z;
        lastAttackSequence[slot]=lobby.attackSequence[slot];
        PlayAttackVisual(slot,direction);
        if (isHost)
        {
            TryHitCultist(slot,direction);
            TryHitSpider(slot,direction);TryHitGoblin(slot,direction);TryHitSlime(slot,direction);
            TryHitWaveEnemies(slot,direction,false);TryHitWaveEnemies(slot,direction,true);
        }
    }

    private void PlayAttackVisual(int slot,Vector3 direction)
    {
        if(!gamePlayers.TryGetValue(slot,out Transform actor)||actor==null)return;
        int character=Array.IndexOf(CharacterNames,lobby.characters[slot]);
        bool ranged=character==0||character==4;
        if(character==0&&lobby.transformRemaining[slot]>0)ranged=false;
        direction.Normalize();
        if(ranged)
        {
            GameObject shot=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shot.name="Attack projectile";shot.transform.position=actor.position+Vector3.up*1.45f+direction*.75f;shot.transform.localScale=Vector3.one*.24f;
            Collider collider=shot.GetComponent<Collider>();if(collider!=null)Destroy(collider);
            Renderer renderer=shot.GetComponent<Renderer>();renderer.sharedMaterial=CombatMaterial(new Color(.45f,.82f,1f));
            projectileEffects.Add(new ProjectileFx{transform=shot.transform,velocity=direction*22f,remaining=1.5f});
        }
        else
        {
            Vector3 flat=new Vector3(direction.x,0,direction.z);
            if(flat.sqrMagnitude<.01f)flat=actor.forward;else flat.Normalize();
            GameObject swipe=GameObject.CreatePrimitive(PrimitiveType.Cube);
            swipe.name="Melee attack";swipe.transform.position=actor.position+Vector3.up*1.15f+flat*.85f;swipe.transform.rotation=Quaternion.LookRotation(flat);swipe.transform.localScale=new Vector3(1.15f,.12f,.55f);
            Collider collider=swipe.GetComponent<Collider>();if(collider!=null)Destroy(collider);
            swipe.GetComponent<Renderer>().sharedMaterial=CombatMaterial(new Color(1f,.88f,.48f,.78f));
            Destroy(swipe,.16f);
        }
    }

    private Material CombatMaterial(Color color)
    {
        Shader shader=Shader.Find("Universal Render Pipeline/Unlit");if(shader==null)shader=Shader.Find("Standard");
        Material material=new Material(shader);material.color=color;return material;
    }

    private void UpdateProjectileEffects()
    {
        for(int i=projectileEffects.Count-1;i>=0;i--)
        {
            ProjectileFx fx=projectileEffects[i];
            if(fx.transform==null){projectileEffects.RemoveAt(i);continue;}
            fx.transform.position+=fx.velocity*Time.deltaTime;fx.remaining-=Time.deltaTime;
            if(fx.remaining<=0){Destroy(fx.transform.gameObject);projectileEffects.RemoveAt(i);}
        }
    }

    private void DrawResourceHud(float s)
    {
        float x = 26*s, y = Screen.height - 116*s, width = 300*s, height = 28*s, gap = 9*s;
        DrawResourceBar(new Rect(x, y, width, height), "Здоровье", currentHealth, CurrentStat(0), new Color(.82f,.20f,.22f), s);
        DrawResourceBar(new Rect(x, y + height + gap, width, height), "Мана", currentMana, CurrentStat(1), new Color(.22f,.48f,.94f), s);
        Color staminaColor = staminaExhausted && Time.time < sprintCooldownUntil ? new Color(.55f,.57f,.59f) : currentStamina < 30f ? new Color(.95f,.58f,.17f) : new Color(.28f,.78f,.36f);
        DrawResourceBar(new Rect(x, y + (height + gap)*2f, width, height), "Выносливость", currentStamina, 100f, staminaColor, s);
        if (staminaExhausted)
        {
            string recovery = Time.time < sprintCooldownUntil ? "Отдых " + (sprintCooldownUntil - Time.time).ToString("0.0") + " с" : "Восстановление";
            GUI.Label(new Rect(x + width + 10*s, y + (height + gap)*2f, 190*s, height), recovery, small);
        }
    }

    private void DrawResourceBar(Rect rect, string label, float value, float maximum, Color fillColor, float s)
    {
        maximum = Mathf.Max(1f, maximum);
        GUI.color = new Color(.03f,.05f,.05f,.88f); GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = fillColor;
        GUI.DrawTexture(new Rect(rect.x + 2*s, rect.y + 2*s, Mathf.Max(0, (rect.width - 4*s) * Mathf.Clamp01(value/maximum)), rect.height - 4*s), Texture2D.whiteTexture);
        GUI.color = Color.white;
        string regen = label == "Здоровье" ? "  +1/с" : label == "Мана" ? "  " + FormatSigned(GetManaRegeneration(mySlot)) + "/с" : "";
        GUI.Label(new Rect(rect.x + 8*s, rect.y, rect.width - 16*s, rect.height), label + "  " + Mathf.RoundToInt(value) + " / " + Mathf.RoundToInt(maximum) + regen, small);
    }

    private void DrawAbilityHud(float s)
    {
        string[] keys = { "Q", "ПКМ", "E", "R" };

        int[] costs = selectedCharacter == 2 ? LVAbilityManaCosts : selectedCharacter == 3 ? FetterAbilityManaCosts : AbilityManaCosts;
        float[] durations = selectedCharacter == 2
            ? LVAbilityCooldownDurations
            : selectedCharacter == 3 ? FetterAbilityCooldowns : new[] { GetAbilityCooldownDuration(0), GetAbilityCooldownDuration(1), GetAbilityCooldownDuration(2), GetAbilityCooldownDuration(3) };

        float size = 66*s, gap = 13*s, total = size*4 + gap*3;
        float x = (Screen.width-total)*.5f, y = Screen.height-size-30*s;
        for (int i=0;i<4;i++)
        {
            Rect slot = new Rect(x+i*(size+gap), y, size, size);
            GUI.color = new Color(.025f,.045f,.045f,.92f); GUI.DrawTexture(slot,Texture2D.whiteTexture); GUI.color = Color.white;
            if (selectedCharacter == 0)
            {
                float cooldown = abilityCooldowns[i];
                bool enoughMana = currentMana >= costs[i];
                float progress = cooldown > 0 ? Mathf.Clamp01(1f-cooldown/durations[i]) : (enoughMana ? 1f : 0f);
                GUI.DrawTexture(new Rect(slot.x+3*s,slot.y+3*s,slot.width-6*s,slot.height-6*s),greyAbilityIcons[i],ScaleMode.ScaleToFit,true);
                float revealedHeight = (slot.height-6*s)*progress;
                if (revealedHeight > 1f)
                {
                    Rect clip = new Rect(slot.x+3*s,slot.y+slot.height-3*s-revealedHeight,slot.width-6*s,revealedHeight);
                    GUI.BeginGroup(clip);
                    GUI.DrawTexture(new Rect(0,-(slot.height-6*s-revealedHeight),slot.width-6*s,slot.height-6*s),abilityIcons[i],ScaleMode.ScaleToFit,true);
                    GUI.EndGroup();
                }
                GUI.Label(new Rect(slot.x+slot.width-30*s,slot.y+1*s,28*s,23*s),costs[i].ToString(),small);
                if (cooldown > 0) GUI.Label(slot,Mathf.CeilToInt(cooldown).ToString(),panelTitle);
                else if (!enoughMana) GUI.Label(slot,"Мало маны",small);
            }
            else if (selectedCharacter == 2 || selectedCharacter == 3)
            {
                float cooldown = abilityCooldowns[i];
                bool enoughMana = currentMana >= costs[i];
                GUI.Label(new Rect(slot.x + 8*s, slot.y + 8*s, slot.width - 16*s, 24*s), keys[i], panelTitle);
                GUI.Label(new Rect(slot.x + 8*s, slot.y + 34*s, slot.width - 16*s, 20*s), costs[i] + " м", small);
                if (cooldown > 0) GUI.Label(slot, Mathf.CeilToInt(cooldown).ToString(), panelTitle);
                else if (!enoughMana) GUI.Label(slot, "Мало маны", small);
            }
            GUI.Label(new Rect(slot.x,slot.yMax+2*s,slot.width,24*s),keys[i],small);
        }
    }

    private static float CharacterBaseStat(int characterIndex, int statIndex)
    {
        if (statIndex < 0 || statIndex >= 7) return 0f;
        if (characterIndex == 0) return GitanialStats[statIndex];
        if (characterIndex == 2) return LVStats[statIndex];
        if (characterIndex == 3) return FetterStats[statIndex];
        return 100f;
    }

    private static int AbilityManaCost(int characterIndex, int skill)
    {
        if (characterIndex == 3) return skill >= 0 && skill < FetterAbilityManaCosts.Length ? FetterAbilityManaCosts[skill] : 0;
        if (characterIndex == 2) return skill >= 0 && skill < LVAbilityManaCosts.Length ? LVAbilityManaCosts[skill] : 0;
        return skill >= 0 && skill < AbilityManaCosts.Length ? AbilityManaCosts[skill] : 0;
    }

    private static float AbilityCooldownDuration(int characterIndex, int skill)
    {
        if (characterIndex == 3) return skill >= 0 && skill < FetterAbilityCooldowns.Length ? FetterAbilityCooldowns[skill] : 0f;
        if (characterIndex == 2) return skill >= 0 && skill < LVAbilityCooldownDurations.Length ? LVAbilityCooldownDurations[skill] : 0f;
        return skill >= 0 && skill < AbilityCooldownDurations.Length ? AbilityCooldownDurations[skill] : 0f;
    }

    private float SlotBaseStat(int slot, int statIndex)
    {
        int characterIndex = slot >= 0 && slot < 5 && lobby.characters != null
            ? Array.IndexOf(CharacterNames, lobby.characters[slot]) : selectedCharacter;
        float value=CharacterBaseStat(characterIndex < 0 ? 0 : characterIndex, statIndex) + GetOwnedItemStatBonus(slot, statIndex);
        if(slot>=0&&slot<5&&characterIndex==3&&lobby.fetterPermanentAttack!=null)
        { if(statIndex==2)value+=lobby.fetterPermanentAttack[slot]; if(statIndex==4)value+=lobby.fetterPermanentResistance[slot]; }
        return statIndex==0?Mathf.Max(1f,value):value;
    }

    private float GetOwnedItemStatBonus(int slot, int statIndex)
    {
        if (slot < 0 || slot >= 5 || statIndex < 0 || statIndex >= 7 || lobby.inventoryItems == null || lobby.inventoryItems.Length != 30) return 0f;
        float bonus=0f;
        for(int slotIndex=0;slotIndex<6;slotIndex++)
        {
            int item=GetInventoryItem(slot,slotIndex);
            if(item>=0&&item<ShopItemNames.Length)bonus+=ShopItemStats[item,statIndex]*(IsInventoryItemUpgraded(slot,slotIndex)?5f:1f);
        }
        return bonus;
    }

    private float GetManaRegeneration(int slot)
    {
        float value=1f;
        if(slot>=0&&slot<5)
            for(int i=0;i<6;i++){int item=GetInventoryItem(slot,i);if(item>=0&&item<ShopItemNames.Length)value+=ShopItemManaRegen[item]*(IsInventoryItemUpgraded(slot,i)?5f:1f);}
        return value;
    }

    private float GetAbilityCooldownDuration(int skill)
    {
        float reduction=0f;
        if(mySlot>=0&&mySlot<5)
            for(int i=0;i<6;i++){int item=GetInventoryItem(mySlot,i);if(item>=0&&item<ShopItemNames.Length)reduction+=ShopItemCooldownReduction[item]*(IsInventoryItemUpgraded(mySlot,i)?5f:1f);}
        if(mySlot>=0&&selectedCharacter==3&&lobby.fetterPermanentCooldown!=null)reduction+=lobby.fetterPermanentCooldown[mySlot];
        return Mathf.Max(.5f,AbilityCooldownDuration(selectedCharacter,skill)-reduction);
    }

    private static string FormatSigned(float value) => (value>=0f?"+":"")+value.ToString("0.#");

    private float GetSlotEffectiveStat(int slot, int statIndex)
    {
        float value = SlotBaseStat(slot, statIndex);
        if (slot >= 0 && slot < 5 && lobby.transformRemaining != null && lobby.transformRemaining[slot] > 0f)
        {
            if (statIndex == 2) value = 50f + SlotBaseStat(slot, 1);
            if (statIndex == 3) value -= 20f;
        }
        if ((statIndex == 2 || statIndex == 3) && lobby.teamBuffRemaining > 0f) value += lobby.teamBuffBonus;
        if (statIndex == 4 && slot >= 0 && slot < 5 && lobby.shieldRemaining != null && lobby.shieldRemaining[slot] > 0f) value += 75f;
        return value;
    }

    public int SharedGold => lobby != null ? lobby.sharedGold : 0;

    public void GrantSharedGold(int amount)
    {
        if (!isHost || amount <= 0) return;
        lobby.sharedGold += amount;
        BroadcastState();
    }

    public bool TrySpendSharedGold(int amount)
    {
        if (!isHost || amount <= 0 || lobby.sharedGold < amount) return false;
        lobby.sharedGold -= amount;
        BroadcastState();
        return true;
    }

    public void RequestSharedGoldSpend(int amount)
    {
        if (amount <= 0) return;
        if (isHost) TrySpendSharedGold(amount);
        else SendToHost("SPEND_GOLD|" + amount);
    }

    private float CurrentStat(int index) => (mySlot>=0&&mySlot<5?SlotBaseStat(mySlot,index):CharacterBaseStat(selectedCharacter,index)) + itemStatModifiers[index] + abilityStatModifiers[index];

    private float GetEffectiveStat(int index)
    {
        float value = CurrentStat(index);
        if (index == 2 && mySlot >= 0 && lobby.transformRemaining != null && lobby.transformRemaining[mySlot] > 0f)
            value = 50f + CurrentStat(1) + itemStatModifiers[2] + abilityStatModifiers[2];
        if (index == 3 && mySlot >= 0 && lobby.transformRemaining != null && lobby.transformRemaining[mySlot] > 0f)
            value -= 20f;
        if ((index == 2 || index == 3) && lobby.teamBuffRemaining > 0f) value += lobby.teamBuffBonus;
        if (index == 4 && mySlot >= 0 && lobby.shieldRemaining != null && lobby.shieldRemaining[mySlot] > 0f)
            value += 75f;
        return value;
    }

    public void AddStatModifier(int statIndex, float amount, bool fromAbility)
    {
        if (statIndex < 0 || statIndex >= baseStats.Length) return;
        if (fromAbility) abilityStatModifiers[statIndex] += amount;
        else itemStatModifiers[statIndex] += amount;
    }

    private void TryUseAbility(int skill)
    {
        if ((selectedCharacter != 0 && selectedCharacter != 2 && selectedCharacter != 3) || skill < 0 || skill > 3 || abilityCooldowns[skill] > 0f) return;
        int cost = AbilityManaCost(selectedCharacter, skill);
        if (currentMana < cost) return;
        abilityCooldowns[skill] = selectedCharacter == 0 || selectedCharacter == 3
            ? GetAbilityCooldownDuration(skill)
            : AbilityCooldownDuration(selectedCharacter, skill);
        Vector3 aim = selectedCharacter == 2 ? GetCursorAimDirection(localPlayer != null ? localPlayer.position : Vector3.zero) : Vector3.forward;
        if (isHost) HandleAbilityCommand(mySlot, skill, aim);
        else
        {
            currentMana -= cost;
            if (skill != 1 || selectedCharacter != 3) ApplyAbilityEffect(mySlot, skill, aim);
            SendToHost(selectedCharacter == 2
                ? "ABILITY|" + skill + "|" + aim.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "|" + aim.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "|" + aim.z.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
                : "ABILITY|" + skill);
        }
    }

    private void HandleAbilityCommand(int slot, int skill)
    {
        HandleAbilityCommand(slot, skill, Vector3.forward);
    }

    private void HandleAbilityCommand(int slot, int skill, Vector3 aim)
    {
        if (slot < 0 || slot >= 5 || skill < 0 || skill > 3) return;
        int character = Array.IndexOf(CharacterNames, lobby.characters[slot]);
        if (character != 0 && character != 2 && character != 3) return;
        int cost = AbilityManaCost(character, skill);
        if (lobby.mana[slot] < cost) return;
        lobby.mana[slot] -= cost;
        if (slot == mySlot) currentMana = lobby.mana[slot];
        ApplyAbilityEffect(slot, skill, aim);
        BroadcastState();
    }

    private void ApplyAbilityEffect(int slot, int skill)
    {
        ApplyAbilityEffect(slot, skill, Vector3.forward);
    }

    private void ApplyAbilityEffect(int slot, int skill, Vector3 aim)
    {
        int character = slot >= 0 && slot < 5
            ? Array.IndexOf(CharacterNames, lobby.characters[slot])
            : selectedCharacter;
        if (character == 2)
        {
            switch (skill)
            {
                case 0:
                        lobby.lvBananaRemaining[slot] = 10f;
                    EnsureLVBananas(slot);
                    break;
                case 1:
                    TryLVBeam(slot, aim);
                    break;
                case 2:
                        lobby.shieldRemaining[slot] = 10f;
                    SyncAuraObjects();
                    break;
                case 3:
                    lobby.lvInvisibleRemaining[slot] = 10f;
                    lobby.health[slot] = LVStats[0];
                    lobby.mana[slot] = LVStats[1];
                    if (slot == mySlot) { currentHealth = lobby.health[slot]; currentMana = lobby.mana[slot]; }
                    SyncLVInvisibility(slot);
                    break;
            }
            return;
        }
        if(character==3)
        {
            switch(skill)
            {
                case 0: FetterDash(slot,aim); break;
                case 1:
                    int card=UnityEngine.Random.Range(0,2);
                    if(card==0)lobby.fetterPermanentAttack[slot]+=7;
                    else {lobby.fetterPermanentCooldown[slot]+=7;lobby.fetterPermanentResistance[slot]+=7;}
                    break;
                case 2:
                    float hpMax=SlotBaseStat(slot,0),attack=SlotBaseStat(slot,2);
                    float oldHp=lobby.health[slot];
                    if(!lobby.fetterHealthConverted[slot])
                    {
                        float converted=Mathf.Max(0f,oldHp-hpMax*.25f);
                        lobby.health[slot]=Mathf.Max(1f,hpMax*.25f);
                        lobby.fetterConversionBonus[slot]=Mathf.RoundToInt(converted*20f);
                        lobby.fetterPermanentAttack[slot]+=lobby.fetterConversionBonus[slot];
                    }
                    else
                    {
                        float targetAttack=attack*.25f;
                        float attackWithoutConversion=attack-lobby.fetterConversionBonus[slot];
                        float removed=Mathf.Max(0f,attack-targetAttack);
                        lobby.fetterPermanentAttack[slot]=Mathf.RoundToInt(Mathf.Max(0f,targetAttack-attackWithoutConversion));
                        lobby.health[slot]=Mathf.Min(hpMax,lobby.health[slot]+removed*20f);
                        lobby.fetterConversionBonus[slot]=0;
                    }
                    lobby.fetterHealthConverted[slot]=!lobby.fetterHealthConverted[slot];
                    break;
                case 3: lobby.fetterInvulnerableRemaining[slot]=5f; break;
            }
            return;
        }
        switch (skill)
        {
            case 0:
                lobby.dogActive[slot] = true; lobby.dogRemaining[slot] = 60f;
                lobby.dogHealth[slot] = 50f + .5f * SlotBaseStat(slot,0);
                EnsureCompanionDog(slot); SyncAuraObjects();
                break;
            case 1:
                lobby.teamBuffRemaining = 5f;
                lobby.teamBuffBonus = 20f + 2f * SlotBaseStat(slot, 0);
                foreach(int owner in new List<int>(dogAttackDamage.Keys)) dogAttackDamage[owner]=15f+(dogMaximumHealth[owner]-50f)*2f+lobby.teamBuffBonus;
                SyncAuraObjects();
                break;
            case 2:
                targetSelectionMode = slot == mySlot;
                lobby.revealRemaining[slot] = 5f;
                SyncAuraObjects();
                break;
            case 3:
                lobby.transformRemaining[slot] = 45f;
                SyncTransformation(slot);
                break;
        }
    }

    private void FetterDash(int slot,Vector3 aim)
    {
        if(!gamePlayers.TryGetValue(slot,out Transform actor)||actor==null)return;
        Vector3 direction=new Vector3(aim.x,0f,aim.z);
        if(direction.sqrMagnitude<.001f)direction=actor.forward;
        direction.Normalize();
        Vector3 start=actor.position;
        Vector3 end=start+direction*10.4f;
        if(isHost)
        {
            float damage=GetSlotEffectiveStat(slot,2);
            foreach(KeyValuePair<int,Transform> enemy in gamePlayers)
                if(enemy.Key!=slot&&enemy.Value!=null&&lobby.health[enemy.Key]>0f&&PointSegmentDistance(enemy.Value.position,start,end)<1.25f)DamagePlayer(enemy.Key,damage);
            if(spider!=null&&spider.root!=null&&lobby.spiderHealth>0f&&PointSegmentDistance(spider.root.position,start,end)<1.7f){lobby.spiderHealth=Mathf.Max(0f,lobby.spiderHealth-damage);if(lobby.spiderHealth<=0f)BeginSpiderDeath();}
            if(goblin!=null&&goblin.root!=null&&lobby.goblinHealth>0f&&PointSegmentDistance(goblin.root.position,start,end)<1.7f){lobby.goblinHealth=Mathf.Max(0f,lobby.goblinHealth-damage);if(lobby.goblinHealth<=0f)BeginGoblinDeath();}
            if(slime!=null&&slime.root!=null&&lobby.slimeHealth>0f&&PointSegmentDistance(slime.root.position,start,end)<2.4f){lobby.slimeHealth=Mathf.Max(0f,lobby.slimeHealth-damage);if(lobby.slimeHealth<=0f)BeginSlimeDeath();}
            if(lobby.cultistArenaStarted&&lobby.cultistHealth>0f&&PointSegmentDistance(cultistTransform.position,start,end)<2.5f){lobby.cultistHealth=Mathf.Max(0f,lobby.cultistHealth-damage);if(lobby.cultistHealth<=0f)BeginCultistDeath();}
            DashHitUnits(slot,start,end,damage,false);DashHitUnits(slot,start,end,damage,true);
        }
        actor.position=end;
        lobby.posX[slot]=actor.position.x;lobby.posZ[slot]=actor.position.z;
        if(slot==mySlot&&fetterDashClip!=null)
        {
            AudioSource.PlayClipAtPoint(fetterDashClip,actor.position);
        }
    }

    private void DashHitUnits(int slot,Vector3 start,Vector3 end,float damage,bool goblinGroup)
    {
        MobUnitState[] units=goblinGroup?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        foreach(MobUnitState unit in units)
            if(unit.active&&unit.health>0f&&PointSegmentDistance(new Vector3(unit.x,-.5f,unit.z),start,end)<1.5f)
            {unit.health=Mathf.Max(0f,unit.health-damage);if(unit.health<=0f)KillWaveMob(unit,goblinGroup);}
    }

    private void EnsureLVBananas(int slot)
    {
        if (!gamePlayers.TryGetValue(slot, out Transform owner) || owner == null) return;
        if (lvQBananas.TryGetValue(slot, out GameObject[] existing) && existing != null)
        {
            for (int i = 0; i < existing.Length; i++) if (existing[i] != null) return;
        }
        GameObject[] bananas = new GameObject[6];
        for (int i = 0; i < bananas.Length; i++)
        {
            GameObject banana = new GameObject("LV Q banana");
            banana.transform.SetParent(owner, false);
            banana.transform.localScale = Vector3.one * 1.25f;

            Vector3[] curve =
            {
                new Vector3(-.30f, -.18f, 0f),
                new Vector3(-.16f, -.02f, 0f),
                new Vector3(.02f, .08f, 0f),
                new Vector3(.20f, -.01f, 0f),
                new Vector3(.32f, -.20f, 0f)
            };
            for (int segmentIndex = 0; segmentIndex < curve.Length - 1; segmentIndex++)
            {
                Vector3 center = (curve[segmentIndex] + curve[segmentIndex + 1]) * .5f;
                Vector3 delta = curve[segmentIndex + 1] - curve[segmentIndex];
                GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                segment.name = "Banana segment";
                segment.transform.SetParent(banana.transform, false);
                segment.transform.localPosition = center;
                segment.transform.localScale = new Vector3(.16f, delta.magnitude * .5f, .16f);
                segment.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
                Collider collider = segment.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                segment.GetComponent<Renderer>().sharedMaterial = CombatMaterial(new Color(1f, .82f, .12f));
            }
            GameObject tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tip.name = "Banana stem";
            tip.transform.SetParent(banana.transform, false);
            tip.transform.localPosition = curve[curve.Length - 1];
            tip.transform.localScale = Vector3.one * .13f;
            Destroy(tip.GetComponent<Collider>());
            tip.GetComponent<Renderer>().sharedMaterial = CombatMaterial(new Color(.28f, .18f, .07f));
            bananas[i] = banana;
        }
        lvQBananas[slot] = bananas;
    }

    private void RemoveLVBananas(int slot)
    {
        if (lvQBananas.TryGetValue(slot, out GameObject[] bananas) && bananas != null)
            foreach (GameObject banana in bananas) if (banana != null) Destroy(banana);
        lvQBananas.Remove(slot);
    }

    private void SyncLVInvisibility(int slot)
    {
        if (!gamePlayers.TryGetValue(slot, out Transform player) || player == null) return;
        bool invisible = slot >= 0 && slot < 5 && lobby.lvInvisibleRemaining[slot] > 0f;
        for (int i = 0; i < player.childCount; i++)
            player.GetChild(i).gameObject.SetActive(!invisible);
        if (walkRigs.TryGetValue(slot, out WalkRig rig) && rig.model != null)
            rig.model.gameObject.SetActive(!invisible);
    }

    private void TryLVBeam(int slot)
    {
        TryLVBeam(slot, Vector3.forward);
    }

    private void TryLVBeam(int slot, Vector3 aim)
    {
        if (!gamePlayers.TryGetValue(slot, out Transform actor) || actor == null) return;
        Vector3 direction = aim.sqrMagnitude > .001f ? aim.normalized : GetCursorAimDirection(actor.position);
        Vector3 origin = actor.position + Vector3.up * 2.25f;
        if (walkRigs.TryGetValue(slot, out WalkRig rig) && rig.bones != null && rig.bones.Length > 8 && rig.bones[8] != null)
            origin = rig.bones[8].position;
        else
        {
            Transform head = FindDeepChild(actor, "Head");
            if (head != null) origin = head.position;
        }
        origin += actor.forward * .24f + actor.right * .12f;
        for (int i = 0; i < 30; i++)
        {
            GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            segment.name = "LV beam stripe";
            float pulse = 1f + Mathf.Abs(Mathf.Sin(Time.time * 12f + i * .35f)) * .55f;
            segment.transform.position = origin + direction * (.55f + i * 43.2f);
            segment.transform.localScale = new Vector3(.024f * pulse, .024f * pulse, 28.8f);
            segment.transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            Collider collider = segment.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            segment.GetComponent<Renderer>().sharedMaterial = CombatMaterial(new Color(1f, .95f, .25f, .96f));
            projectileEffects.Add(new ProjectileFx
            {
                transform = segment.transform,
                velocity = direction * 18f,
                remaining = .45f
            });
        }

        if (spider == null || spider.root == null || lobby.spiderHealth <= 0f) return;
        Vector3 delta = spider.root.position + Vector3.up * .85f - origin;
        float along = Vector3.Dot(delta, direction);
        Vector3 nearest = direction * along;
        if (along > 0f && along < 2400f && (delta - nearest).sqrMagnitude < 8.75f * 8.75f)
        {
            if (Time.time >= lvBeamNextDamageTime)
            {
                lobby.spiderHealth = Mathf.Max(0f, lobby.spiderHealth - 5f);
                lvBeamNextDamageTime = Time.time + 1f;
            }
            if (lobby.spiderHealth <= 0f) BeginSpiderDeath();
        }
    }

    private GameObject CreateDogVisual(Transform parent, float scale)
    {
        GameObject dog = new GameObject("Gitanial companion dog");
        if (parent != null) dog.transform.SetParent(parent, false);
        dog.transform.localScale = Vector3.one * scale;
        Color tan = new Color(.69f,.48f,.29f), lightTan = new Color(.88f,.72f,.5f), dark = new Color(.2f,.13f,.08f);
        AddDogPart(dog.transform,PrimitiveType.Sphere,new Vector3(0,.52f,0),new Vector3(.86f,.52f,.45f),tan);
        AddDogPart(dog.transform,PrimitiveType.Sphere,new Vector3(0,.88f,.32f),new Vector3(.48f,.46f,.43f),lightTan);
        AddDogPart(dog.transform,PrimitiveType.Sphere,new Vector3(0,.82f,.56f),new Vector3(.16f,.12f,.1f),dark);
        AddDogPart(dog.transform,PrimitiveType.Sphere,new Vector3(-.25f,1.18f,.3f),new Vector3(.18f,.38f,.16f),tan);
        AddDogPart(dog.transform,PrimitiveType.Sphere,new Vector3(.25f,1.18f,.3f),new Vector3(.18f,.38f,.16f),tan);
        AddDogPart(dog.transform,PrimitiveType.Sphere,new Vector3(-.14f,.95f,.48f),new Vector3(.06f,.06f,.05f),dark);
        AddDogPart(dog.transform,PrimitiveType.Sphere,new Vector3(.14f,.95f,.48f),new Vector3(.06f,.06f,.05f),dark);
        Transform[] legs = new Transform[4];
        for(int i=0;i<4;i++)
        {
            legs[i] = AddDogPart(dog.transform,PrimitiveType.Capsule,new Vector3(i<2?-.27f:.27f,.25f,i%2==0?-.2f:.22f),new Vector3(.17f,.42f,.17f),tan);
        }
        dogLegs[dog] = legs;
        AddDogPart(dog.transform,PrimitiveType.Capsule,new Vector3(0,.68f,-.48f),new Vector3(.12f,.42f,.12f),tan);
        return dog;
    }

    private Transform AddDogPart(Transform parent,PrimitiveType type,Vector3 position,Vector3 scale,Color color)
    {
        GameObject part=GameObject.CreatePrimitive(type);part.transform.SetParent(parent,false);part.transform.localPosition=position;part.transform.localScale=scale;
        Collider collider=part.GetComponent<Collider>();if(collider!=null)Destroy(collider);
        part.GetComponent<Renderer>().sharedMaterial=CombatMaterial(color);
        return part.transform;
    }

    private void EnsureCompanionDog(int slot)
    {
        if(companionDogs.ContainsKey(slot)&&companionDogs[slot]!=null)return;
        if(!gamePlayers.TryGetValue(slot,out Transform owner))return;
        companionDogs[slot]=CreateDogVisual(null,1f);
        dogAttackClocks[slot]=0;
        float maxHealth=SlotBaseStat(slot,0);dogMaximumHealth[slot]=50f+.5f*maxHealth;dogCurrentHealth[slot]=dogMaximumHealth[slot];dogAttackDamage[slot]=15f+maxHealth+(lobby.teamBuffRemaining>0?lobby.teamBuffBonus:0f);
    }

    private void SyncCompanionDog(int slot)
    {
        if(lobby.dogActive[slot] && lobby.dogHealth[slot] > 0f)
        {
            EnsureCompanionDog(slot);
            dogCurrentHealth[slot] = lobby.dogHealth[slot];
        }
        else if(companionDogs.TryGetValue(slot,out GameObject dog))
        { if(dog!=null)Destroy(dog);companionDogs.Remove(slot);dogMaximumHealth.Remove(slot);dogCurrentHealth.Remove(slot);dogAttackDamage.Remove(slot); int key=-slot-1; if(auraObjects.TryGetValue(key,out GameObject aura)){if(aura!=null)Destroy(aura);auraObjects.Remove(key);} }
    }

    private void SyncTransformation(int slot)
    {
        if(!gamePlayers.TryGetValue(slot,out Transform player))return;
        bool active=lobby.transformRemaining[slot]>0;
        if(walkRigs.TryGetValue(slot,out WalkRig rig)&&rig.model!=null)rig.model.gameObject.SetActive(!active);
        if(active)
        {
            if(!transformedDogs.ContainsKey(slot)||transformedDogs[slot]==null)
            {
                transformedDogs[slot]=CreateDogVisual(player,.85f);
                transformedDogs[slot].transform.localPosition=Vector3.up*.2f;
            }
        }
        else if(transformedDogs.TryGetValue(slot,out GameObject dog))
        {if(dog!=null)Destroy(dog);transformedDogs.Remove(slot);}
    }

    private void SyncAuraObjects()
    {
        bool revealForMe=mySlot>=0&&lobby.revealRemaining[mySlot]>0;
        foreach(KeyValuePair<int,Transform> pair in gamePlayers)
        {
            int slot=pair.Key;
            bool active=lobby.teamBuffRemaining>0||lobby.shieldRemaining[slot]>0||revealForMe;
            SyncSingleAura(slot,pair.Value,active,new Vector3(0,-.46f,0),new Vector3(1.45f,.035f,1.45f));
            int character = Array.IndexOf(CharacterNames, lobby.characters[slot]);
            bool lvBarrier = character == 2 && lobby.shieldRemaining[slot] > 0f;
            int barrierKey = slot + 100;
            if (lvBarrier && (!auraObjects.ContainsKey(barrierKey) || auraObjects[barrierKey] == null))
            {
                GameObject barrier = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                barrier.name = "LV transparent shield barrier";
                barrier.transform.SetParent(pair.Value, false);
                barrier.transform.localPosition = Vector3.up * 1.05f;
                barrier.transform.localScale = Vector3.one * 2.25f;
                Collider collider = barrier.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                barrier.GetComponent<Renderer>().sharedMaterial = CombatMaterial(new Color(.25f, .78f, 1f, .18f));
                auraObjects[barrierKey] = barrier;
            }
            else if (!lvBarrier && auraObjects.TryGetValue(barrierKey, out GameObject barrier))
            {
                if (barrier != null) Destroy(barrier);
                auraObjects.Remove(barrierKey);
            }
        }
        foreach(KeyValuePair<int,GameObject> pair in companionDogs)
        {
            int key=-pair.Key-1;
            if(pair.Value!=null)SyncSingleAura(key,pair.Value.transform,lobby.teamBuffRemaining>0,new Vector3(0,-.4f,0),new Vector3(1.8f,.035f,1.8f));
        }
    }

    private void SyncSingleAura(int key,Transform parent,bool active,Vector3 position,Vector3 scale)
    {
        if(active&&(!auraObjects.ContainsKey(key)||auraObjects[key]==null))
        {
            GameObject aura=GameObject.CreatePrimitive(PrimitiveType.Cylinder);aura.name="Golden ally aura";aura.transform.SetParent(parent,false);
            aura.transform.localPosition=position;aura.transform.localScale=scale;
            Collider collider=aura.GetComponent<Collider>();if(collider!=null)Destroy(collider);
            aura.GetComponent<Renderer>().sharedMaterial=CombatMaterial(new Color(1f,.76f,.12f));auraObjects[key]=aura;
        }
        else if(!active&&auraObjects.TryGetValue(key,out GameObject aura))
        {if(aura!=null)Destroy(aura);auraObjects.Remove(key);}
    }

    private void SyncCombatState()
    {
        if(!gameplayBuilt)return;
        SyncSpider();
        SyncGoblin();
        SyncSlime();
        SyncWaveMobs();
        SyncCultistBoss();
        UpdateCultistAttackVisuals();
        SyncPlayerLifeState();
        for(int i=0;i<5;i++)
        {
            SyncCompanionDog(i);SyncTransformation(i);
            if (lobby.lvBananaRemaining[i] > 0f) EnsureLVBananas(i);
            else RemoveLVBananas(i);
            SyncLVInvisibility(i);
            if(lobby.attackSequence[i]>lastAttackSequence[i])
            {
                lastAttackSequence[i]=lobby.attackSequence[i];
                PlayAttackVisual(i,new Vector3(lobby.attackDirX[i],lobby.attackDirY[i],lobby.attackDirZ[i]));
            }
        }
        SyncAuraObjects();
        if(mySlot>=0&&mySlot<5){currentMana=lobby.mana[mySlot];currentHealth=lobby.health[mySlot];}
    }

    private void SyncPlayerLifeState()
    {
        if(!gameplayBuilt||lobby.dead==null||lobby.dead.Length!=5)return;
        for(int slot=0;slot<5;slot++)
        {
            if(!gamePlayers.TryGetValue(slot,out Transform player)||player==null)continue;
            bool alive=!lobby.dead[slot];
            if(player.gameObject.activeSelf==alive)continue;
            player.gameObject.SetActive(alive);
            if(alive)
            {
                player.position=new Vector3(lobby.posX[slot],-.5f,lobby.posZ[slot]);
                player.rotation=Quaternion.Euler(0f,lobby.yaw[slot],0f);
            }
        }
    }

    private void UpdateCombatVisuals()
    {
        SyncWaveMobs();
        SyncCultistBoss();
        UpdateCultistAttackVisuals();
        foreach(KeyValuePair<int,GameObject> pair in companionDogs)
        {
            if(pair.Value==null||!gamePlayers.TryGetValue(pair.Key,out Transform owner))continue;
            float attackSpeed=1.5f+(lobby.teamBuffRemaining>0?lobby.teamBuffBonus/30f:0f);
            float phase=Time.time*attackSpeed*Mathf.PI*2f;
            Vector3 followPosition=owner.position-owner.forward*.9f+owner.right*.85f+Vector3.up*.2f;
            Transform enemyTarget=null;
            float enemyDistance=float.MaxValue;
            if(spider!=null&&spider.root!=null&&lobby.spiderHealth>0f)
            {float distance=FlatDistance(owner.position,spider.root.position);if(distance<enemyDistance){enemyDistance=distance;enemyTarget=spider.root;}}
            if(goblin!=null&&goblin.root!=null&&lobby.goblinHealth>0f)
            {float distance=FlatDistance(owner.position,goblin.root.position);if(distance<enemyDistance){enemyDistance=distance;enemyTarget=goblin.root;}}
            if(slime!=null&&slime.root!=null&&lobby.slimeHealth>0f)
            {float distance=FlatDistance(owner.position,slime.root.position);if(distance<enemyDistance){enemyDistance=distance;enemyTarget=slime.root;}}
            for(int i=0;i<spiderWaveVisuals.Length;i++)
                if(spiderWaveVisuals[i]!=null&&spiderWaveVisuals[i].root!=null&&lobby.spiderWaveUnits[i].active&&lobby.spiderWaveUnits[i].health>0f)
                {float distance=FlatDistance(owner.position,spiderWaveVisuals[i].root.position);if(distance<enemyDistance){enemyDistance=distance;enemyTarget=spiderWaveVisuals[i].root;}}
            for(int i=0;i<goblinWaveVisuals.Length;i++)
                if(goblinWaveVisuals[i]!=null&&goblinWaveVisuals[i].root!=null&&lobby.goblinWaveUnits[i].active&&lobby.goblinWaveUnits[i].health>0f)
                {float distance=FlatDistance(owner.position,goblinWaveVisuals[i].root.position);if(distance<enemyDistance){enemyDistance=distance;enemyTarget=goblinWaveVisuals[i].root;}}
            bool chasing=enemyTarget!=null&&enemyDistance<=9f;
            Vector3 destination=followPosition;
            Vector3 facing=owner.forward;
            if(chasing)
            {
                Vector3 toEnemy=enemyTarget.position-pair.Value.transform.position;
                toEnemy.y=0f;
                if(toEnemy.sqrMagnitude>.001f)
                {
                    facing=toEnemy.normalized;
                    destination=enemyTarget.position-facing*1.15f+Vector3.up*.2f;
                }
            }
            Vector3 previous=pair.Value.transform.position;
            pair.Value.transform.position=Vector3.MoveTowards(previous,destination,(chasing?4.5f:6f)*Time.deltaTime);
            bool walking=(pair.Value.transform.position-previous).sqrMagnitude>.0001f;
            bool inAttackRange=chasing&&FlatDistance(pair.Value.transform.position,enemyTarget.position)<=1.7f;
            float attackLunge=inAttackRange?Mathf.Pow(Mathf.Max(0,Mathf.Sin(phase)),12f)*.24f:0f;
            pair.Value.transform.position+=facing*attackLunge;
            pair.Value.transform.rotation=Quaternion.LookRotation(facing,Vector3.up);
            Vector3 scale=Vector3.one*(1f+Mathf.Abs(Mathf.Sin(phase*2f))*.015f);pair.Value.transform.localScale=scale;
            if(dogLegs.TryGetValue(pair.Value,out Transform[] legs))
                for(int i=0;i<legs.Length;i++) if(legs[i]!=null) legs[i].localRotation=Quaternion.Euler(walking?Mathf.Sin(phase+(i%2)*Mathf.PI)*34f:0f,0,0);
        }
        foreach(KeyValuePair<int,GameObject> pair in transformedDogs)
        {
            if(pair.Value==null)continue;
            float phase=Time.time*7.5f;
            if(dogLegs.TryGetValue(pair.Value,out Transform[] legs))
                for(int i=0;i<legs.Length;i++) if(legs[i]!=null) legs[i].localRotation=Quaternion.Euler(Mathf.Sin(phase+(i%2)*Mathf.PI)*25f,0,0);
        }
        AnimateSpider();
        AnimateGoblin();
        AnimateSlime();
        AnimateWaveMobs(false);
        AnimateWaveMobs(true);
        UpdateSlimeAttackVisuals();
    }

    private void AnimateWaveMobs(bool goblinGroup)
    {
        MobUnitState[] units=goblinGroup?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        SpiderMotion[] visuals=goblinGroup?goblinWaveVisuals:spiderWaveVisuals;
        for(int i=0;i<units.Length;i++)
        {
            MobUnitState unit=units[i];
            SpiderMotion visual=visuals[i];
            if(!unit.active||visual==null||visual.root==null)continue;
            if(unit.dying)
            {
                visual.root.position+=Vector3.down*1.15f*Time.deltaTime;
                continue;
            }
            if(!isHost)
            {
                Vector3 target=new Vector3(unit.x,-.5f,unit.z);
                visual.root.position=Vector3.Lerp(visual.root.position,target,1f-Mathf.Exp(-12f*Time.deltaTime));
                visual.root.rotation=Quaternion.Slerp(visual.root.rotation,Quaternion.Euler(0f,unit.yaw,0f),1f-Mathf.Exp(-12f*Time.deltaTime));
            }
            float phase=Time.time*(goblinGroup?8f:9f);
            visual.root.position=new Vector3(visual.root.position.x,-.5f+Mathf.Abs(Mathf.Sin(phase*2f))*.025f,visual.root.position.z);
            for(int limb=0;limb<visual.legs.Length;limb++)
            {
                if(visual.legs[limb]==null)continue;
                float swing=Mathf.Sin(phase+(limb%2)*Mathf.PI)*(goblinGroup?20f:25f);
                visual.legs[limb].localRotation=visual.baseRotations[limb]*Quaternion.Euler(goblinGroup?swing:0f,goblinGroup?0f:swing,0f);
            }
        }
    }

    private void SelectShieldTarget(int displayNumber)
    {
        if (!targetSelectionMode) return;
        int target = displayNumber == 0 ? mySlot : -1;
        if (displayNumber > 0)
        {
            int current = 0;
            for (int slot = 0; slot < 5; slot++)
            {
                if (slot == mySlot || string.IsNullOrEmpty(lobby.names[slot])) continue;
                current++;
                if (current == displayNumber) { target = slot; break; }
            }
        }
        if (target < 0 || target >= 5 || string.IsNullOrEmpty(lobby.names[target])) return;
        targetSelectionMode = false;
        lobby.shieldRemaining[target] = 5f;
        SyncAuraObjects();
        if (isHost) BroadcastState(); else SendToHost("SHIELD|" + target);
    }

    private void StartNovel()
    {
        lobby.started = true;
        lobby.gameplayStarted = false;
        lobby.novelLine = 0;
        dialogueStartedAt = Time.time;
        BeginTransition();
        page = Page.Novel;
        BroadcastState();
    }

    private void BeginTransition()
    {
        transitionStartedAt = Time.time;
        transitionActive = true;
    }

    private void BuildGameplayMap()
    {
        gameplayMapRoot=new GameObject("Large forest map").transform;
        gameplayMapRoot.SetParent(gameRoot,false);
        AddCubePart(gameplayMapRoot,"Forest ground",new Vector3(0f,-.86f,0f),new Vector3(190f,.72f,190f),new Color(.19f,.43f,.20f));
        AddCubePart(gameplayMapRoot,"Central town clearing",new Vector3(0f,-.47f,0f),new Vector3(24f,.08f,20f),new Color(.48f,.39f,.25f));
        CreateMerchant();
        CreateCultist();
        CreateTrail(Vector3.zero,SpiderSpawnerCenter,7f);
        CreateTrail(Vector3.zero,GoblinSpawnerCenter,7f);
        CreateTrail(Vector3.zero,SlimeSpawnerCenter,8f);
        CreateSpawnerZone(SpiderSpawnerCenter,"ПАУКИ",new Color(.92f,.08f,.06f));
        CreateSpawnerZone(GoblinSpawnerCenter,"ГОБЛИНЫ",new Color(.92f,.08f,.06f));
        CreateSpawnerZone(SlimeSpawnerCenter,"СЛАЙМ",new Color(.92f,.08f,.06f));

        UnityEngine.Random.State previous=UnityEngine.Random.state;
        UnityEngine.Random.InitState(92841);
        int created=0,attempts=0;
        while(created<150&&attempts<900)
        {
            attempts++;
            float x=UnityEngine.Random.Range(-88f,88f),z=UnityEngine.Random.Range(-86f,86f);
            Vector3 point=new Vector3(x,0f,z);
            if(new Vector2(x,z).magnitude<16f)continue;
             if(InSpawnerSquare(point,new Vector3(0f,0f,65f),26f))continue;
             if(PointSegmentDistance(point,Vector3.zero,SpiderSpawnerCenter)<7f||
               PointSegmentDistance(point,Vector3.zero,GoblinSpawnerCenter)<7f||
               PointSegmentDistance(point,Vector3.zero,SlimeSpawnerCenter)<8f)continue;
            if(InSpawnerSquare(point,SpiderSpawnerCenter,18f)||InSpawnerSquare(point,GoblinSpawnerCenter,18f)||InSpawnerSquare(point,SlimeSpawnerCenter,18f))continue;
            CreateForestTree(x,z,UnityEngine.Random.Range(.8f,1.35f),UnityEngine.Random.value>.25f);
            created++;
        }
        UnityEngine.Random.state=previous;
    }

    private void CreateMerchant()
    {
        merchantTransform = new GameObject("Merchant").transform;
        merchantTransform.SetParent(gameplayMapRoot,false);
        merchantTransform.position = new Vector3(0f,-.5f,10f);
        AddCubePart(merchantTransform,"Merchant robe",new Vector3(0f,.88f,0f),new Vector3(.9f,1.35f,.62f),new Color(.25f,.19f,.35f));
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name="Merchant head"; head.transform.SetParent(merchantTransform,false); head.transform.localPosition=new Vector3(0f,1.85f,0f); head.transform.localScale=Vector3.one*.58f;
        Renderer renderer=head.GetComponent<Renderer>(); renderer.material.color=new Color(.70f,.50f,.35f);
        AddCubePart(merchantTransform,"Merchant hood",new Vector3(0f,2.13f,-.12f),new Vector3(.72f,.38f,.62f),new Color(.16f,.12f,.25f));
        AddCubePart(merchantTransform,"Merchant counter",new Vector3(0f,.48f,1.15f),new Vector3(2.4f,.9f,.75f),new Color(.34f,.20f,.10f));
        AddCubePart(merchantTransform,"Merchant sign",new Vector3(0f,2.55f,.35f),new Vector3(2.4f,.48f,.12f),new Color(.12f,.32f,.18f));
        GameObject label = new GameObject("Merchant sign text"); label.transform.SetParent(merchantTransform,false); label.transform.localPosition=new Vector3(0f,2.55f,.43f);
        TextMesh text=label.AddComponent<TextMesh>(); text.text="ТОРГОВЕЦ"; text.anchor=TextAnchor.MiddleCenter; text.alignment=TextAlignment.Center; text.fontSize=72; text.characterSize=.105f; text.color=new Color(1f,.86f,.42f);
        head.GetComponent<Collider>().enabled=false;
    }

    private void CreateCultist()
    {
        cultistTransform=new GameObject("Forest cultist · quest giver").transform;
        cultistTransform.SetParent(gameplayMapRoot,false);
        cultistTransform.position=new Vector3(0f,-.5f,-7f);
        Color robe=new Color(.13f,.10f,.18f), trim=new Color(.65f,.13f,.16f), skin=new Color(.47f,.39f,.35f);
        AddCubePart(cultistTransform,"Cultist robe",new Vector3(0f,1.05f,0f),new Vector3(1.05f,1.75f,.72f),robe);
        AddCubePart(cultistTransform,"Cultist hood",new Vector3(0f,2.1f,0f),new Vector3(.82f,.68f,.78f),new Color(.07f,.055f,.10f));
        AddCubePart(cultistTransform,"Cultist face",new Vector3(0f,1.98f,.4f),new Vector3(.4f,.42f,.11f),skin);
        AddCubePart(cultistTransform,"Cultist eye glow L",new Vector3(-.12f,2.02f,.47f),new Vector3(.055f,.06f,.025f),new Color(1f,.08f,.025f));
        AddCubePart(cultistTransform,"Cultist eye glow R",new Vector3(.12f,2.02f,.47f),new Vector3(.055f,.06f,.025f),new Color(1f,.08f,.025f));
        AddCubePart(cultistTransform,"Cultist red sigil",new Vector3(0f,1.18f,.37f),new Vector3(.36f,.42f,.04f),trim);
        GameObject label=new GameObject("Cultist quest above head");
        label.transform.SetParent(cultistTransform,false);label.transform.localPosition=new Vector3(0f,3.55f,0f);
        cultistQuestText=label.AddComponent<TextMesh>();cultistQuestText.anchor=TextAnchor.MiddleCenter;cultistQuestText.alignment=TextAlignment.Center;
        cultistQuestText.fontSize=64;cultistQuestText.characterSize=.105f;cultistQuestText.color=new Color(1f,.88f,.38f);
        UpdateCultistQuestText();
    }

    private bool IsNearCultist()
    {
        return cultistTransform!=null&&localPlayer!=null&&FlatDistance(cultistTransform.position,localPlayer.position)<=5.5f;
    }

    private void UpdateCultistQuestText()
    {
        if(cultistQuestText==null||lobby==null)return;
        if(lobby.cultistArenaStarted&&!lobby.cultistDefeated){cultistQuestText.text="КУЛЬТИСТ · ВРАГ";return;}
        if(lobby.cultistDefeated){cultistQuestText.text="Побеждён";return;}
        if(lobby.questStage==0)cultistQuestText.text="Убить пауков: "+lobby.questSpiderKills+"/4\nУбить гоблинов: "+lobby.questGoblinKills+"/3\nНаграда: +500 монет";
        else if(lobby.questStage==1)cultistQuestText.text="Убить пауков: "+lobby.questSpiderKills+"/15\nУбить гоблинов: "+lobby.questGoblinKills+"/20\nНаграда: +1500 монет";
        else if(lobby.questStage==2)cultistQuestText.text="Убить 1 слайма\n"+"Прогресс: "+(lobby.questSlimeKilled?"1/1":"0/1");
        else cultistQuestText.text="Нажми C, чтобы поговорить";
    }

    private void RecordQuestMobKill(bool goblinMob)
    {
        if(!isHost||lobby.questStage<0||lobby.questStage>1)return;
        if(goblinMob)lobby.questGoblinKills++;else lobby.questSpiderKills++;
        int spiderGoal=lobby.questStage==0?4:15,goblinGoal=lobby.questStage==0?3:20;
        if(lobby.questSpiderKills>=spiderGoal&&lobby.questGoblinKills>=goblinGoal)
        {
            if(lobby.questStage==0)lobby.sharedGold+=500;else lobby.sharedGold+=1500;
            lobby.questStage++;
            lobby.questSpiderKills=0;lobby.questGoblinKills=0;
        }
        UpdateCultistQuestText();
    }

    private void BeginCultistArena(int requestingSlot)
    {
        if(!isHost||lobby.questStage<3||lobby.cultistArenaStarted||lobby.cultistDefeated)return;
        EnsureStateArrays();
        lobby.cultistArenaStarted=true;lobby.cultistHealth=100000f;
        lobby.cultistX=0f;lobby.cultistZ=65f;lobby.cultistYaw=180f;
        lobby.cultistAttackIndex=0;lobby.cultistAttackCooldown=2f;
        lobby.slimeRespawnRemaining=0f;
        for(int i=0;i<10;i++){lobby.spiderWaveUnits[i].active=false;lobby.goblinWaveUnits[i].active=false;}
        int active=0;
        for(int slot=0;slot<5;slot++)if(!string.IsNullOrEmpty(lobby.names[slot]))
        {
            int row=active/3,col=active%3;active++;
            lobby.dead[slot]=false;lobby.health[slot]=Mathf.Max(1f,lobby.health[slot]);lobby.respawnRemaining[slot]=0f;
            lobby.posX[slot]=(col-1)*3.2f;lobby.posZ[slot]=57f+row*3.1f;lobby.yaw[slot]=0f;
        }
        BuildCultistArena();SyncCultistBoss();ApplyNetworkPlayerTransforms();
        UpdateCultistQuestText();BroadcastState();
    }

    private void BuildCultistArena()
    {
        if(cultistArenaBuilt||gameplayMapRoot==null)return;
        cultistArenaBuilt=true;
        Transform arena=new GameObject("Cultist arena · grey stone walls").transform;arena.SetParent(gameplayMapRoot,false);
        const float centerZ=65f,half=25f,wallHeight=12f,wallWidth=1.5f;
        AddCubePart(arena,"Arena floor",new Vector3(0f,-.46f,centerZ),new Vector3(50f,.12f,50f),new Color(.34f,.35f,.36f));
        Color stone=new Color(.34f,.36f,.38f);
        AddArenaSolid(arena,"Arena north wall",new Vector3(0f,wallHeight*.5f,centerZ+half),new Vector3(50f,wallHeight,wallWidth),stone);
        AddArenaSolid(arena,"Arena south wall",new Vector3(0f,wallHeight*.5f,centerZ-half),new Vector3(50f,wallHeight,wallWidth),stone);
        AddArenaSolid(arena,"Arena east wall",new Vector3(half,wallHeight*.5f,centerZ),new Vector3(wallWidth,wallHeight,50f),stone);
        AddArenaSolid(arena,"Arena west wall",new Vector3(-half,wallHeight*.5f,centerZ),new Vector3(wallWidth,wallHeight,50f),stone);
        Vector3[] rocks={new Vector3(-15f,-.5f,54f),new Vector3(14f,-.5f,57f),new Vector3(-13f,-.5f,75f),new Vector3(15f,-.5f,75f),new Vector3(0f,-.5f,48f),new Vector3(-5f,-.5f,82f),new Vector3(7f,-.5f,69f)};
        for(int i=0;i<rocks.Length;i++)
        {
            float scale=1.7f+(i%3)*.65f;
            Transform rock=AddArenaSolid(arena,"Arena stone",rocks[i]+Vector3.up*scale*.45f,new Vector3(scale*1.35f,scale,scale),new Color(.30f,.31f,.33f));
            rock.rotation=Quaternion.Euler(i*7f,i*29f,i*11f);
        }
        if(cultistTransform!=null)cultistTransform.position=new Vector3(0f,-.5f,65f);
        if(cultistTransform!=null&&!cultistBossLookAdded)
        {
            cultistBossLookAdded=true;
            Color ember=new Color(.68f,.045f,.055f),black=new Color(.035f,.025f,.045f);
            AddCubePart(cultistTransform,"Cultist boss mantle",new Vector3(0f,1.08f,0f),new Vector3(1.75f,1.1f,1.1f),black);
            AddCubePart(cultistTransform,"Cultist boss sigil",new Vector3(0f,1.24f,.58f),new Vector3(.65f,.7f,.08f),ember);
            AddCubePart(cultistTransform,"Cultist horn L",new Vector3(-.5f,2.52f,0f),new Vector3(.27f,.9f,.3f),ember).localRotation=Quaternion.Euler(0f,0f,24f);
            AddCubePart(cultistTransform,"Cultist horn R",new Vector3(.5f,2.52f,0f),new Vector3(.27f,.9f,.3f),ember).localRotation=Quaternion.Euler(0f,0f,-24f);
        }
    }

    private Transform AddArenaSolid(Transform parent,string name,Vector3 position,Vector3 scale,Color color)
    {
        Transform part=AddCubePart(parent,name,position,scale,color);
        part.gameObject.AddComponent<BoxCollider>();
        return part;
    }

    private void SyncCultistBoss()
    {
        if(!gameplayBuilt)return;
        UpdateCultistQuestText();
        if(lobby.cultistArenaStarted)
        {
            BuildCultistArena();
            if(!cultistArenaWasStarted&&mySlot>=0&&mySlot<5&&gamePlayers.TryGetValue(mySlot,out Transform localRoot)&&localRoot!=null)
            {
                localRoot.position=new Vector3(lobby.posX[mySlot],-.5f,lobby.posZ[mySlot]);
                localRoot.rotation=Quaternion.Euler(0f,lobby.yaw[mySlot],0f);
                cultistArenaWasStarted=true;
            }
            if(cultistTransform!=null)
            {
                cultistTransform.position=new Vector3(lobby.cultistX,-.5f,lobby.cultistZ);
                cultistTransform.rotation=Quaternion.Euler(0f,lobby.cultistYaw,0f);
            }
        }
        if(cultistQuestText!=null&&Camera.main!=null)
        {
            Vector3 direction=Camera.main.transform.position-cultistQuestText.transform.position;
            if(direction.sqrMagnitude>.001f)cultistQuestText.transform.rotation=Quaternion.LookRotation(direction.normalized,Vector3.up)*Quaternion.Euler(0f,180f,0f);
        }
        UpdateCultistQuestText();
    }

    private void DrawCultistBossHealthBar(float s)
    {
        if(!lobby.cultistArenaStarted||lobby.cultistDefeated||cultistTransform==null||lobby.cultistHealth<=0f)return;
        Camera camera=Camera.main;if(camera==null)return;
        Vector3 screen=camera.WorldToScreenPoint(cultistTransform.position+Vector3.up*3.5f);if(screen.z<=0f)return;
        Rect bar=new Rect(screen.x-125*s,Screen.height-screen.y,250*s,16*s);
        GUI.color=new Color(.025f,.02f,.025f,.96f);GUI.DrawTexture(bar,Texture2D.whiteTexture);
        GUI.color=new Color(.83f,.07f,.13f);GUI.DrawTexture(new Rect(bar.x+2*s,bar.y+2*s,(bar.width-4*s)*Mathf.Clamp01(lobby.cultistHealth/100000f),bar.height-4*s),Texture2D.whiteTexture);
        GUI.color=Color.white;GUI.Label(new Rect(bar.x,bar.y-28*s,bar.width,25*s),"КУЛЬТИСТ  ·  "+Mathf.RoundToInt(lobby.cultistHealth).ToString("N0")+" / 100 000",small);
    }

    private bool InSpawnerSquare(Vector3 point,Vector3 center,float halfSize)
    {
        return Mathf.Abs(point.x-center.x)<halfSize&&Mathf.Abs(point.z-center.z)<halfSize;
    }

    private static float PointSegmentDistance(Vector3 point,Vector3 start,Vector3 end)
    {
        Vector3 segment=end-start;
        float lengthSquared=segment.sqrMagnitude;
        if(lengthSquared<.001f)return Vector3.Distance(point,start);
        float t=Mathf.Clamp01(Vector3.Dot(point-start,segment)/lengthSquared);
        return Vector3.Distance(point,start+segment*t);
    }

    private void CreateTrail(Vector3 start,Vector3 end,float width)
    {
        Vector3 direction=end-start;
        Vector3 center=(start+end)*.5f;
        Transform trail=AddCubePart(gameplayMapRoot,"Forest trail",new Vector3(center.x,-.445f,center.z),new Vector3(width,.07f,direction.magnitude),new Color(.43f,.34f,.23f));
        trail.rotation=Quaternion.LookRotation(direction.normalized,Vector3.up);
        Vector3 side=Vector3.Cross(Vector3.up,direction.normalized);
        AddCubePart(gameplayMapRoot,"Trail edge",new Vector3(center.x,-.48f,center.z)-side*width*.5f,new Vector3(.28f,.05f,direction.magnitude),new Color(.29f,.30f,.19f)).rotation=trail.rotation;
        AddCubePart(gameplayMapRoot,"Trail edge",new Vector3(center.x,-.48f,center.z)+side*width*.5f,new Vector3(.28f,.05f,direction.magnitude),new Color(.29f,.30f,.19f)).rotation=trail.rotation;
    }

    private void CreateSpawnerZone(Vector3 center,string label,Color border)
    {
        const float side=34f, thickness=.34f;
        AddCubePart(gameplayMapRoot,label+" zone north",new Vector3(center.x,-.30f,center.z+side*.5f),new Vector3(side,.30f,thickness),border);
        AddCubePart(gameplayMapRoot,label+" zone south",new Vector3(center.x,-.30f,center.z-side*.5f),new Vector3(side,.30f,thickness),border);
        AddCubePart(gameplayMapRoot,label+" zone east",new Vector3(center.x+side*.5f,-.30f,center.z),new Vector3(thickness,.30f,side),border);
        AddCubePart(gameplayMapRoot,label+" zone west",new Vector3(center.x-side*.5f,-.30f,center.z),new Vector3(thickness,.30f,side),border);
        GameObject marker=new GameObject(label+" marker");
        marker.transform.SetParent(gameplayMapRoot,false);
        marker.transform.position=new Vector3(center.x,1.5f,center.z);
        TextMesh text=marker.AddComponent<TextMesh>();
        text.text=label;
        text.anchor=TextAnchor.MiddleCenter;
        text.alignment=TextAlignment.Center;
        text.fontSize=72;
        text.characterSize=.18f;
        text.color=border;
    }

    private void CreateForestTree(float x,float z,float scale,bool conifer)
    {
        Transform tree=new GameObject(conifer?"Forest pine":"Forest broadleaf tree").transform;
        tree.SetParent(gameplayMapRoot,false);
        tree.position=new Vector3(x,-.5f,z);
        float height=UnityEngine.Random.Range(3.2f,5.5f)*scale;
        Color trunk=new Color(.27f,.17f,.09f),leaf=conifer?new Color(.09f,.34f,.17f):new Color(.15f,.46f,.19f);
        AddCubePart(tree,"Trunk",new Vector3(0,height*.40f,0),new Vector3(.62f*scale,height*.82f,.62f*scale),trunk);
        if(conifer)
        {
            for(int tier=0;tier<3;tier++)
            {
                float fraction=.48f+tier*.22f;
                float width=(2.8f-tier*.62f)*scale;
                AddCubePart(tree,"Pine crown",new Vector3(0,height*fraction,0),new Vector3(width,height*.39f,width),Color.Lerp(leaf,new Color(.05f,.24f,.12f),tier*.12f));
            }
        }
        else
        {
            float crownY=height*.83f;
            AddCubePart(tree,"Leaf crown",new Vector3(0,crownY,0),new Vector3(2.65f*scale,2.4f*scale,2.5f*scale),leaf);
            AddCubePart(tree,"Leaf crown side",new Vector3(.72f*scale,crownY-.15f,.12f),new Vector3(1.7f*scale,1.65f*scale,1.75f*scale),new Color(.19f,.51f,.20f));
        }
    }

    private int CountSpawnerUnits(bool goblinSpawner)
    {
        int count=0;
        if(goblinSpawner)
        {
            if(lobby.goblinSpawned&&(lobby.goblinHealth>0f||(goblin!=null&&goblin.dying)))count++;
            if(lobby.goblinWaveUnits!=null)for(int i=0;i<lobby.goblinWaveUnits.Length;i++)if(lobby.goblinWaveUnits[i]!=null&&lobby.goblinWaveUnits[i].active)count++;
        }
        else
        {
            if(lobby.spiderSpawned&&(lobby.spiderHealth>0f||(spider!=null&&spider.dying)))count++;
            if(lobby.spiderWaveUnits!=null)for(int i=0;i<lobby.spiderWaveUnits.Length;i++)if(lobby.spiderWaveUnits[i]!=null&&lobby.spiderWaveUnits[i].active)count++;
        }
        return count;
    }

    private void SpawnSpawnerBatch(bool goblinSpawner,int requested)
    {
        MobUnitState[] units=goblinSpawner?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        Vector3 center=goblinSpawner?GoblinSpawnerCenter:SpiderSpawnerCenter;
        int remaining=Mathf.Max(0,10-CountSpawnerUnits(goblinSpawner));
        int toSpawn=Mathf.Min(requested,remaining);
        for(int made=0;made<toSpawn;made++)
        {
            int index=-1;
            for(int i=0;i<units.Length;i++)if(!units[i].active){index=i;break;}
            if(index<0)break;
            MobUnitState state=units[index];
            state.active=true;
            state.dying=false;
            state.commandSpawned=false;
            state.x=center.x+UnityEngine.Random.Range(-14f,14f);
            state.z=center.z+UnityEngine.Random.Range(-14f,14f);
            Vector3 direction=Vector3.zero-new Vector3(state.x,0f,state.z);
            state.yaw=direction.sqrMagnitude>.001f?Quaternion.LookRotation(direction).eulerAngles.y:180f;
            state.health=goblinSpawner?150f:50f;
            state.deathRemaining=0f;
            state.reward=0;
            state.rewardRemaining=0f;
            state.rewardY=-.5f;
            if(goblinSpawner)goblinWaveAttackTimes[index]=0f;else spiderWaveAttackTimes[index]=0f;
        }
    }

    private void TickSpawnerWaves(float dt,ref bool changed)
    {
        if(lobby.cultistArenaStarted&&!lobby.cultistDefeated)
        {
            TickWaveMobDeaths(lobby.spiderWaveUnits,dt,ref changed);
            TickWaveMobDeaths(lobby.goblinWaveUnits,dt,ref changed);
            return;
        }
        lobby.spiderWaveTimer-=dt;
        lobby.goblinWaveTimer-=dt;
        if(lobby.spiderWaveTimer<=0f)
        {
            lobby.spiderWaveTimer=20f;
            SpawnSpawnerBatch(false,UnityEngine.Random.Range(3,7));
            changed=true;
        }
        if(lobby.goblinWaveTimer<=0f)
        {
            lobby.goblinWaveTimer=20f;
            SpawnSpawnerBatch(true,UnityEngine.Random.Range(3,7));
            changed=true;
        }
        TickWaveMobDeaths(lobby.spiderWaveUnits,dt,ref changed);
        TickWaveMobDeaths(lobby.goblinWaveUnits,dt,ref changed);
    }

    private void TickWaveMobDeaths(MobUnitState[] units,float dt,ref bool changed)
    {
        for(int i=0;i<units.Length;i++)
        {
            MobUnitState unit=units[i];
            if(!unit.active||!unit.dying)continue;
            unit.deathRemaining=Mathf.Max(0f,unit.deathRemaining-dt);
            if(unit.rewardRemaining>0f)unit.rewardRemaining=Mathf.Max(0f,unit.rewardRemaining-dt);
            if(unit.deathRemaining<=0f)unit.active=false;
            changed=true;
        }
    }

    private void TickWaveEnemyAI(bool goblinGroup,float dt,ref bool changed)
    {
        MobUnitState[] units=goblinGroup?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        float[] attackTimes=goblinGroup?goblinWaveAttackTimes:spiderWaveAttackTimes;
        float hitDamage=goblinGroup?100f:15f;
        for(int i=0;i<units.Length;i++)
        {
            MobUnitState unit=units[i];
            if(!unit.active||unit.health<=0f||unit.dying)continue;
            Vector3 position=new Vector3(unit.x,-.5f,unit.z);
            Vector3 zoneCenter=goblinGroup?GoblinSpawnerCenter:SpiderSpawnerCenter;
            Transform target=null;
            int targetSlot=-1;
            bool targetDog=false;
            float closest=float.MaxValue;
            foreach(KeyValuePair<int,Transform> pair in gamePlayers)
            {
                if(pair.Value==null||lobby.dead[pair.Key]||lobby.health[pair.Key]<=0f)continue;
                float distance=FlatDistance(position,pair.Value.position);
                if(unit.commandSpawned?distance>18f:!IsInMobZone(pair.Value.position,zoneCenter))continue;
                if(distance<closest){closest=distance;target=pair.Value;targetSlot=pair.Key;targetDog=false;}
            }
            foreach(KeyValuePair<int,GameObject> pair in companionDogs)
            {
                if(pair.Value==null||lobby.dogHealth[pair.Key]<=0f)continue;
                float distance=FlatDistance(position,pair.Value.transform.position);
                if(unit.commandSpawned?distance>18f:!IsInMobZone(pair.Value.transform.position,zoneCenter))continue;
                if(distance<closest){closest=distance;target=pair.Value.transform;targetSlot=pair.Key;targetDog=true;}
            }
            if(target!=null)
            {
                Vector3 toTarget=target.position-position;
                toTarget.y=0f;
                if(toTarget.sqrMagnitude>.0001f)
                {
                    Vector3 direction=toTarget.normalized;
                    unit.yaw=Quaternion.LookRotation(direction,Vector3.up).eulerAngles.y;
                    if(closest>1.35f)
                    {
                        position+=direction*(2.8f*dt);
                        unit.x=position.x;
                        unit.z=position.z;
                        changed=true;
                    }
                    else if(Time.time>=attackTimes[i])
                    {
                        if(targetDog)
                        {
                            lobby.dogHealth[targetSlot]=Mathf.Max(0f,lobby.dogHealth[targetSlot]-hitDamage);
                            dogCurrentHealth[targetSlot]=lobby.dogHealth[targetSlot];
                            if(lobby.dogHealth[targetSlot]<=0f)SyncCompanionDog(targetSlot);
                        }
                        else
                        {
                            float resistance=GetSlotEffectiveStat(targetSlot,4);
                            float damage=hitDamage*100f/Mathf.Max(1f,100f+resistance);
                            DamagePlayer(targetSlot,damage);
                        }
                        attackTimes[i]=Time.time+.3f;
                        changed=true;
                    }
                }
            }
            for(int slot=0;slot<5;slot++)
            {
                if(!lobby.dogActive[slot]||lobby.dogHealth[slot]<=0f||!companionDogs.TryGetValue(slot,out GameObject dog)||dog==null)continue;
                if(FlatDistance(new Vector3(unit.x,-.5f,unit.z),dog.transform.position)>1.7f||Time.time<dogNextAttackTime[slot])continue;
                float damage=dogAttackDamage.TryGetValue(slot,out float value)?value:15f+SlotBaseStat(slot,0);
                unit.health=Mathf.Max(0f,unit.health-damage);
                dogNextAttackTime[slot]=Time.time+1f/1.5f;
                changed=true;
                if(unit.health<=0f){KillWaveMob(unit,goblinGroup);break;}
            }
        }
    }

    private void DrawTransition()
    {
        if (!transitionActive) return;
        float progress = Mathf.Clamp01((Time.time - transitionStartedAt) / .75f);
        GUI.color = new Color(0, 0, 0, 1f - progress);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        if (progress >= 1f) transitionActive = false;
    }

    private void EnterGameplay()
    {
        if (gameplayBuilt) { page = Page.Gameplay; return; }
        gameplayBuilt = true;
        page = Page.Gameplay;
        EnsureStateArrays();
        gameRoot = new GameObject("FetterHBD gameplay").transform;
        gameRoot.position = Vector3.zero;
        if(menuSceneryRoot!=null)menuSceneryRoot.gameObject.SetActive(false);
        BuildGameplayMap();
        for (int slot = 0; slot < 5; slot++)
        {
            if (string.IsNullOrEmpty(lobby.names[slot])) continue;
            if (lobby.mana[slot] <= 0f) lobby.mana[slot] = SlotBaseStat(slot,1);
            if (lobby.health[slot] <= 0f) lobby.health[slot] = SlotBaseStat(slot,0);
            if (Mathf.Abs(lobby.posX[slot]) < .01f && Mathf.Abs(lobby.posZ[slot]) < .01f)
            {
                lobby.posX[slot] = (slot - 2) * 1.8f;
                lobby.posZ[slot] = 4f;
            }
            Transform root = CreateGameplayPlayer(slot, lobby.characters[slot]);
            root.position = new Vector3(lobby.posX[slot], -.5f, lobby.posZ[slot]);
            root.rotation = Quaternion.Euler(0, lobby.yaw[slot], 0);
            gamePlayers[slot] = root;
            if (root.childCount > 0) walkRigs[slot] = CreateWalkRig(root, root.GetChild(0));
            if (slot == mySlot) localPlayer = root;
        }
        if (isHost && !lobby.spiderSpawned)
        {
            lobby.spiderSpawned = true;
            lobby.spiderX = SpiderSpawnerCenter.x;
            lobby.spiderZ = SpiderSpawnerCenter.z;
            lobby.spiderYaw = Quaternion.LookRotation(Vector3.zero-SpiderSpawnerCenter).eulerAngles.y;
            lobby.spiderHealth = 50f;
        }
        if(isHost&&!lobby.goblinSpawned)
        {
            lobby.goblinSpawned=true;
            lobby.goblinX=GoblinSpawnerCenter.x;
            lobby.goblinZ=GoblinSpawnerCenter.z;
            lobby.goblinYaw=Quaternion.LookRotation(Vector3.zero-GoblinSpawnerCenter).eulerAngles.y;
            lobby.goblinHealth=150f;
        }
        if(isHost&&!lobby.slimeSpawned)
        {
            lobby.slimeSpawned=true;
            lobby.slimeX=SlimeSpawnerCenter.x;
            lobby.slimeZ=SlimeSpawnerCenter.z;
            lobby.slimeYaw=180f;
            lobby.slimeHealth=1000f;
        }
        if(isHost&&CountSpawnerUnits(false)==1)SpawnSpawnerBatch(false,UnityEngine.Random.Range(2,6));
        if(isHost&&CountSpawnerUnits(true)==1)SpawnSpawnerBatch(true,UnityEngine.Random.Range(2,6));
        SyncSpider();
        SyncGoblin();
        SyncSlime();
        SyncWaveMobs();
        SyncPlayerLifeState();
        Camera camera = Camera.main;
        if (camera != null)
        {
            camera.enabled = true;
            camera.cullingMask = ~0 & ~(1 << 30);
            camera.fieldOfView = 62f;
        }
        cameraYaw = localPlayer != null ? localPlayer.eulerAngles.y : 0f;
        if (mySlot >= 0 && mySlot < 5) currentMana = lobby.mana[mySlot];
        cameraPitch = 15f;
        SetStatsVisible(false);
        if (isHost) BroadcastState();
    }

    private Transform CreateGameplayPlayer(int slot, string characterName)
    {
        int characterIndex = Array.IndexOf(CharacterNames, characterName);
        if (characterIndex < 0) characterIndex = 0;
        GameObject prefab = Resources.Load<GameObject>("FBX/" + CharacterModelFiles[characterIndex]);
        Transform player = new GameObject("Player " + (slot + 1) + " · " + characterName).transform;
        player.SetParent(gameRoot, true);
        player.position = new Vector3((slot - 2) * 1.8f, -.5f, 4f);
        if (prefab == null) return player;
        GameObject model = Instantiate(prefab, player);
        model.name = characterName;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return player;
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        if (bounds.size.y > .001f) model.transform.localScale *= 3.3f / bounds.size.y;
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        model.transform.position += player.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return player;
    }

    private WalkRig CreateWalkRig(Transform root, Transform model)
    {
        Animator animator = model.GetComponentInChildren<Animator>();
        Transform[] bones = new Transform[9];
        HumanBodyBones[] humanoidBones =
        {
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg,
            HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
            HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
            HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Head
        };
        string[] boneNames = { "LeftUpperLeg", "LeftLowerLeg", "RightUpperLeg", "RightLowerLeg", "LeftUpperArm", "RightUpperArm", "Hips", "Spine", "Head" };
        for (int i = 0; i < bones.Length; i++)
        {
            if (animator != null && animator.isHuman)
            {
                try { bones[i] = animator.GetBoneTransform(humanoidBones[i]); }
                catch { bones[i] = null; }
            }
            if (bones[i] == null) bones[i] = FindDeepChild(model, boneNames[i]);
        }
        Quaternion[] baseRotations = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++) if (bones[i] != null) baseRotations[i] = bones[i].localRotation;
        return new WalkRig { root = root, model = model, bones = bones, baseRotations = baseRotations, baseModelPosition = model.localPosition, lastRootPosition = root.position };
    }

    private static Transform FindDeepChild(Transform parent, string targetName)
    {
        foreach (Transform child in parent)
        {
            if (child.name == targetName) return child;
            Transform found = FindDeepChild(child, targetName);
            if (found != null) return found;
        }
        return null;
    }

    private void AnimateWalkRigs(bool localMoving)
    {
        foreach (KeyValuePair<int, WalkRig> pair in walkRigs)
        {
            WalkRig rig = pair.Value;
            bool moving = pair.Key == mySlot ? localMoving : (rig.root.position - rig.lastRootPosition).sqrMagnitude > .00002f;
            rig.lastRootPosition = rig.root.position;
            rig.weight = Mathf.MoveTowards(rig.weight, moving ? 1f : 0f, Time.deltaTime * 5.5f);
            if (rig.weight > .001f) rig.phase += Time.deltaTime * 8.5f;
            float swing = Mathf.Sin(rig.phase) * 30f * rig.weight;
            float oppositeSwing = -swing;
            SetBoneRotation(rig, 0, swing, 0, 0);
            SetBoneRotation(rig, 1, Mathf.Max(0, -Mathf.Sin(rig.phase)) * 34f * rig.weight, 0, 0);
            SetBoneRotation(rig, 2, oppositeSwing, 0, 0);
            SetBoneRotation(rig, 3, Mathf.Max(0, Mathf.Sin(rig.phase)) * 34f * rig.weight, 0, 0);
            SetBoneRotation(rig, 4, oppositeSwing * .65f, 0, -3f * rig.weight);
            SetBoneRotation(rig, 5, swing * .65f, 0, 3f * rig.weight);
            SetBoneRotation(rig, 6, 0, 0, Mathf.Sin(rig.phase * 2f) * 2f * rig.weight);
            SetBoneRotation(rig, 7, -2f * rig.weight, 0, 0);
            SetBoneRotation(rig, 8, 0, Mathf.Sin(rig.phase * .5f) * 1.5f * rig.weight, 0);
            rig.model.localPosition = rig.baseModelPosition + Vector3.up * (Mathf.Abs(Mathf.Sin(rig.phase * 2f)) * .045f * rig.weight);
        }
    }

    private static void SetBoneRotation(WalkRig rig, int index, float x, float y, float z)
    {
        if (rig.bones[index] != null) rig.bones[index].localRotation = rig.baseRotations[index] * Quaternion.Euler(x, y, z);
    }

    private void UpdateGameplay()
    {
        for (int i=0;i<abilityCooldowns.Length;i++) abilityCooldowns[i] = Mathf.Max(0f, abilityCooldowns[i] - Time.deltaTime);
        if(mySlot>=0&&mySlot<5&&lobby.dead!=null&&lobby.dead.Length==5&&lobby.dead[mySlot])
        {
            currentHealth=0f;
            if(!isHost)currentMana=lobby.mana[mySlot];
            if(shopOpen) SetShopOpen(false);
            if(inventoryPlacementOpen)SetInventoryPlacementOpen(false);
            if(consoleOpen)SetConsoleOpen(false);
            return;
        }
        Keyboard keyboard = Keyboard.current;
        if(keyboard!=null&&keyboard.backquoteKey.wasPressedThisFrame)
        {
            SetConsoleOpen(!consoleOpen);
            if(consoleOpen)return;
        }
        if(consoleOpen)
        {
            if(keyboard!=null&&keyboard.enterKey.wasPressedThisFrame)SubmitConsoleCommand();
            ApplyNetworkPlayerTransforms();AnimateWalkRigs(false);UpdateGameplayCamera();
            return;
        }
        if(inventoryPlacementOpen)
        {
            ApplyNetworkPlayerTransforms();AnimateWalkRigs(false);UpdateGameplayCamera();
            return;
        }
        if (shopOpen)
        {
            if (keyboard != null && (keyboard.cKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)) SetShopOpen(false);
            ApplyNetworkPlayerTransforms(); AnimateWalkRigs(false); UpdateGameplayCamera();
            return;
        }
        if (keyboard != null && keyboard.cKey.wasPressedThisFrame && IsNearMerchant())
        {
            SetShopOpen(true);
            return;
        }
        if(keyboard!=null&&keyboard.cKey.wasPressedThisFrame&&lobby.questStage>=3&&IsNearCultist())
        {
            InteractWithCultist();
            return;
        }
        if (!isHost)
        {
            currentHealth = Mathf.Clamp(currentHealth + Time.deltaTime,1f,Mathf.Max(1f,GetEffectiveStat(0)));
            currentMana = Mathf.Clamp(currentMana + GetManaRegeneration(mySlot) * Time.deltaTime, 0f, GetEffectiveStat(1));
        }
        else if (mySlot >= 0) { currentHealth = lobby.health[mySlot]; currentMana = lobby.mana[mySlot]; }
        if (keyboard == null) { UpdateStamina(false); ApplyNetworkPlayerTransforms(); AnimateWalkRigs(false); return; }
        if (keyboard.iKey.wasPressedThisFrame) SetStatsVisible(!statsVisible);
        if (keyboard.escapeKey.wasPressedThisFrame && statsVisible) SetStatsVisible(false);
        if (!statsVisible && (selectedCharacter == 0 || selectedCharacter == 2 || selectedCharacter == 3))
        {
            if (keyboard.qKey.wasPressedThisFrame) TryUseAbility(0);
            if (keyboard.eKey.wasPressedThisFrame) TryUseAbility(2);
            if (keyboard.rKey.wasPressedThisFrame) TryUseAbility(3);
        }
        Mouse abilityMouse = Mouse.current;
        if (!statsVisible && (selectedCharacter == 0 || selectedCharacter == 2 || selectedCharacter == 3) && abilityMouse != null && abilityMouse.rightButton.wasPressedThisFrame)
            TryUseAbility(1);
        if (targetSelectionMode)
        {
            if (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame) SelectShieldTarget(0);
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) SelectShieldTarget(1);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) SelectShieldTarget(2);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) SelectShieldTarget(3);
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) SelectShieldTarget(4);
        }
        if (statsVisible)
        {
            UpdateStamina(false);
            ApplyNetworkPlayerTransforms(); AnimateWalkRigs(false); UpdateGameplayCamera(); return;
        }

        Mouse mouse = Mouse.current;
        if(mouse!=null)
        {
            Vector2 look=mouse.delta.ReadValue();
            cameraYaw+=look.x*.12f;
            cameraPitch=Mathf.Clamp(cameraPitch-look.y*.10f,8f,55f);
        }
        if (mouse != null && mouse.leftButton.wasPressedThisFrame) TriggerBasicAttack();
        if (localPlayer == null) return;

        Vector3 forward = Quaternion.Euler(0, cameraYaw, 0) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0, cameraYaw, 0) * Vector3.right;
        Vector3 movement = Vector3.zero;
        if (keyboard.wKey.isPressed) movement += forward;
        if (keyboard.sKey.isPressed) movement -= forward;
        if (keyboard.dKey.isPressed) movement += right;
        if (keyboard.aKey.isPressed) movement -= right;
        bool moving = movement.sqrMagnitude > .001f;
        bool shiftHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        bool sprinting = moving && shiftHeld && !staminaExhausted && currentStamina > 0f;
        UpdateStamina(sprinting);
        if (moving)
        {
            movement.Normalize();
            float speed = Mathf.Max(.1f, GetEffectiveStat(6) / 100f * (sprinting ? 7f : 4f));
            localPlayer.position += movement * speed * Time.deltaTime;
            if(lobby.cultistArenaStarted)
            {
                Vector3 arenaPosition=localPlayer.position;
                arenaPosition.x=Mathf.Clamp(arenaPosition.x,-23.9f,23.9f);
                arenaPosition.z=Mathf.Clamp(arenaPosition.z,41.1f,88.9f);
                localPlayer.position=arenaPosition;
            }
            Quaternion desiredRotation = Quaternion.LookRotation(movement, Vector3.up);
            localPlayer.rotation = Quaternion.Slerp(localPlayer.rotation, desiredRotation, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
        UpdateGameplayCamera();
        ApplyNetworkPlayerTransforms();
        AnimateWalkRigs(moving);

        movementSendTimer += Time.deltaTime;
        if (movementSendTimer >= .1f)
        {
            movementSendTimer = 0f;
            if (mySlot >= 0 && mySlot < 5)
            {
                lobby.posX[mySlot] = localPlayer.position.x;
                lobby.posZ[mySlot] = localPlayer.position.z;
                lobby.yaw[mySlot] = localPlayer.eulerAngles.y;
                string payload = string.Join("|", "MOVE", localPlayer.position.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture), localPlayer.position.z.ToString("R", System.Globalization.CultureInfo.InvariantCulture), localPlayer.eulerAngles.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                if (isHost) BroadcastState(); else SendToHost(payload);
            }
        }
    }

    private void UpdateStamina(bool sprinting)
    {
        if (staminaExhausted)
        {
            if (Time.time < sprintCooldownUntil) return;
            currentStamina = Mathf.Min(100f, currentStamina + 22f * Time.deltaTime);
            if (currentStamina >= 20f) staminaExhausted = false;
            return;
        }
        if (sprinting)
        {
            currentStamina = Mathf.Max(0f, currentStamina - 30f * Time.deltaTime);
            if (currentStamina <= 0f)
            {
                staminaExhausted = true;
                sprintCooldownUntil = Time.time + 2.5f;
            }
        }
        else if (Time.time >= sprintCooldownUntil)
            currentStamina = Mathf.Min(100f, currentStamina + 22f * Time.deltaTime);
    }

    private void UpdateGameplayCamera()
    {
        Camera camera = Camera.main;
        if (camera == null || localPlayer == null) return;
        Quaternion orbit = Quaternion.Euler(cameraPitch, cameraYaw, 0);
        Vector3 flatForward = Quaternion.Euler(0, cameraYaw, 0) * Vector3.forward;
        Vector3 target = localPlayer.position + Vector3.up * 1.55f;
        Vector3 desiredPosition = target + orbit * Vector3.back * 7.2f;
        camera.transform.position = Vector3.Lerp(camera.transform.position, desiredPosition, 1f - Mathf.Exp(-5f * Time.deltaTime));
        camera.transform.LookAt(target + flatForward * 3.2f + Vector3.up * .15f);
    }

    private void SetStatsVisible(bool visible)
    {
        statsVisible = visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void EnsureStateArrays()
    {
        if(lobby.inventoryItems==null||lobby.inventoryItems.Length!=30)
        {
            lobby.inventoryItems=new int[30];
            for(int i=0;i<lobby.inventoryItems.Length;i++)lobby.inventoryItems[i]=-1;
        }
        if(lobby.inventoryUpgraded==null||lobby.inventoryUpgraded.Length!=30)lobby.inventoryUpgraded=new bool[30];
        if(lobby.pendingItem==null||lobby.pendingItem.Length!=5)lobby.pendingItem=new int[]{-1,-1,-1,-1,-1};
        if (lobby.posX == null || lobby.posX.Length != 5) lobby.posX = new float[5];
        if (lobby.posZ == null || lobby.posZ.Length != 5) lobby.posZ = new float[5];
        if (lobby.yaw == null || lobby.yaw.Length != 5) lobby.yaw = new float[5];
        if (lobby.mana == null || lobby.mana.Length != 5) lobby.mana = new float[5];
        if (lobby.health == null || lobby.health.Length != 5) lobby.health = new float[5];
        if (lobby.dead == null || lobby.dead.Length != 5) lobby.dead = new bool[5];
        if (lobby.respawnRemaining == null || lobby.respawnRemaining.Length != 5) lobby.respawnRemaining = new float[5];
        if (lobby.shieldRemaining == null || lobby.shieldRemaining.Length != 5) lobby.shieldRemaining = new float[5];
        if (lobby.revealRemaining == null || lobby.revealRemaining.Length != 5) lobby.revealRemaining = new float[5];
        if (lobby.transformRemaining == null || lobby.transformRemaining.Length != 5) lobby.transformRemaining = new float[5];
        if (lobby.lvBananaRemaining == null || lobby.lvBananaRemaining.Length != 5) lobby.lvBananaRemaining = new float[5];
        if (lobby.lvInvisibleRemaining == null || lobby.lvInvisibleRemaining.Length != 5) lobby.lvInvisibleRemaining = new float[5];
        if (lobby.dogActive == null || lobby.dogActive.Length != 5) lobby.dogActive = new bool[5];
        if (lobby.dogRemaining == null || lobby.dogRemaining.Length != 5) lobby.dogRemaining = new float[5];
        if (lobby.dogHealth == null || lobby.dogHealth.Length != 5) lobby.dogHealth = new float[5];
        if (lobby.attackSequence == null || lobby.attackSequence.Length != 5) lobby.attackSequence = new int[5];
        if (lobby.attackDirX == null || lobby.attackDirX.Length != 5) lobby.attackDirX = new float[5];
        if (lobby.attackDirY == null || lobby.attackDirY.Length != 5) lobby.attackDirY = new float[5];
        if (lobby.attackDirZ == null || lobby.attackDirZ.Length != 5) lobby.attackDirZ = new float[5];
        if (lobby.slimeTargetedPlayers == null || lobby.slimeTargetedPlayers.Length != 5) lobby.slimeTargetedPlayers = new bool[5];
        if (lobby.slimeTargetX == null || lobby.slimeTargetX.Length != 5) lobby.slimeTargetX = new float[5];
        if (lobby.slimeTargetZ == null || lobby.slimeTargetZ.Length != 5) lobby.slimeTargetZ = new float[5];
        if(lobby.spiderWaveUnits==null||lobby.spiderWaveUnits.Length!=10)lobby.spiderWaveUnits=new MobUnitState[10];
        if(lobby.goblinWaveUnits==null||lobby.goblinWaveUnits.Length!=10)lobby.goblinWaveUnits=new MobUnitState[10];
        if(lobby.cultistTargetedPlayers==null||lobby.cultistTargetedPlayers.Length!=5)lobby.cultistTargetedPlayers=new bool[5];
        if(lobby.cultistTargetX==null||lobby.cultistTargetX.Length!=5)lobby.cultistTargetX=new float[5];
        if(lobby.cultistTargetZ==null||lobby.cultistTargetZ.Length!=5)lobby.cultistTargetZ=new float[5];
        if(lobby.fetterInvulnerableRemaining==null||lobby.fetterInvulnerableRemaining.Length!=5)lobby.fetterInvulnerableRemaining=new float[5];
        if(lobby.fetterPermanentAttack==null||lobby.fetterPermanentAttack.Length!=5)lobby.fetterPermanentAttack=new int[5];
        if(lobby.fetterPermanentCooldown==null||lobby.fetterPermanentCooldown.Length!=5)lobby.fetterPermanentCooldown=new int[5];
        if(lobby.fetterPermanentResistance==null||lobby.fetterPermanentResistance.Length!=5)lobby.fetterPermanentResistance=new int[5];
        if(lobby.fetterConversionBonus==null||lobby.fetterConversionBonus.Length!=5)lobby.fetterConversionBonus=new int[5];
        for(int i=0;i<10;i++)
        {
            if(lobby.spiderWaveUnits[i]==null)lobby.spiderWaveUnits[i]=new MobUnitState();
            if(lobby.goblinWaveUnits[i]==null)lobby.goblinWaveUnits[i]=new MobUnitState();
        }
    }

    private void TickHostCombatState()
    {
        float dt = Time.deltaTime;
        bool changed = false;
        for (int i=0;i<5;i++)
        {
            if (string.IsNullOrEmpty(lobby.names[i])) continue;
            if(lobby.dead[i])continue;
            if(lobby.fetterInvulnerableRemaining[i]>0f){lobby.fetterInvulnerableRemaining[i]=Mathf.Max(0f,lobby.fetterInvulnerableRemaining[i]-dt);changed=true;}
            if(lobby.health[i]<=0f)
            {
                MarkPlayerDead(i);
                changed=true;
                continue;
            }
            float oldMana = lobby.mana[i], oldHealth = lobby.health[i];
            lobby.mana[i] = Mathf.Clamp(lobby.mana[i] + GetManaRegeneration(i) * dt, 0f, SlotBaseStat(i,1));
            lobby.health[i] = Mathf.Clamp(lobby.health[i] + dt,1f,Mathf.Max(1f,SlotBaseStat(i,0)));
            changed |= Mathf.Abs(oldMana-lobby.mana[i])>.001f || Mathf.Abs(oldHealth-lobby.health[i])>.001f;
            if (lobby.shieldRemaining[i] > 0) { lobby.shieldRemaining[i] = Mathf.Max(0,lobby.shieldRemaining[i]-dt); changed = true; }
            if (lobby.revealRemaining[i] > 0) { lobby.revealRemaining[i] = Mathf.Max(0,lobby.revealRemaining[i]-dt); changed = true; }
            if (lobby.lvBananaRemaining[i] > 0)
            {
                lobby.lvBananaRemaining[i] = Mathf.Max(0f, lobby.lvBananaRemaining[i]-dt); changed = true;
                if (lobby.lvBananaRemaining[i] <= 0f) RemoveLVBananas(i);
            }
            if (lobby.lvInvisibleRemaining[i] > 0)
            {
                lobby.lvInvisibleRemaining[i] = Mathf.Max(0f, lobby.lvInvisibleRemaining[i]-dt); changed = true;
                if (lobby.lvInvisibleRemaining[i] <= 0f)
                {
                    lobby.health[i] = LVStats[0];
                    lobby.mana[i] = LVStats[1];
                    SyncLVInvisibility(i);
                }
            }
            if (lobby.transformRemaining[i] > 0)
            {
                lobby.transformRemaining[i] = Mathf.Max(0,lobby.transformRemaining[i]-dt); changed = true;
                SyncTransformation(i);
            }
            if (lobby.dogRemaining[i] > 0)
            {
                lobby.dogRemaining[i] = Mathf.Max(0,lobby.dogRemaining[i]-dt); changed = true;
                if (lobby.dogRemaining[i] <= 0) { lobby.dogActive[i] = false; SyncCompanionDog(i); }
            }
        }
        if (lobby.spiderSpawned && lobby.spiderHealth > 0f)
        {
            SyncSpider();
            Transform target = null;
            int targetSlot = -1;
            bool targetIsDog = false;
            float closest = float.MaxValue;
            foreach (KeyValuePair<int,Transform> pair in gamePlayers)
            {
                if (pair.Value == null || lobby.health[pair.Key] <= 0f || !IsInMobZone(pair.Value.position,SpiderSpawnerCenter)) continue;
                float distance = FlatDistance(spider.root.position, pair.Value.position);
                if (distance < closest) { closest = distance; target = pair.Value; targetSlot = pair.Key; }
            }
            foreach (KeyValuePair<int,GameObject> pair in companionDogs)
            {
                if (pair.Value == null || !lobby.dogActive[pair.Key] || lobby.dogHealth[pair.Key] <= 0f || !IsInMobZone(pair.Value.transform.position,SpiderSpawnerCenter)) continue;
                float distance = FlatDistance(spider.root.position, pair.Value.transform.position);
                if (distance < closest) { closest = distance; target = pair.Value.transform; targetSlot = pair.Key; targetIsDog = true; }
            }
            if (target != null)
            {
                Vector3 toTarget = target.position - spider.root.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > .0001f)
                {
                    lobby.spiderYaw = Quaternion.LookRotation(toTarget.normalized, Vector3.up).eulerAngles.y;
                    if (closest > 1.35f)
                    {
                        Vector3 next = spider.root.position + toTarget.normalized * (2.8f * dt);
                        lobby.spiderX = next.x;
                        lobby.spiderZ = next.z;
                        changed = true;
                    }
                    else if (Time.time >= spiderNextAttackTime)
                    {
                        float resistance = targetIsDog ? 0f : GetSlotEffectiveStat(targetSlot, 4);
                        float damage = 15f * 100f / Mathf.Max(1f, 100f + resistance);
                        if (!targetIsDog)
                        {
                            int targetCharacter = Array.IndexOf(CharacterNames, lobby.characters[targetSlot]);
                            if (targetCharacter == 2 && lobby.lvInvisibleRemaining[targetSlot] > 0f)
                            {
                                spiderNextAttackTime = Time.time + 30f / 100f;
                            }
                            else
                            {
                                if (targetCharacter == 2 && lobby.shieldRemaining[targetSlot] > 0f) damage *= .4f;
                                DamagePlayer(targetSlot, damage);
                            }
                        }
                        else
                        {
                            lobby.dogHealth[targetSlot] = Mathf.Max(0f, lobby.dogHealth[targetSlot] - damage);
                            dogCurrentHealth[targetSlot] = lobby.dogHealth[targetSlot];
                            if (lobby.dogHealth[targetSlot] <= 0f) SyncCompanionDog(targetSlot);
                        }

                        spiderNextAttackTime = Time.time + 30f / 100f;
                        changed = true;
                    }
                }
            }
            SyncSpider();
            for (int slot = 0; slot < 5; slot++)
            {
                if (!lobby.dogActive[slot] || !gamePlayers.TryGetValue(slot, out Transform owner) || owner == null) continue;
                if (!companionDogs.TryGetValue(slot, out GameObject dog) || dog == null || lobby.dogHealth[slot] <= 0f) continue;
                if (!IsInMobZone(dog.transform.position,SpiderSpawnerCenter) || FlatDistance(dog.transform.position, spider.root.position) > 1.7f || Time.time < dogNextAttackTime[slot]) continue;
                float dogDamage = dogAttackDamage.TryGetValue(slot, out float value) ? value : 15f + SlotBaseStat(slot,0);
                lobby.spiderHealth = Mathf.Max(0f, lobby.spiderHealth - dogDamage);
                dogNextAttackTime[slot] = Time.time + 1f/1.5f;
                changed = true;
                if (lobby.spiderHealth <= 0f) break;
            }
            for (int slot = 0; slot < 5; slot++)
            {
                if (lobby.lvBananaRemaining[slot] <= 0f || lobby.lvInvisibleRemaining[slot] > 0f) continue;
                if (!gamePlayers.TryGetValue(slot, out Transform owner) || owner == null) continue;
                if (FlatDistance(owner.position, spider.root.position) > 8.75f || Time.time < lvBananaNextAttackTime[slot]) continue;
                lobby.spiderHealth = Mathf.Max(0f, lobby.spiderHealth - LVStats[2]);
                lvBananaNextAttackTime[slot] = Time.time + 1f / 1.5f;
                changed = true;
            }
            if (lobby.spiderHealth <= 0f) BeginSpiderDeath();
        }
        TickSpawnerWaves(dt,ref changed);
        TickWaveEnemyAI(false,dt,ref changed);
        TickWaveEnemyAI(true,dt,ref changed);
        if(lobby.goblinSpawned&&lobby.goblinHealth>0f)
        {
            SyncGoblin();
            Transform target=null;
            int targetSlot=-1;
            bool targetIsDog=false;
            float closest=float.MaxValue;
            foreach(KeyValuePair<int,Transform> pair in gamePlayers)
            {
                if(pair.Value==null||lobby.health[pair.Key]<=0f||!IsInMobZone(pair.Value.position,GoblinSpawnerCenter))continue;
                float distance=FlatDistance(goblin.root.position,pair.Value.position);
                if(distance<closest){closest=distance;target=pair.Value;targetSlot=pair.Key;targetIsDog=false;}
            }
            foreach(KeyValuePair<int,GameObject> pair in companionDogs)
            {
                if(pair.Value==null||!lobby.dogActive[pair.Key]||lobby.dogHealth[pair.Key]<=0f||!IsInMobZone(pair.Value.transform.position,GoblinSpawnerCenter))continue;
                float distance=FlatDistance(goblin.root.position,pair.Value.transform.position);
                if(distance<closest){closest=distance;target=pair.Value.transform;targetSlot=pair.Key;targetIsDog=true;}
            }
            if(target!=null)
            {
                Vector3 toTarget=target.position-goblin.root.position;
                toTarget.y=0f;
                if(toTarget.sqrMagnitude>.0001f)
                {
                    lobby.goblinYaw=Quaternion.LookRotation(toTarget.normalized,Vector3.up).eulerAngles.y;
                    if(closest>1.35f)
                    {
                        Vector3 next=goblin.root.position+toTarget.normalized*(2.8f*dt);
                        lobby.goblinX=next.x;
                        lobby.goblinZ=next.z;
                        changed=true;
                    }
                    else if(Time.time>=goblinNextAttackTime)
                    {
                        float resistance=targetIsDog?0f:GetSlotEffectiveStat(targetSlot,4);
                        float damage=100f*100f/Mathf.Max(1f,100f+resistance);
                        if(targetIsDog)
                        {
                            lobby.dogHealth[targetSlot]=Mathf.Max(0f,lobby.dogHealth[targetSlot]-damage);
                            dogCurrentHealth[targetSlot]=lobby.dogHealth[targetSlot];
                            if(lobby.dogHealth[targetSlot]<=0f)SyncCompanionDog(targetSlot);
                        }
                        else DamagePlayer(targetSlot,damage);
                        goblinNextAttackTime=Time.time+30f/100f;
                        changed=true;
                    }
                }
            }
            SyncGoblin();
            for(int slot=0;slot<5;slot++)
            {
                if(!lobby.dogActive[slot]||!companionDogs.TryGetValue(slot,out GameObject dog)||dog==null||lobby.dogHealth[slot]<=0f)continue;
                if(!IsInMobZone(dog.transform.position,GoblinSpawnerCenter)||FlatDistance(dog.transform.position,goblin.root.position)>1.7f||Time.time<dogNextAttackTime[slot])continue;
                float dogDamage=dogAttackDamage.TryGetValue(slot,out float value)?value:15f+SlotBaseStat(slot,0);
                lobby.goblinHealth=Mathf.Max(0f,lobby.goblinHealth-dogDamage);
                dogNextAttackTime[slot]=Time.time+1f/1.5f;
                changed=true;
                if(lobby.goblinHealth<=0f)break;
            }
            if(lobby.goblinHealth<=0f)BeginGoblinDeath();
        }
        TickSlimeAttack(dt,ref changed);
        TickCultistBoss(dt,ref changed);
        TickSlimeRespawn(dt,ref changed);
        if (lobby.teamBuffRemaining > 0)
        {
            lobby.teamBuffRemaining = Mathf.Max(0,lobby.teamBuffRemaining-dt); changed = true;
            if(lobby.teamBuffRemaining<=0)
                foreach(int owner in new List<int>(dogAttackDamage.Keys)) dogAttackDamage[owner]=15f+(dogMaximumHealth[owner]-50f)*2f;
        }
        if (lobby.spiderRewardRemaining > 0f)
        {
            lobby.spiderRewardRemaining = Mathf.Max(0f, lobby.spiderRewardRemaining-dt);
            changed = true;
        }
        if(lobby.goblinRewardRemaining>0f)
        {
            lobby.goblinRewardRemaining=Mathf.Max(0f,lobby.goblinRewardRemaining-dt);
            changed=true;
        }
        if(lobby.slimeRewardRemaining>0f)
        {
            lobby.slimeRewardRemaining=Mathf.Max(0f,lobby.slimeRewardRemaining-dt);
            changed=true;
        }
        UpdatePlayerRespawns(dt,ref changed);
        SyncPlayerLifeState();
        SyncAuraObjects();
        if (mySlot >= 0) { currentMana = lobby.mana[mySlot]; currentHealth = lobby.health[mySlot]; }
        hostCombatBroadcastTimer += dt;
        if (hostCombatBroadcastTimer >= .15f && changed) { hostCombatBroadcastTimer = 0; BroadcastState(); }
    }

    private void MarkPlayerDead(int slot)
    {
        if(slot<0||slot>=5||lobby.dead[slot])return;
        lobby.dead[slot]=true;
        lobby.health[slot]=0f;
        lobby.respawnRemaining[slot]=15f;
        if(gamePlayers.TryGetValue(slot,out Transform player)&&player!=null)player.gameObject.SetActive(false);
        if(slot==mySlot)currentHealth=0f;
    }

    private void DamagePlayer(int slot,float damage)
    {
        if(slot<0||slot>=5||lobby.dead[slot]||damage<=0f)return;
        if(lobby.fetterInvulnerableRemaining!=null&&lobby.fetterInvulnerableRemaining.Length==5&&lobby.fetterInvulnerableRemaining[slot]>0f)return;
        float remaining=lobby.health[slot]-damage;
        lobby.health[slot]=remaining<=0f?remaining:Mathf.Max(1f,remaining);
    }

    private void UpdatePlayerRespawns(float dt,ref bool changed)
    {
        int occupied=0,alive=0;
        for(int slot=0;slot<5;slot++)
        {
            if(string.IsNullOrEmpty(lobby.names[slot]))continue;
            occupied++;
            if(!lobby.dead[slot]&&lobby.health[slot]>0f)alive++;
            else if(!lobby.dead[slot]&&lobby.health[slot]<=0f){MarkPlayerDead(slot);changed=true;}
        }
        if(occupied==0)return;
        if(alive==0)
        {
            if(!lobby.teamWipeActive)
            {
                lobby.teamWipeActive=true;
                lobby.teamWipeRemaining=15f;
                for(int slot=0;slot<5;slot++)if(lobby.dead[slot])lobby.respawnRemaining[slot]=15f;
                changed=true;
            }
            else
            {
                lobby.teamWipeRemaining=Mathf.Max(0f,lobby.teamWipeRemaining-dt);
                for(int slot=0;slot<5;slot++)if(lobby.dead[slot])lobby.respawnRemaining[slot]=lobby.teamWipeRemaining;
                changed=true;
                if(lobby.teamWipeRemaining<=0f)
                {
                    int count=0;
                    for(int i=0;i<5;i++)if(!string.IsNullOrEmpty(lobby.names[i]))count++;
                    for(int slot=0;slot<5;slot++)
                    {
                        if(string.IsNullOrEmpty(lobby.names[slot]))continue;
                        RespawnPlayerAt(slot,new Vector3((slot-(count-1)*.5f)*2.2f,-.5f,4f));
                    }
                    lobby.teamWipeActive=false;
                    lobby.teamWipeRemaining=0f;
                    changed=true;
                }
            }
            return;
        }
        if(lobby.teamWipeActive)
        {
            lobby.teamWipeActive=false;
            lobby.teamWipeRemaining=0f;
            changed=true;
        }
        for(int slot=0;slot<5;slot++)
        {
            if(!lobby.dead[slot])continue;
            lobby.respawnRemaining[slot]=Mathf.Max(0f,lobby.respawnRemaining[slot]-dt);
            changed=true;
            if(lobby.respawnRemaining[slot]<=0f)
            {
                Transform nearest=null;
                float nearestDistance=float.MaxValue;
                foreach(KeyValuePair<int,Transform> pair in gamePlayers)
                {
                    if(pair.Key==slot||pair.Value==null||lobby.dead[pair.Key]||lobby.health[pair.Key]<=0f)continue;
                    float distance=FlatDistance(pair.Value.position,new Vector3(lobby.posX[slot],-.5f,lobby.posZ[slot]));
                    if(distance<nearestDistance){nearestDistance=distance;nearest=pair.Value;}
                }
                Vector3 spawn=nearest!=null?nearest.position+nearest.right*((slot%2==0?1f:-1f)*2.5f)+nearest.forward*1.5f:new Vector3(0f,-.5f,4f);
                spawn.y=-.5f;
                RespawnPlayerAt(slot,spawn);
            }
        }
    }

    private void RespawnPlayerAt(int slot,Vector3 position)
    {
        lobby.dead[slot]=false;
        lobby.respawnRemaining[slot]=0f;
        lobby.health[slot]=Mathf.Max(1f,SlotBaseStat(slot,0));
        lobby.posX[slot]=position.x;
        lobby.posZ[slot]=position.z;
        lobby.yaw[slot]=0f;
    }

    private void TickSlimeAttack(float dt,ref bool changed)
    {
        if(!lobby.slimeSpawned||lobby.slimeHealth<=0f)return;
        SyncSlime();
        if(lobby.slimeWarningRemaining<=0f&&lobby.slimeStrikeRemaining<=0f)
        {
            Transform nearestPlayer=null;
            float nearestDistance=float.MaxValue;
            foreach(KeyValuePair<int,Transform> pair in gamePlayers)
            {
                if(pair.Value==null||lobby.health[pair.Key]<=0f)continue;
                float distance=FlatDistance(slime.root.position,pair.Value.position);
                if(lobby.slimeCommandSpawned?distance>18f:!IsInMobZone(pair.Value.position,SlimeSpawnerCenter))continue;
                if(distance<nearestDistance){nearestDistance=distance;nearestPlayer=pair.Value;}
            }
            if(nearestPlayer!=null&&nearestDistance>12f)
            {
                Vector3 direction=nearestPlayer.position-slime.root.position;
                direction.y=0f;
                if(direction.sqrMagnitude>.0001f)
                {
                    direction.Normalize();
                    Vector3 next=slime.root.position+direction*(1.7f*dt);
                    lobby.slimeX=next.x;
                    lobby.slimeZ=next.z;
                    lobby.slimeYaw=Quaternion.LookRotation(direction,Vector3.up).eulerAngles.y;
                    changed=true;
                }
            }
        }
        if(lobby.slimeStrikeRemaining>0f)
        {
            lobby.slimeStrikeRemaining=Mathf.Max(0f,lobby.slimeStrikeRemaining-dt);
            if(lobby.slimeStrikeRemaining<=0f)
            {
                for(int i=0;i<5;i++)lobby.slimeTargetedPlayers[i]=false;
            }
            changed=true;
        }
        if(lobby.slimeWarningRemaining>0f)
        {
            lobby.slimeWarningRemaining=Mathf.Max(0f,lobby.slimeWarningRemaining-dt);
            changed=true;
            if(lobby.slimeWarningRemaining<=0f)
            {
                for(int slot=0;slot<5;slot++)
                {
                    if(!lobby.slimeTargetedPlayers[slot]||lobby.health[slot]<=0f||!gamePlayers.TryGetValue(slot,out Transform player)||player==null)continue;
                    Vector3 marked=new Vector3(lobby.slimeTargetX[slot],player.position.y,lobby.slimeTargetZ[slot]);
                    if(FlatDistance(player.position,marked)>1.8f)continue;
                    float resistance=GetSlotEffectiveStat(slot,4);
                    float damage=500f*100f/Mathf.Max(1f,100f+resistance);
                    DamagePlayer(slot,damage);
                }
                lobby.slimeStrikeRemaining=.6f;
                lobby.slimeAttackCooldownRemaining=2.5f;
            }
        }
        else if(lobby.slimeAttackCooldownRemaining>0f)
        {
            lobby.slimeAttackCooldownRemaining=Mathf.Max(0f,lobby.slimeAttackCooldownRemaining-dt);
            changed=true;
        }
        if(lobby.slimeWarningRemaining<=0f&&lobby.slimeStrikeRemaining<=0f&&lobby.slimeAttackCooldownRemaining<=0f)
        {
            bool anyTarget=false;
            for(int slot=0;slot<5;slot++)
            {
                lobby.slimeTargetedPlayers[slot]=false;
                if(string.IsNullOrEmpty(lobby.names[slot])||lobby.health[slot]<=0f||!gamePlayers.TryGetValue(slot,out Transform player)||player==null)continue;
                if(lobby.slimeCommandSpawned?FlatDistance(slime.root.position,player.position)>18f:!IsInMobZone(player.position,SlimeSpawnerCenter))continue;
                if(FlatDistance(slime.root.position,player.position)>12f)continue;
                lobby.slimeTargetedPlayers[slot]=true;
                lobby.slimeTargetX[slot]=player.position.x;
                lobby.slimeTargetZ[slot]=player.position.z;
                anyTarget=true;
            }
            if(anyTarget)
            {
                lobby.slimeWarningRemaining=2f;
                changed=true;
            }
        }
        if(lobby.slimeHealth>0f)
        {
            for(int slot=0;slot<5;slot++)
            {
                if(!lobby.dogActive[slot]||lobby.dogHealth[slot]<=0f||!companionDogs.TryGetValue(slot,out GameObject dog)||dog==null)continue;
                if(lobby.slimeCommandSpawned?FlatDistance(slime.root.position,dog.transform.position)>18f:!IsInMobZone(dog.transform.position,SlimeSpawnerCenter))continue;
                if(FlatDistance(dog.transform.position,slime.root.position)>2.1f||Time.time<dogNextAttackTime[slot])continue;
                float dogDamage=dogAttackDamage.TryGetValue(slot,out float value)?value:15f+SlotBaseStat(slot,0);
                lobby.slimeHealth=Mathf.Max(0f,lobby.slimeHealth-dogDamage);
                dogNextAttackTime[slot]=Time.time+1f/1.5f;
                changed=true;
                if(lobby.slimeHealth<=0f){BeginSlimeDeath();break;}
            }
        }
    }

    private void TickCultistBoss(float dt,ref bool changed)
    {
        if(!lobby.cultistArenaStarted||lobby.cultistDefeated||lobby.cultistHealth<=0f)return;
        lobby.cultistAttackCooldown=Mathf.Max(0f,lobby.cultistAttackCooldown-dt);
        if(lobby.cultistWarningRemaining>0f)
        {
            lobby.cultistWarningRemaining=Mathf.Max(0f,lobby.cultistWarningRemaining-dt);changed=true;
            if(lobby.cultistWarningRemaining<=0f)
            {
                lobby.cultistStrikeRemaining=.6f;
                for(int slot=0;slot<5;slot++)
                {
                    if(!lobby.cultistTargetedPlayers[slot]||lobby.dead[slot]||!gamePlayers.TryGetValue(slot,out Transform player)||player==null)continue;
                    Vector3 marker=new Vector3(lobby.cultistTargetX[slot],-.5f,lobby.cultistTargetZ[slot]);
                    if(FlatDistance(player.position,marker)<=1.9f)
                    {
                        float resistance=GetSlotEffectiveStat(slot,4);
                        DamagePlayer(slot,500f*100f/Mathf.Max(1f,100f+resistance));
                    }
                }
            }
        }
        else if(lobby.cultistStrikeRemaining>0f)
        {
            lobby.cultistStrikeRemaining=Mathf.Max(0f,lobby.cultistStrikeRemaining-dt);changed=true;
            if(lobby.cultistStrikeRemaining<=0f)for(int slot=0;slot<5;slot++)lobby.cultistTargetedPlayers[slot]=false;
        }
        if(lobby.cultistWarningRemaining<=0f&&lobby.cultistStrikeRemaining<=0f&&lobby.cultistAttackCooldown<=0f)
        {
            int attack=lobby.cultistAttackIndex%3;lobby.cultistAttackIndex=(lobby.cultistAttackIndex+1)%3;
            if(attack==0)SpawnCultistMinions(false,10);
            else if(attack==2)SpawnCultistMinions(true,5);
            else
            {
                bool any=false;
                for(int slot=0;slot<5;slot++)
                {
                    lobby.cultistTargetedPlayers[slot]=false;
                    if(lobby.dead[slot]||lobby.health[slot]<=0f||!gamePlayers.TryGetValue(slot,out Transform player)||player==null||FlatDistance(player.position,cultistTransform.position)>15f)continue;
                    lobby.cultistTargetedPlayers[slot]=true;
                    lobby.cultistTargetX[slot]=player.position.x;lobby.cultistTargetZ[slot]=player.position.z;any=true;
                }
                if(any)lobby.cultistWarningRemaining=2f;
            }
            lobby.cultistAttackCooldown=6f;changed=true;
        }
        for(int slot=0;slot<5;slot++)
        {
            if(lobby.dogActive[slot]&&lobby.dogHealth[slot]>0f&&companionDogs.TryGetValue(slot,out GameObject dog)&&dog!=null&&
               FlatDistance(dog.transform.position,cultistTransform.position)<=2.2f&&Time.time>=dogNextAttackTime[slot])
            {
                float damage=dogAttackDamage.TryGetValue(slot,out float dogValue)?dogValue:15f+SlotBaseStat(slot,0);
                lobby.cultistHealth=Mathf.Max(0f,lobby.cultistHealth-damage);dogNextAttackTime[slot]=Time.time+1f/1.5f;changed=true;
            }
            if(lobby.lvBananaRemaining[slot]>0f&&lobby.lvInvisibleRemaining[slot]<=0f&&gamePlayers.TryGetValue(slot,out Transform owner)&&owner!=null&&
               FlatDistance(owner.position,cultistTransform.position)<=8.75f&&Time.time>=lvBananaNextAttackTime[slot])
            {
                lobby.cultistHealth=Mathf.Max(0f,lobby.cultistHealth-LVStats[2]);lvBananaNextAttackTime[slot]=Time.time+1f/1.5f;changed=true;
            }
            if(lobby.cultistHealth<=0f){BeginCultistDeath();return;}
        }
        changed=true;
    }

    private void SpawnCultistMinions(bool goblinGroup,int requested)
    {
        MobUnitState[] units=goblinGroup?lobby.goblinWaveUnits:lobby.spiderWaveUnits;
        SpiderMotion[] visuals=goblinGroup?goblinWaveVisuals:spiderWaveVisuals;
        for(int made=0;made<requested;made++)
        {
            int index=-1;for(int i=0;i<units.Length;i++)if(!units[i].active){index=i;break;}
            if(index<0)break;
            float angle=(made/(float)Mathf.Max(1,requested))*Mathf.PI*2f;
            float radius=5f+UnityEngine.Random.Range(0f,2f);
            MobUnitState unit=units[index];unit.active=true;unit.dying=false;unit.commandSpawned=true;
            unit.x=lobby.cultistX+Mathf.Cos(angle)*radius;unit.z=lobby.cultistZ+Mathf.Sin(angle)*radius;
            unit.yaw=UnityEngine.Random.Range(0f,360f);unit.health=goblinGroup?150f:50f;
            unit.deathRemaining=0f;unit.reward=0;unit.rewardRemaining=0f;unit.rewardY=-.5f;
            if(goblinGroup)goblinWaveAttackTimes[index]=0f;else spiderWaveAttackTimes[index]=0f;
            if(visuals[index]!=null&&visuals[index].root!=null){Destroy(visuals[index].root.gameObject);visuals[index]=null;}
        }
        SyncWaveMobGroup(goblinGroup);
    }

    private void UpdateCultistAttackVisuals()
    {
        for(int slot=0;slot<5;slot++)
        {
            bool targeted=lobby.cultistTargetedPlayers!=null&&lobby.cultistTargetedPlayers.Length==5&&lobby.cultistTargetedPlayers[slot];
            bool warning=targeted&&lobby.cultistWarningRemaining>0f;
            bool striking=targeted&&lobby.cultistStrikeRemaining>0f;
            if(warning)
            {
                if(cultistTentacles[slot]!=null){Destroy(cultistTentacles[slot]);cultistTentacles[slot]=null;}
                if(cultistWarningRings[slot]==null)CreateCultistWarningRing(slot);
                LineRenderer line=cultistWarningRings[slot].GetComponent<LineRenderer>();
                Vector3 center=new Vector3(lobby.cultistTargetX[slot],-.43f,lobby.cultistTargetZ[slot]);
                for(int i=0;i<line.positionCount;i++){float angle=i*Mathf.PI*2f/(line.positionCount-1);line.SetPosition(i,center+new Vector3(Mathf.Cos(angle)*1.9f,0f,Mathf.Sin(angle)*1.9f));}
            }
            else if(striking)
            {
                if(cultistWarningRings[slot]!=null){Destroy(cultistWarningRings[slot]);cultistWarningRings[slot]=null;}
                if(cultistTentacles[slot]==null)CreateCultistTentacle(slot);
                float progress=1f-Mathf.Clamp01(lobby.cultistStrikeRemaining/.6f),height=.2f+3.1f*Mathf.Sin(progress*Mathf.PI);
                cultistTentacles[slot].transform.position=new Vector3(lobby.cultistTargetX[slot],-.5f+height*.5f,lobby.cultistTargetZ[slot]);
                cultistTentacles[slot].transform.localScale=new Vector3(.9f,height*.5f,.9f);
            }
            else
            {
                if(cultistWarningRings[slot]!=null){Destroy(cultistWarningRings[slot]);cultistWarningRings[slot]=null;}
                if(cultistTentacles[slot]!=null){Destroy(cultistTentacles[slot]);cultistTentacles[slot]=null;}
            }
        }
    }

    private void CreateCultistWarningRing(int slot)
    {
        GameObject ring=new GameObject("Cultist tentacle warning");ring.transform.SetParent(gameRoot,true);
        LineRenderer line=ring.AddComponent<LineRenderer>();line.useWorldSpace=true;line.loop=true;line.positionCount=49;
        line.startWidth=.14f;line.endWidth=.14f;line.sharedMaterial=CombatMaterial(new Color(1f,.02f,.025f,.95f));
        line.startColor=new Color(1f,.02f,.025f,.95f);line.endColor=new Color(1f,.02f,.025f,.95f);cultistWarningRings[slot]=ring;
    }

    private void CreateCultistTentacle(int slot)
    {
        GameObject tentacle=GameObject.CreatePrimitive(PrimitiveType.Capsule);tentacle.name="Cultist summoned tentacle";
        Collider collider=tentacle.GetComponent<Collider>();if(collider!=null)Destroy(collider);
        tentacle.GetComponent<Renderer>().sharedMaterial=CombatMaterial(new Color(.26f,.08f,.32f));
        tentacle.transform.SetParent(gameRoot,true);cultistTentacles[slot]=tentacle;
    }

    private void TickSlimeRespawn(float dt,ref bool changed)
    {
        if(lobby.slimeHealth>0f||lobby.slimeRespawnRemaining<=0f)return;
        lobby.slimeRespawnRemaining=Mathf.Max(0f,lobby.slimeRespawnRemaining-dt);
        changed=true;
        if(lobby.slimeRespawnRemaining>0f)return;
        if(slime!=null&&slime.root!=null)Destroy(slime.root.gameObject);
        slime=null;
        lobby.slimeSpawned=true;
        lobby.slimeHealth=1000f;
        lobby.slimeX=SlimeSpawnerCenter.x;
        lobby.slimeZ=SlimeSpawnerCenter.z;
        lobby.slimeYaw=180f;
        lobby.slimeWarningRemaining=0f;
        lobby.slimeStrikeRemaining=0f;
        lobby.slimeAttackCooldownRemaining=0f;
        lobby.slimeCommandSpawned=false;
        slimeRewardGranted=false;
        changed=true;
    }

    private void UpdateSlimeAttackVisuals()
    {
        for(int slot=0;slot<5;slot++)
        {
            bool targeted=lobby.slimeTargetedPlayers!=null&&lobby.slimeTargetedPlayers.Length==5&&lobby.slimeTargetedPlayers[slot];
            bool warning=targeted&&lobby.slimeWarningRemaining>0f;
            bool striking=targeted&&lobby.slimeStrikeRemaining>0f;
            if(warning)
            {
                if(slimeTentacles[slot]!=null){Destroy(slimeTentacles[slot]);slimeTentacles[slot]=null;}
                if(slimeWarningRings[slot]==null)CreateSlimeWarningRing(slot);
                LineRenderer line=slimeWarningRings[slot].GetComponent<LineRenderer>();
                Vector3 center=new Vector3(lobby.slimeTargetX[slot],-.43f,lobby.slimeTargetZ[slot]);
                float radius=1.8f+Mathf.Sin(Time.time*8f)*.08f;
                for(int i=0;i<line.positionCount;i++)
                {
                    float angle=i*Mathf.PI*2f/(line.positionCount-1);
                    line.SetPosition(i,center+new Vector3(Mathf.Cos(angle)*radius,0f,Mathf.Sin(angle)*radius));
                }
            }
            else if(striking)
            {
                if(slimeWarningRings[slot]!=null){Destroy(slimeWarningRings[slot]);slimeWarningRings[slot]=null;}
                if(slimeTentacles[slot]==null)CreateSlimeTentacle(slot);
                float progress=1f-Mathf.Clamp01(lobby.slimeStrikeRemaining/.6f);
                float height=.2f+2.7f*Mathf.Sin(progress*Mathf.PI);
                slimeTentacles[slot].transform.position=new Vector3(lobby.slimeTargetX[slot],-.5f+height*.5f,lobby.slimeTargetZ[slot]);
                slimeTentacles[slot].transform.localScale=new Vector3(.65f,height*.5f,.65f);
            }
            else
            {
                if(slimeWarningRings[slot]!=null){Destroy(slimeWarningRings[slot]);slimeWarningRings[slot]=null;}
                if(slimeTentacles[slot]!=null){Destroy(slimeTentacles[slot]);slimeTentacles[slot]=null;}
            }
        }
    }

    private void CreateSlimeWarningRing(int slot)
    {
        GameObject ring=new GameObject("Slime attack warning ring");
        ring.transform.SetParent(gameRoot,true);
        LineRenderer line=ring.AddComponent<LineRenderer>();
        line.useWorldSpace=true;
        line.loop=true;
        line.positionCount=49;
        line.startWidth=.11f;
        line.endWidth=.11f;
        line.sharedMaterial=CombatMaterial(new Color(1f,.045f,.035f,.92f));
        line.startColor=new Color(1f,.05f,.035f,.95f);
        line.endColor=new Color(1f,.05f,.035f,.95f);
        slimeWarningRings[slot]=ring;
    }

    private void CreateSlimeTentacle(int slot)
    {
        GameObject tentacle=GameObject.CreatePrimitive(PrimitiveType.Capsule);
        tentacle.name="Slime ground tentacle strike";
        Collider collider=tentacle.GetComponent<Collider>();
        if(collider!=null)Destroy(collider);
        tentacle.GetComponent<Renderer>().sharedMaterial=CombatMaterial(new Color(.10f,.68f,.13f));
        tentacle.transform.SetParent(gameRoot,true);
        slimeTentacles[slot]=tentacle;
    }

    private void ApplyNetworkPlayerTransforms()
    {
        if (!gameplayBuilt) return;
        EnsureStateArrays();
        foreach (KeyValuePair<int, Transform> pair in gamePlayers)
        {
            int slot = pair.Key;
            if (slot == mySlot || pair.Value == null) continue;
            Vector3 target = new Vector3(lobby.posX[slot], -.5f, lobby.posZ[slot]);
            pair.Value.position = Vector3.Lerp(pair.Value.position, target, Mathf.Clamp01(Time.deltaTime * 12f));
            Quaternion targetRotation = Quaternion.Euler(0, lobby.yaw[slot], 0);
            pair.Value.rotation = Quaternion.Slerp(pair.Value.rotation, targetRotation, Mathf.Clamp01(Time.deltaTime * 12f));
        }
    }

    private void DrawLobbyFullScreen(float s)
    {
        float w = Screen.width, h = Screen.height;
        GUI.Label(new Rect(w * .08f, h * .035f, w * .84f, 56 * s), isHost ? "Лобби · Хост" : "Лобби", panelTitle);
        float leftX = w * .10f, rowW = w * .39f, rowH = Mathf.Min(61 * s, h * .095f), rowTop = h * .18f;
        for (int i = 0; i < 5; i++)
        {
            Rect r = new Rect(leftX, rowTop + i * (rowH + 13 * s), rowW, rowH);
            bool occupied = !string.IsNullOrEmpty(lobby.names[i]);
            GUI.color = occupied ? new Color(.35f,.72f,.38f) : new Color(.38f,.40f,.40f);
            GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            string label = (i + 1) + ".  " + (occupied ? lobby.names[i] + (lobby.confirmed[i] ? "  ✓" : "") : "Ожидание игрока");
            GUI.Label(new Rect(r.x + 7*s, r.y, r.width - 10*s, r.height), label, small);
        }
        float rightX = w * .56f, rightW = w * .34f;
        GUI.Label(new Rect(rightX, h * .14f, rightW, 36*s), "ПЕРСОНАЖ", small);
        float charY = h * .21f;
        if (characterPreviewTexture != null)
            GUI.DrawTexture(new Rect(rightX + rightW * .16f, charY + 42*s, rightW * .68f, Mathf.Min(210*s, h*.32f)), characterPreviewTexture, ScaleMode.ScaleToFit, true);
        GUI.Label(new Rect(rightX, charY, rightW, 48*s), CharacterNames[selectedCharacter], panelTitle);
        float arrowY = charY + 126*s;
        if (GUI.Button(new Rect(rightX, arrowY, 58*s, 64*s), "‹", button)) CycleCharacter(-1);
        if (GUI.Button(new Rect(rightX + rightW - 58*s, arrowY, 58*s, 64*s), "›", button)) CycleCharacter(1);
        bool confirmed = mySlot >= 0 && lobby.confirmed[mySlot];
        string action = isHost && AllConfirmed() ? "Начать" : (confirmed ? "Подтверждено" : "Подтвердить");
        bool canAction = !confirmed || (isHost && AllConfirmed());
        if (GUI.Button(new Rect(rightX, charY + Mathf.Min(276*s, h*.40f), rightW, 70*s), action, button) && canAction)
        {
            if (isHost && AllConfirmed()) StartNovel();
            else if (isHost) { lobby.confirmed[mySlot] = true; BroadcastState(); }
            else SendToHost("CONFIRM");
        }
        if (isHost && !AllConfirmed()) GUI.Label(new Rect(rightX, charY + Mathf.Min(350*s, h*.52f), rightW, 48*s), "Ждём подтверждения всех игроков", small);
        if (lobby.started) GUI.Label(new Rect(rightX, charY + Mathf.Min(350*s, h*.52f), rightW, 48*s), "Игра запущена", small);
        if (isHost)
        {
            string connectAddress = hostIpAddress + ":" + Port;
            string hostAddressLabel = "Адрес лобби: " + connectAddress + "  ·  нажми, чтобы скопировать";
            if (GUI.Button(new Rect(w*.08f, h*.81f, w*.84f, 38*s), hostAddressLabel, button))
            {
                GUIUtility.systemCopyBuffer = connectAddress;
                networkMessage = "Адрес скопирован";
            }
            if (networkMessage == "Адрес скопирован") GUI.Label(new Rect(w*.08f, h*.855f, w*.84f, 26*s), networkMessage, small);
        }
        else if (!string.IsNullOrEmpty(networkMessage)) GUI.Label(new Rect(w*.08f, h*.82f, w*.84f, 34*s), networkMessage, small);
        if (GUI.Button(new Rect(w * .32f, h * .89f, w * .36f, 64*s), "Вернуться", button)) { StopNetwork(); page = Page.Story; }
    }

    private void CycleCharacter(int direction)
    {
        selectedCharacter = (selectedCharacter + direction + CharacterNames.Length) % CharacterNames.Length;
        previewYaw = 0f;
        SetCharacterPreview(selectedCharacter);
        if (mySlot >= 0)
        {
            if (isHost)
            {
                lobby.characters[mySlot] = CharacterNames[selectedCharacter];
                lobby.mana[mySlot] = SlotBaseStat(mySlot,1);
                lobby.health[mySlot] = SlotBaseStat(mySlot,0);
                lobby.confirmed[mySlot] = false;
                BroadcastState();
            }
            else SendToHost("PICK|" + CharacterNames[selectedCharacter]);
        }
    }

    private void CreateCharacterPreview()
    {
        characterPreviewRoot = new GameObject("Selected character preview").transform;
        characterPreviewRoot.position = Vector3.zero;
        characterPreviewRoot.rotation = Quaternion.Euler(0, previewYaw, 0);
        characterPreviewTexture = new RenderTexture(512, 768, 24, RenderTextureFormat.ARGB32);
        characterPreviewTexture.name = "Character preview texture";
        characterPreviewTexture.Create();
        GameObject cameraObject = new GameObject("Character preview camera");
        characterPreviewCamera = cameraObject.AddComponent<Camera>();
        characterPreviewCamera.clearFlags = CameraClearFlags.SolidColor;
        characterPreviewCamera.backgroundColor = new Color(0, 0, 0, 0);
        characterPreviewCamera.cullingMask = 1 << 30;
        characterPreviewCamera.fieldOfView = 35f;
        characterPreviewCamera.nearClipPlane = 0.1f;
        characterPreviewCamera.farClipPlane = 30f;
        characterPreviewCamera.targetTexture = characterPreviewTexture;
        characterPreviewCamera.transform.position = new Vector3(0, 1.7f, -6f);
        characterPreviewCamera.transform.LookAt(new Vector3(0, 1.7f, 0));
        characterPreviewCamera.depth = -2f;
        SetCharacterPreview(selectedCharacter);
        characterPreviewRoot.gameObject.SetActive(false);
        characterPreviewCamera.enabled = false;
    }

    private void SetCharacterPreview(int index)
    {
        if (characterPreviewRoot == null || index < 0 || index >= CharacterModelFiles.Length) return;
        if (characterPreviewModel != null) Destroy(characterPreviewModel);
        GameObject modelPrefab = Resources.Load<GameObject>("FBX/" + CharacterModelFiles[index]);
        if (modelPrefab == null)
        {
            Debug.LogError("Could not load character model from Resources/FBX: " + CharacterModelFiles[index]);
            return;
        }

        characterPreviewModel = Instantiate(modelPrefab, characterPreviewRoot);
        characterPreviewModel.name = CharacterNames[index];
        characterPreviewModel.transform.localPosition = Vector3.zero;
        characterPreviewModel.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        characterPreviewModel.transform.localScale = Vector3.one;
        SetLayerRecursively(characterPreviewModel, 30);

        Renderer[] renderers = characterPreviewModel.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        if (bounds.size.y > 0.001f)
            characterPreviewModel.transform.localScale *= 3.3f / bounds.size.y;

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        characterPreviewModel.transform.position += characterPreviewRoot.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        characterPreviewRoot.rotation = Quaternion.Euler(0, previewYaw, 0);
    }

    private static void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;
        foreach (Transform child in target.transform) SetLayerRecursively(child.gameObject, layer);
    }

    private static void CleanupOldCharacterPreviews()
    {
        GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (GameObject candidate in objects)
        {
            if (candidate == null || !candidate.scene.IsValid()) continue;
            if (candidate.name == "Selected character preview" || candidate.name == "Character preview camera" || candidate.name == "FetterHBD gameplay")
                Destroy(candidate);
        }
    }

    private bool AllConfirmed()
    {
        if (mySlot < 0 || !lobby.confirmed[0]) return false;
        for (int i = 0; i < 5; i++) if (!string.IsNullOrEmpty(lobby.names[i]) && !lobby.confirmed[i]) return false;
        return true;
    }

    private void StartHost()
    {
        if (!SaveNickname()) return;
        try
        {
            listener = new TcpListener(IPAddress.Any, Port); listener.Start(); isHost = true; mySlot = 0;
            hostIpAddress = GetLocalIPv4Address();
            lobby = new LobbyState(); lobby.names[0] = nickname; lobby.characters[0] = CharacterNames[selectedCharacter]; lobby.mana[0] = CharacterBaseStat(selectedCharacter,1); lobby.health[0] = CharacterBaseStat(selectedCharacter,0);
            networkMessage = "Ожидание игроков"; page = Page.Lobby;
        }
        catch (Exception e) { networkMessage = "Не удалось создать лобби: " + e.Message; }
    }

    private void JoinHost()
    {
        if (!SaveNickname()) return;
        try
        {
            string host = address.Trim();
            int port = Port;
            int separator = host.LastIndexOf(':');
            if (separator > 0 && int.TryParse(host.Substring(separator + 1), out int parsedPort))
            {
                if (parsedPort < 1 || parsedPort > 65535) throw new ArgumentException("Порт должен быть от 1 до 65535");
                port = parsedPort;
                host = host.Substring(0, separator).Trim();
            }
            client = new TcpClient(); client.NoDelay = true; client.Connect(host, port);
            clientWriter = new StreamWriter(client.GetStream(), Encoding.UTF8) { AutoFlush = true };
            clientWriter.WriteLine("JOIN|" + nickname); page = Page.Lobby; isHost = false; mySlot = -1;
            networkMessage = "Подключено к " + host + ":" + port;
            Thread reader = new Thread(() => ReadClient(client)); reader.IsBackground = true; reader.Start();
        }
        catch (Exception e) { networkMessage = "Не удалось подключиться: " + e.Message; StopNetwork(); }
    }

    private bool SaveNickname()
    {
        nickname = (nickname ?? "").Trim();
        if (nickname.Length == 0) { networkMessage = "Сначала введи ник"; return false; }
        PlayerPrefs.SetString("FetterHBD.Nickname", nickname); PlayerPrefs.Save(); return true;
    }

    private static string GetLocalIPv4Address()
    {
        try
        {
            IPAddress[] addresses = Dns.GetHostEntry(Dns.GetHostName()).AddressList;
            foreach (IPAddress candidate in addresses)
                if (candidate.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(candidate))
                    return candidate.ToString();
        }
        catch (Exception) { }
        return "127.0.0.1";
    }

    private void ReadClient(TcpClient source)
    {
        try
        {
            using (var reader = new StreamReader(source.GetStream(), Encoding.UTF8))
                while (source.Connected)
                {
                    string line = reader.ReadLine(); if (line == null) break;
                    lock (incomingLock) incoming.Enqueue(new Incoming { slot = -1, line = line });
                }
        }
        catch { }
        lock (incomingLock) incoming.Enqueue(new Incoming { slot = -1, line = "DISCONNECTED" });
    }

    private void ReadPeer(Peer peer)
    {
        try
        {
            using (var reader = new StreamReader(peer.client.GetStream(), Encoding.UTF8))
                while (peer.client.Connected)
                {
                    string line = reader.ReadLine(); if (line == null) break;
                    lock (incomingLock) incoming.Enqueue(new Incoming { slot = peer.slot, line = line });
                }
        }
        catch { }
        lock (incomingLock) incoming.Enqueue(new Incoming { slot = peer.slot, line = "DISCONNECTED" });
    }

    private void ProcessNetwork()
    {
        if (listener != null && isHost)
        {
            while (listener.Pending())
            {
                TcpClient accepted = listener.AcceptTcpClient(); accepted.NoDelay = true;
                int slot = FirstFreeSlot();
                if (slot < 0) { accepted.Close(); continue; }
                var peer = new Peer { client = accepted, slot = slot, writer = new StreamWriter(accepted.GetStream(), Encoding.UTF8) { AutoFlush = true } };
                peers.Add(peer); var thread = new Thread(() => ReadPeer(peer)); thread.IsBackground = true; thread.Start();
            }
        }
        lock (incomingLock)
        {
            while (incoming.Count > 0)
            {
                Incoming item = incoming.Dequeue();
                if (isHost) HandleHostMessage(item); else HandleClientMessage(item.line);
            }
        }
    }

    private int FirstFreeSlot()
    {
        for (int i = 1; i < 5; i++) if (string.IsNullOrEmpty(lobby.names[i])) return i;
        return -1;
    }

    private void HandleHostMessage(Incoming item)
    {
        if (item.slot < 1 || item.slot > 4) return;
        Peer peer = peers.Find(p => p.slot == item.slot);
        if (item.line == "DISCONNECTED")
        {
            lobby.names[item.slot] = null; lobby.characters[item.slot] = null; lobby.confirmed[item.slot] = false;
            if (peer != null) { peer.client.Close(); peers.Remove(peer); }
            BroadcastState(); return;
        }
        string[] parts = item.line.Split('|');
        if (parts[0] == "JOIN" && parts.Length > 1) { lobby.names[item.slot] = parts[1]; lobby.characters[item.slot] = CharacterNames[0]; lobby.mana[item.slot] = SlotBaseStat(item.slot,1); lobby.health[item.slot] = SlotBaseStat(item.slot,0); }
        else if (parts[0] == "PICK" && parts.Length > 1 && Array.IndexOf(CharacterNames, parts[1]) >= 0)
        { lobby.characters[item.slot] = parts[1]; lobby.mana[item.slot] = SlotBaseStat(item.slot,1); lobby.health[item.slot] = SlotBaseStat(item.slot,0); lobby.confirmed[item.slot] = false; }
        else if (parts[0] == "BUY_ITEM" && parts.Length > 1 && int.TryParse(parts[1],out int itemIndex))
            PurchaseItem(item.slot,itemIndex);
        else if(parts[0]=="UPGRADE_ITEM"&&parts.Length>1&&int.TryParse(parts[1],out int upgradeIndex))
            UpgradeItem(item.slot,upgradeIndex);
        else if(parts[0]=="PLACE_ITEM"&&parts.Length>1&&int.TryParse(parts[1],out int destination))
            PlacePendingItem(item.slot,destination);
        else if(parts[0]=="COMMAND"&&parts.Length>1)
            ExecuteConsoleCommand(item.slot,parts[1]);
        else if(parts[0]=="CULTIST"&&gamePlayers.TryGetValue(item.slot,out Transform cultistTalker)&&cultistTalker!=null&&cultistTransform!=null&&FlatDistance(cultistTalker.position,cultistTransform.position)<=5.5f)
            BeginCultistArena(item.slot);
        else if (parts[0] == "SPEND_GOLD" && parts.Length > 1 && int.TryParse(parts[1],out int spendAmount) && spendAmount > 0 && lobby.sharedGold >= spendAmount)
            lobby.sharedGold -= spendAmount;
        else if (parts[0] == "CONFIRM") lobby.confirmed[item.slot] = true;
        else if (parts[0] == "ABILITY" && parts.Length > 1 && int.TryParse(parts[1],out int skill))
        {
            if (parts.Length >= 5 &&
                float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float aimX) &&
                float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float aimY) &&
                float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float aimZ))
                HandleAbilityCommand(item.slot, skill, new Vector3(aimX, aimY, aimZ));
            else
                HandleAbilityCommand(item.slot, skill);
        }
        else if (parts[0] == "SHIELD" && parts.Length > 1 && int.TryParse(parts[1],out int target) && target>=0 && target<5)
        { lobby.shieldRemaining[target]=5f; SyncAuraObjects(); }
        else if (parts[0] == "LVBEAM" && parts.Length >= 4 &&
            float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float lvAimX) &&
            float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float lvAimY) &&
            float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float lvAimZ))
        {
            if (lobby.mana[item.slot] >= 1f)
            {
                lobby.mana[item.slot] -= 1f;
                TryLVBeam(item.slot, new Vector3(lvAimX, lvAimY, lvAimZ));
                if (item.slot == mySlot) currentMana = lobby.mana[item.slot];
            }
        }
        else if (parts[0] == "ATTACK" && parts.Length>=4 &&
            float.TryParse(parts[1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float dx) &&
            float.TryParse(parts[2],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float dy) &&
            float.TryParse(parts[3],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out float dz))
            RegisterAttack(item.slot,new Vector3(dx,dy,dz));
        else if (parts[0] == "MOVE" && parts.Length >= 4 &&
            float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) &&
            float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float z) &&
            float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float playerYaw))
        { EnsureStateArrays(); lobby.posX[item.slot] = x; lobby.posZ[item.slot] = z; lobby.yaw[item.slot] = playerYaw; }
        BroadcastState();
    }

    private void HandleClientMessage(string line)
    {
        if (line == "DISCONNECTED") { networkMessage = "Соединение с хостом потеряно"; StopNetwork(false); page = Page.Story; return; }
        if (string.IsNullOrEmpty(line)) return;
        try
        {
            lobby = JsonUtility.FromJson<LobbyState>(line);
            EnsureStateArrays();
            for (int i = 0; i < 5; i++) if (lobby.names[i] == nickname) { mySlot = i; break; }
            if(mySlot>=0&&mySlot<5)
            {
                if(lobby.shopNoticeSlot==mySlot&&!string.IsNullOrEmpty(lobby.shopNotice))shopMessage=lobby.shopNotice;
                if(lobby.pendingItem[mySlot]>=0)
                {
                    shopOpen=false;
                    if(!inventoryPlacementOpen)SetInventoryPlacementOpen(true,lobby.pendingItem[mySlot]);
                }
                else if(inventoryPlacementOpen)SetInventoryPlacementOpen(false);
                if(lobby.consoleNoticeSlot==mySlot&&!string.IsNullOrEmpty(lobby.consoleNotice))consoleMessage=lobby.consoleNotice;
            }
            if (mySlot >= 0 && !string.IsNullOrEmpty(lobby.characters[mySlot]))
            {
                int index = Array.IndexOf(CharacterNames, lobby.characters[mySlot]);
                if (index >= 0 && index != selectedCharacter) { selectedCharacter = index; SetCharacterPreview(index); }
            }
            SyncCombatState();
            if (lobby.started)
            {
                networkMessage = "";
                if (lobby.gameplayStarted)
                {
                    if (page != Page.Gameplay) BeginTransition();
                    EnterGameplay();
                }
                else
                {
                    if (page != Page.Novel) BeginTransition();
                    if (page != Page.Novel || lastNovelLine != lobby.novelLine) dialogueStartedAt = Time.time;
                    lastNovelLine = lobby.novelLine;
                    page = Page.Novel;
                }
                if (page == Page.Gameplay) ApplyNetworkPlayerTransforms();
            }
        }
        catch { networkMessage = "Получены некорректные данные лобби"; }
    }

    private void BroadcastState()
    {
        string json = JsonUtility.ToJson(lobby);
        foreach (Peer peer in peers.ToArray())
            try { peer.writer.WriteLine(json); } catch { }
    }

    private void SendToHost(string message)
    {
        try { if (clientWriter != null) clientWriter.WriteLine(message); }
        catch { networkMessage = "Ошибка отправки данных"; }
    }

    private void StopNetwork(bool clearMessage = true)
    {
        try { if (listener != null) listener.Stop(); } catch { }
        listener = null;
        foreach (Peer peer in peers) try { peer.client.Close(); } catch { }
        peers.Clear();
        try { if (client != null) client.Close(); } catch { }
        client = null; clientWriter = null; isHost = false; mySlot = -1; lobby = new LobbyState();
        if (clearMessage) networkMessage = "";
    }

    private void OnDestroy()
    {
        StopNetwork();
        if (gameRoot != null) Destroy(gameRoot.gameObject);
        if (characterPreviewRoot != null) Destroy(characterPreviewRoot.gameObject);
        if (characterPreviewCamera != null) Destroy(characterPreviewCamera.gameObject);
        if (characterPreviewTexture != null)
        {
            characterPreviewTexture.Release();
            Destroy(characterPreviewTexture);
        }
    }

    private void DrawSubpage(Rect panel, float s)
    {
        string headingText = page == Page.Story ? "История" : page == Page.Load ? "Загрузиться" : "Настройки";
        GUI.Label(new Rect(panel.x + 20, panel.y + 145 * s, panel.width - 40, 45 * s), headingText, panelTitle);
        if (page == Page.Story)
            GUI.Label(new Rect(panel.x + 48 * s, panel.y + 205 * s, panel.width - 96 * s, 120 * s),
                "Сегодня особенный день. Соберите друзей на зелёной поляне и отпразднуйте его вместе!", small);
        else if (page == Page.Load)
            GUI.Label(new Rect(panel.x + 48 * s, panel.y + 205 * s, panel.width - 96 * s, 100 * s),
                "Сохранений пока нет. Начните новую игру, чтобы здесь появились ваши приключения.", small);
        else
        {
            GUI.Label(new Rect(panel.x + 60 * s, panel.y + 210 * s, panel.width - 120 * s, 30 * s), "Громкость", small);
            volume = GUI.HorizontalSlider(new Rect(panel.x + 70 * s, panel.y + 260 * s, panel.width - 140 * s, 30 * s), volume, 0, 1);
            AudioListener.volume = volume;
        }
        if (GUI.Button(new Rect(panel.x + 80 * s, panel.y + 345 * s, panel.width - 160 * s, 62 * s), "Назад", button)) page = Page.Home;
    }

    private void SetupStyles()
    {
        title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 54, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.96f, 0.98f, 0.84f) } };
        subtitle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17, fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.76f, 0.88f, 0.68f) } };
        button = new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontSize = 26, fontStyle = FontStyle.Bold, normal = { background = buttonTexture, textColor = new Color(0.96f, 0.97f, 0.86f) }, hover = { background = hoverTexture, textColor = Color.white }, active = { background = hoverTexture, textColor = Color.white } };
        small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, wordWrap = true, normal = { textColor = new Color(0.87f, 0.92f, 0.79f) } };
        panelTitle = new GUIStyle(title) { fontSize = 30 };
    }
}
