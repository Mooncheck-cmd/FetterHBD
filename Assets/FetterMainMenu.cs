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
        public float[] posX = new float[5];
        public float[] posZ = new float[5];
        public float[] yaw = new float[5];
        public float[] mana = new float[5];
        public float[] health = new float[5];
        public float[] shieldRemaining = new float[5];
        public float[] revealRemaining = new float[5];
        public float[] transformRemaining = new float[5];
        public float[] lvBananaRemaining = new float[5];
        public float[] lvInvisibleRemaining = new float[5];
        public float[] magicOrbitRemaining = new float[5];
        public int[] magicWaveSequence = new int[5];
        public int[] magicExplosionSequence = new int[5];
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
        public bool homing;
        public int ownerSlot;
    }
    private sealed class WaveFx
    {
        public Transform transform;
        public float duration;
        public float radius;
        public float elapsed;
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
    private readonly float[] abilityCooldowns = new float[4];
    private readonly int[] lastAttackSequence = new int[5];
    private readonly Dictionary<int, GameObject> companionDogs = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, GameObject> transformedDogs = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, GameObject[]> lvQBananas = new Dictionary<int, GameObject[]>();
    private readonly Dictionary<int, GameObject[]> magicQOrbs = new Dictionary<int, GameObject[]>();
    private readonly Dictionary<int, GameObject> auraObjects = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, float> dogMaximumHealth = new Dictionary<int, float>();
    private readonly Dictionary<int, float> dogCurrentHealth = new Dictionary<int, float>();
    private readonly Dictionary<int, float> dogAttackDamage = new Dictionary<int, float>();
    private readonly Dictionary<GameObject, Transform[]> dogLegs = new Dictionary<GameObject, Transform[]>();
    private readonly float[] dogNextAttackTime = new float[5];
    private SpiderMotion spider;
    private readonly List<ProjectileFx> projectileEffects = new List<ProjectileFx>();
    private readonly List<WaveFx> waveEffects = new List<WaveFx>();
    private readonly float[] dogAttackClocks = new float[5];
    private readonly float[] lvBananaNextAttackTime = new float[5];
    private readonly bool[,] magicQLineHasHit = new bool[5, 8];
    private readonly int[] lastMagicWaveSequence = new int[5];
    private readonly int[] lastMagicExplosionSequence = new int[5];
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
    private int hoveredInventoryAbility = -1;
    private Vector2 inventoryAbilityMouse;
    private bool statsVisible;
    private bool gameplayBuilt;
    private Transform localPlayer;
    private Transform gameRoot;
    private readonly Dictionary<int, Transform> gamePlayers = new Dictionary<int, Transform>();
    private readonly Dictionary<int, WalkRig> walkRigs = new Dictionary<int, WalkRig>();
    private readonly float[] baseStats = { 100, 100, 100, 100, 100, 100, 100 };
    private static readonly float[] GitanialStats = { 100, 110, 10, 50, 10, 0, 100 };
    private static readonly float[] MagicRangedStats = { 100, 110, 10, 50, 10, 0, 100 };
    private static readonly float[] LVStats = { 100, 110, 25, 50, 10, 0, 100 };
    private readonly float[] itemStatModifiers = new float[7];
    private readonly float[] abilityStatModifiers = new float[7];
    private float started;
    private float volume = 0.75f;
    private const int Port = 47777;
    private static readonly string[] NovelLines = { "Всем привет", "я играю", "в майнкрафт" };
    private static readonly int[] AbilityManaCosts = { 50, 15, 20, 100 };
    private static readonly float[] AbilityCooldownDurations = { 60f, 15f, 30f, 120f };
    private static readonly int[] LVAbilityManaCosts = { 35, 1, 50, 100 };
    private static readonly float[] LVAbilityCooldownDurations = { 40f, 0f, 60f, 120f };
    private static readonly int[] MagicRangedAbilityManaCosts = { 15, 5, 20, 100 };
    private static readonly float[] MagicRangedAbilityCooldownDurations = { 15f, 0f, 30f, 120f };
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
    private static readonly string[] MagicRangedAbilityDescriptions =
    {
        "На 5 секунд создаёт вокруг персонажа равномерно расположенные вращающиеся линии магических шаров. Попадание линии наносит 15 урона.",
        "Базовая атака: самонаводящийся магический шар, 15 урона за попадание и 5 маны.",
        "Выпускает расширяющуюся волну, наносящую противникам в радиусе 10 метров 20 урона.",
        "Создаёт взрыв вокруг персонажа в радиусе 15 метров, наносящий 500 урона."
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
        CleanupOldCharacterPreviews();
        started = Time.time;
        nickname = PlayerPrefs.GetString("FetterHBD.Nickname", "");
        BuildScenery();
        MakeTextures();
        MakeStatIcons();
        MakeAbilityIcons();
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
        cube.transform.SetParent(parent, parent == null);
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
        }
        else DrawSubpage(panel, s);
        if (page == Page.Gameplay && statsVisible && hoveredInventoryAbility >= 0)
            DrawAbilityTooltip(hoveredInventoryAbility, inventoryAbilityMouse, s);
        DrawTransition();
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
        string line = NovelLines[Mathf.Clamp(lobby.novelLine, 0, NovelLines.Length - 1)];
        int visible = Mathf.Clamp(Mathf.FloorToInt((Time.time - dialogueStartedAt) * 32f), 0, line.Length);
        GUIStyle dialogue = new GUIStyle(small) { fontSize = Mathf.RoundToInt(28 * s), alignment = TextAnchor.MiddleLeft, wordWrap = true };
        GUI.Label(new Rect(panel.x + 34*s, panel.y + 22*s, panel.width - 68*s, panel.height - 70*s), line.Substring(0, visible), dialogue);
        if (isHost && GUI.Button(new Rect(panel.xMax - 220*s, panel.yMax - 64*s, 180*s, 46*s), "Далее", button))
        {
            if (visible < line.Length) dialogueStartedAt = Time.time - line.Length / 32f;
            else if (lobby.novelLine + 1 < NovelLines.Length)
            {
                lobby.novelLine++; dialogueStartedAt = Time.time; BroadcastState();
            }
            else
            {
                lobby.gameplayStarted = true; BeginTransition(); BroadcastState(); EnterGameplay();
            }
        }
        else if (!isHost)
            GUI.Label(new Rect(panel.x + 34*s, panel.yMax - 58*s, panel.width - 68*s, 36*s), "Хост перелистывает сцену", small);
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
            if ((selectedCharacter == 0 || selectedCharacter == 2 || IsMagicRangedCharacter(selectedCharacter)) && slot.Contains(inventoryAbilityMouse)) hoveredInventoryAbility = i;
            GUI.DrawTexture(slot, buttonTexture);
            if (selectedCharacter == 0 || selectedCharacter == 2 || IsMagicRangedCharacter(selectedCharacter))
            {
                GUI.DrawTexture(new Rect(slot.x+slot.width*.2f,slot.y+4*s,slot.width*.6f,slot.height-8*s),abilityIcons[i],ScaleMode.ScaleToFit,true);
                int manaCost = AbilityManaCost(selectedCharacter, i);
                GUI.Label(new Rect(slot.xMax-34*s,slot.y,32*s,22*s),manaCost.ToString(),small);
                GUI.Label(new Rect(slot.x,slot.yMax,slot.width,22*s),selectedCharacter == 0 ? new[] { "Q", "ПКМ", "E", "R" }[i] :
                    selectedCharacter == 2 ? new[] { "Q", "ПКМ", "E", "R" }[i] :
                    new[] { "Q", "ЛКМ", "E", "R" }[i],small);
            }
            else GUI.Label(slot, new[] { "Q", "ПКМ", "E", "R" }[i], small);
        }
        GUI.Label(new Rect(centerX, panel.y + 186*s, centerW, 34*s), "ПРЕДМЕТЫ", small);
        string[] itemKeys = { "Z", "X", "C", "Space", "V", "B" };
        float itemGap = 12*s, itemW = (centerW - itemGap*2) / 3f, itemH = 64*s;
        for (int i = 0; i < itemKeys.Length; i++)
        {
            int row = i / 3, col = i % 3;
            Rect slot = new Rect(centerX + col*(itemW+itemGap), panel.y + (224 + row*80)*s, itemW, itemH);
            GUI.DrawTexture(slot, buttonTexture);
            GUI.Label(slot, itemKeys[i], small);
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
        string[] magicNames = { "Q · Орбита шаров", "ЛКМ · Магический шар", "E · Волна", "R · Взрыв" };
        Rect tooltip = new Rect(mousePosition.x + 18*s, mousePosition.y + 18*s, 370*s, 230*s);
        if (tooltip.xMax > Screen.width - 8*s) tooltip.x = mousePosition.x - tooltip.width - 14*s;
        if (tooltip.yMax > Screen.height - 8*s) tooltip.y = Screen.height - tooltip.height - 8*s;
        tooltip.x = Mathf.Clamp(tooltip.x, 8*s, Mathf.Max(8*s, Screen.width - tooltip.width - 8*s));
        tooltip.y = Mathf.Clamp(tooltip.y, 8*s, Mathf.Max(8*s, Screen.height - tooltip.height - 8*s));
        GUI.color = new Color(.015f,.055f,.035f,.97f);
        GUI.DrawTexture(tooltip, Texture2D.whiteTexture);
        GUI.color = Color.white;
        bool lv = selectedCharacter == 2;
        bool magicRanged = IsMagicRangedCharacter(selectedCharacter);
        string abilityName = lv ? lvNames[abilityIndex] : magicRanged ? magicNames[abilityIndex] : names[abilityIndex];
        GUI.Label(new Rect(tooltip.x + 13*s, tooltip.y + 9*s, tooltip.width - 26*s, 27*s), abilityName, panelTitle);
        int manaCost = AbilityManaCost(selectedCharacter, abilityIndex);
        float cooldown = AbilityCooldownDuration(selectedCharacter, abilityIndex);
        GUI.Label(new Rect(tooltip.x + 13*s, tooltip.y + 38*s, tooltip.width - 26*s, 24*s),
            "Мана: " + manaCost + "   ·   Перезарядка: " + cooldown.ToString("0") + " сек.", small);
        GUIStyle descriptionStyle = new GUIStyle(small)
        {
            fontSize = Mathf.Max(11, Mathf.RoundToInt(14*s)),
            alignment = TextAnchor.UpperLeft,
            wordWrap = true
        };
        string description = lv ? LVAbilityDescriptions[abilityIndex] : magicRanged ? MagicRangedAbilityDescriptions[abilityIndex] : AbilityDescriptions[abilityIndex];
        GUI.Label(new Rect(tooltip.x + 13*s, tooltip.y + 66*s, tooltip.width - 26*s, tooltip.height - 76*s), description, descriptionStyle);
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

    private void CreateSpiderVisual()
    {
        if (spider != null && spider.root != null) return;
        GameObject rootObject = new GameObject("Enemy · Cube Spider");
        rootObject.transform.SetParent(gameRoot, true);
        rootObject.transform.position = new Vector3(lobby.spiderX, -.5f, lobby.spiderZ);
        rootObject.transform.rotation = Quaternion.Euler(0f, lobby.spiderYaw, 0f);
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
        spider = new SpiderMotion { root = rootObject.transform, legs = legs, baseRotations = baseRotations, basePosition = rootObject.transform.position };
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

    private void BeginSpiderDeath()
    {
        if (spider == null || spider.root == null || spider.dying || spiderCorpseRemoved) return;
        spider.dying = true;
        spider.deathStartedAt = Time.time;
    }

    private bool SpiderHasNearbyTarget()
    {
        if (spider == null || spider.root == null) return false;
        foreach (KeyValuePair<int,Transform> pair in gamePlayers)
            if (pair.Value != null && lobby.health[pair.Key] > 0f && FlatDistance(spider.root.position, pair.Value.position) > 1.4f) return true;
        return false;
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private void TryHitSpider(int slot, Vector3 direction)
    {
        if (spider == null || spider.root == null || lobby.spiderHealth <= 0f || !gamePlayers.TryGetValue(slot, out Transform actor)) return;
        int character = Array.IndexOf(CharacterNames, lobby.characters[slot]);
        bool ranged = character == 0 || character == 1 || character == 4;
        if (character == 0 && lobby.transformRemaining[slot] > 0f) ranged = false;
        Vector3 delta = spider.root.position + Vector3.up*.85f - (actor.position + Vector3.up*1.35f);
        bool hit;
        if (ranged)
        {
            Vector3 aim = direction.normalized;
            float along = Vector3.Dot(delta, aim);
            Vector3 nearest = aim * along;
            float shotRange = character == 1 || character == 4 ? 240f : character == 2 ? 154f : 22f;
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
        float damage = (character == 1 || character == 4) ? 15f : GetSlotEffectiveStat(slot, 2);
        lobby.spiderHealth = Mathf.Max(0f, lobby.spiderHealth - damage);
        if (lobby.spiderHealth <= 0f) BeginSpiderDeath();
    }

    private void TriggerBasicAttack()
    {
        if(localPlayer==null || Time.time<attackCooldownUntil)return;
        float speed=Mathf.Max(1f,GetEffectiveStat(3));
        attackCooldownUntil=Time.time+30f/speed;
        Vector3 direction=GetCursorAimDirection(localPlayer.position);
        int character = selectedCharacter;
        if (character == 1 || character == 4)
        {
            if (currentMana < 5f) return;
            currentMana -= 5f;
            if (isHost)
            {
                lobby.mana[mySlot] = Mathf.Max(0f, lobby.mana[mySlot] - 5f);
                currentMana = lobby.mana[mySlot];
            }
            else SendToHost("MAGICMANA");
        }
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
        int character = Array.IndexOf(CharacterNames, lobby.characters[slot]);
        if (isHost && !IsMagicRangedCharacter(character)) TryHitSpider(slot, direction);
    }

    private void PlayAttackVisual(int slot,Vector3 direction)
    {
        if(!gamePlayers.TryGetValue(slot,out Transform actor)||actor==null)return;
        int character=Array.IndexOf(CharacterNames,lobby.characters[slot]);
        bool ranged=character==0||character==1||character==4;
        if(character==0&&lobby.transformRemaining[slot]>0)ranged=false;
        direction.Normalize();
        if(ranged)
        {
            if (character == 1 || character == 4)
            {
                GameObject orb=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                orb.name="Magic orb";
                orb.transform.position=actor.position+Vector3.up*1.45f+direction*.65f;
                orb.transform.localScale=Vector3.one*.34f;
                Collider orbCollider=orb.GetComponent<Collider>();if(orbCollider!=null)Destroy(orbCollider);
                Renderer orbRenderer=orb.GetComponent<Renderer>();
                orbRenderer.sharedMaterial=CombatMaterial(character==1
                    ? new Color(.25f,.65f,1f,1f)
                    : new Color(.78f,.35f,1f,1f));
                projectileEffects.Add(new ProjectileFx{
                    transform=orb.transform,
                    velocity=direction*18f,
                    remaining=24f,
                    homing=true,
                    ownerSlot=slot
                });
                return;
            }
            GameObject shot=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shot.name="Attack projectile";shot.transform.position=actor.position+Vector3.up*1.45f+direction*.75f;shot.transform.localScale=Vector3.one*.24f;
            Collider shotCollider=shot.GetComponent<Collider>();if(shotCollider!=null)Destroy(shotCollider);
            Renderer shotRenderer=shot.GetComponent<Renderer>();shotRenderer.sharedMaterial=CombatMaterial(new Color(.45f,.82f,1f));
            projectileEffects.Add(new ProjectileFx{transform=shot.transform,velocity=direction*22f,remaining=1.5f});
        }
        else
        {
            Vector3 flat=new Vector3(direction.x,0,direction.z);
            if(flat.sqrMagnitude<.01f)flat=actor.forward;else flat.Normalize();
            GameObject swipe=GameObject.CreatePrimitive(PrimitiveType.Cube);
            swipe.name="Melee attack";swipe.transform.position=actor.position+Vector3.up*1.15f+flat*.85f;swipe.transform.rotation=Quaternion.LookRotation(flat);swipe.transform.localScale=new Vector3(1.15f,.12f,.55f);
            Collider swipeCollider=swipe.GetComponent<Collider>();if(swipeCollider!=null)Destroy(swipeCollider);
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
            if (fx.homing && spider != null && spider.root != null && lobby.spiderHealth > 0f)
            {
                Vector3 target=spider.root.position+Vector3.up*.85f;
                Vector3 desired=(target-fx.transform.position).normalized*18f;
                fx.velocity=Vector3.Lerp(fx.velocity,desired,1f-Mathf.Exp(-5f*Time.deltaTime));
                if(fx.velocity.sqrMagnitude>.001f)
                    fx.transform.rotation=Quaternion.LookRotation(fx.velocity.normalized,Vector3.up);
                if (isHost && Vector3.Distance(fx.transform.position, target) < 1.25f)
                {
                    lobby.spiderHealth = Mathf.Max(0f, lobby.spiderHealth - 15f);
                    if (lobby.spiderHealth <= 0f) BeginSpiderDeath();
                    Destroy(fx.transform.gameObject);
                    projectileEffects.RemoveAt(i);
                    continue;
                }
            }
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
        string regen = label == "Здоровье" || label == "Мана" ? "  +1/с" : "";
        GUI.Label(new Rect(rect.x + 8*s, rect.y, rect.width - 16*s, rect.height), label + "  " + Mathf.RoundToInt(value) + " / " + Mathf.RoundToInt(maximum) + regen, small);
    }

    private void DrawAbilityHud(float s)
    {
        bool magicRanged = IsMagicRangedCharacter(selectedCharacter);
        string[] keys = magicRanged ? new[] { "Q", "ЛКМ", "E", "R" } : new[] { "Q", "ПКМ", "E", "R" };
        int[] costs = selectedCharacter == 2 ? LVAbilityManaCosts : magicRanged ? MagicRangedAbilityManaCosts : AbilityManaCosts;
        float[] durations = selectedCharacter == 2 ? LVAbilityCooldownDurations : magicRanged ? MagicRangedAbilityCooldownDurations : AbilityCooldownDurations;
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
            else if (selectedCharacter == 2 || magicRanged)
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
        if (IsMagicRangedCharacter(characterIndex)) return MagicRangedStats[statIndex];
        if (characterIndex == 2) return LVStats[statIndex];
        return 100f;
    }

    private static bool IsMagicRangedCharacter(int characterIndex) => characterIndex == 1 || characterIndex == 4;

    private static int AbilityManaCost(int characterIndex, int skill)
    {
        if (characterIndex == 2) return skill >= 0 && skill < LVAbilityManaCosts.Length ? LVAbilityManaCosts[skill] : 0;
        if (IsMagicRangedCharacter(characterIndex)) return skill >= 0 && skill < MagicRangedAbilityManaCosts.Length ? MagicRangedAbilityManaCosts[skill] : 0;
        return skill >= 0 && skill < AbilityManaCosts.Length ? AbilityManaCosts[skill] : 0;
    }

    private static float AbilityCooldownDuration(int characterIndex, int skill)
    {
        if (characterIndex == 2) return skill >= 0 && skill < LVAbilityCooldownDurations.Length ? LVAbilityCooldownDurations[skill] : 0f;
        if (IsMagicRangedCharacter(characterIndex)) return skill >= 0 && skill < MagicRangedAbilityCooldownDurations.Length ? MagicRangedAbilityCooldownDurations[skill] : 0f;
        return skill >= 0 && skill < AbilityCooldownDurations.Length ? AbilityCooldownDurations[skill] : 0f;
    }

    private float SlotBaseStat(int slot, int statIndex)
    {
        int characterIndex = slot >= 0 && slot < 5 && lobby.characters != null
            ? Array.IndexOf(CharacterNames, lobby.characters[slot]) : selectedCharacter;
        return CharacterBaseStat(characterIndex < 0 ? 0 : characterIndex, statIndex);
    }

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

    private float CurrentStat(int index) => CharacterBaseStat(selectedCharacter, index) + itemStatModifiers[index] + abilityStatModifiers[index];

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
        if ((selectedCharacter != 0 && selectedCharacter != 2 && !IsMagicRangedCharacter(selectedCharacter)) || skill < 0 || skill > 3 || abilityCooldowns[skill] > 0f) return;
        int cost = AbilityManaCost(selectedCharacter, skill);
        if (currentMana < cost) return;
        abilityCooldowns[skill] = AbilityCooldownDuration(selectedCharacter, skill);
        Vector3 aim = selectedCharacter == 2 ? GetCursorAimDirection(localPlayer != null ? localPlayer.position : Vector3.zero) : Vector3.forward;
        if (isHost) HandleAbilityCommand(mySlot, skill, aim);
        else
        {
            currentMana -= cost;
            if (skill != 1 && !IsMagicRangedCharacter(selectedCharacter)) ApplyAbilityEffect(mySlot, skill, aim);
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
        if (character != 0 && character != 2 && !IsMagicRangedCharacter(character)) return;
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
        EnsureStateArrays();
        int character = slot >= 0 && slot < 5
            ? Array.IndexOf(CharacterNames, lobby.characters[slot])
            : selectedCharacter;
        if (IsMagicRangedCharacter(character))
        {
            switch (skill)
            {
                case 0:
                    lobby.magicOrbitRemaining[slot] = 5f;
                    for (int line = 0; line < 8; line++) magicQLineHasHit[slot, line] = false;
                    EnsureMagicQOrbs(slot);
                    break;
                case 2:
                    lobby.magicWaveSequence[slot]++;
                    if (slot == mySlot) lastMagicWaveSequence[slot] = lobby.magicWaveSequence[slot];
                    SpawnMagicWave(slot, 10f, new Color(.25f, .75f, 1f, .72f));
                    if (isHost && spider != null && spider.root != null && lobby.spiderHealth > 0f &&
                        gamePlayers.TryGetValue(slot, out Transform waveOwner) && FlatDistance(waveOwner.position, spider.root.position) <= 10f)
                    {
                        lobby.spiderHealth = Mathf.Max(0f, lobby.spiderHealth - 20f);
                        if (lobby.spiderHealth <= 0f) BeginSpiderDeath();
                    }
                    break;
                case 3:
                    lobby.magicExplosionSequence[slot]++;
                    if (slot == mySlot) lastMagicExplosionSequence[slot] = lobby.magicExplosionSequence[slot];
                    SpawnMagicWave(slot, 15f, new Color(1f, .47f, .16f, .8f));
                    if (isHost && spider != null && spider.root != null && lobby.spiderHealth > 0f &&
                        gamePlayers.TryGetValue(slot, out Transform explosionOwner) && FlatDistance(explosionOwner.position, spider.root.position) <= 15f)
                    {
                        lobby.spiderHealth = Mathf.Max(0f, lobby.spiderHealth - 500f);
                        if (lobby.spiderHealth <= 0f) BeginSpiderDeath();
                    }
                    break;
            }
            return;
        }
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

    private void EnsureMagicQOrbs(int slot)
    {
        if (!gamePlayers.TryGetValue(slot, out Transform owner) || owner == null) return;
        if (magicQOrbs.TryGetValue(slot, out GameObject[] existing) && existing != null)
        {
            for (int i = 0; i < existing.Length; i++) if (existing[i] != null) return;
        }
        GameObject[] orbs = new GameObject[24];
        Color color = slot >= 0 && slot < 5 && lobby.characters[slot] == CharacterNames[4]
            ? new Color(.78f, .35f, 1f) : new Color(.25f, .65f, 1f);
        Material material = CombatMaterial(color);
        for (int i = 0; i < orbs.Length; i++)
        {
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Magic Q orbit orb";
            orb.transform.SetParent(owner, false);
            orb.transform.localScale = Vector3.one * .28f;
            Collider orbCollider = orb.GetComponent<Collider>();
            if (orbCollider != null) Destroy(orbCollider);
            orb.GetComponent<Renderer>().sharedMaterial = material;
            orbs[i] = orb;
        }
        magicQOrbs[slot] = orbs;
    }

    private void RemoveMagicQOrbs(int slot)
    {
        if (!magicQOrbs.TryGetValue(slot, out GameObject[] orbs)) return;
        if (orbs != null)
            for (int i = 0; i < orbs.Length; i++) if (orbs[i] != null) Destroy(orbs[i]);
        magicQOrbs.Remove(slot);
    }

    private void SpawnMagicWave(int slot, float radius, Color color)
    {
        if (!gamePlayers.TryGetValue(slot, out Transform owner) || owner == null) return;
        GameObject wave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wave.name = radius >= 15f ? "Magic explosion" : "Magic wave";
        wave.transform.position = owner.position + Vector3.up * .12f;
        wave.transform.localScale = new Vector3(.1f, .035f, .1f);
        Collider waveCollider = wave.GetComponent<Collider>();
        if (waveCollider != null) Destroy(waveCollider);
        wave.GetComponent<Renderer>().sharedMaterial = CombatMaterial(color);
        waveEffects.Add(new WaveFx { transform = wave.transform, duration = .65f, radius = radius, elapsed = 0f });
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
        EnsureStateArrays();
        SyncSpider();
        for(int i=0;i<5;i++)
        {
            SyncCompanionDog(i);SyncTransformation(i);
            if (lobby.lvBananaRemaining[i] > 0f) EnsureLVBananas(i);
            else RemoveLVBananas(i);
            if (lobby.magicOrbitRemaining[i] > 0f) EnsureMagicQOrbs(i);
            else RemoveMagicQOrbs(i);
            if (gamePlayers.TryGetValue(i, out Transform eventOwner) && eventOwner != null)
            {
                if (lobby.magicWaveSequence[i] > lastMagicWaveSequence[i])
                {
                    lastMagicWaveSequence[i] = lobby.magicWaveSequence[i];
                    SpawnMagicWave(i, 10f, new Color(.25f, .75f, 1f, .72f));
                }
                if (lobby.magicExplosionSequence[i] > lastMagicExplosionSequence[i])
                {
                    lastMagicExplosionSequence[i] = lobby.magicExplosionSequence[i];
                    SpawnMagicWave(i, 15f, new Color(1f, .47f, .16f, .8f));
                }
            }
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

    private void UpdateCombatVisuals()
    {
        foreach (KeyValuePair<int, GameObject[]> pair in magicQOrbs)
        {
            if (!gamePlayers.TryGetValue(pair.Key, out Transform owner) || owner == null || pair.Value == null) continue;
            float spin = Time.time * 170f * Mathf.Deg2Rad;
            for (int line = 0; line < 8; line++)
            {
                float angle = spin + line * Mathf.PI / 4f;
                for (int ball = 0; ball < 3; ball++)
                {
                    int index = line * 3 + ball;
                    GameObject orb = pair.Value[index];
                    if (orb == null) continue;
                    float radius = 1f + ball * .55f;
                    orb.transform.localPosition = Vector3.up * 1.1f +
                        new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                }
            }
        }
        for (int i = waveEffects.Count - 1; i >= 0; i--)
        {
            WaveFx wave = waveEffects[i];
            if (wave.transform == null) { waveEffects.RemoveAt(i); continue; }
            wave.elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(wave.elapsed / wave.duration);
            float diameter = Mathf.Lerp(.2f, wave.radius * 2f, progress);
            wave.transform.localScale = new Vector3(diameter, .035f, diameter);
            if (progress >= 1f)
            {
                Destroy(wave.transform.gameObject);
                waveEffects.RemoveAt(i);
            }
        }
        foreach (KeyValuePair<int, GameObject[]> pair in lvQBananas)
        {
            if (!gamePlayers.TryGetValue(pair.Key, out Transform owner) || owner == null || pair.Value == null) continue;
            float angleStep = Mathf.PI * 2f / Mathf.Max(1, pair.Value.Length);
            float spin = Time.time * 2.2f;
            for (int i = 0; i < pair.Value.Length; i++)
            {
                GameObject banana = pair.Value[i];
                if (banana == null) continue;
                float angle = spin + i * angleStep;
                Vector3 target = Vector3.up * (1f + Mathf.Sin(Time.time * 4f + i) * .12f)
                    + new Vector3(Mathf.Cos(angle) * 8.75f, 0f, Mathf.Sin(angle) * 8.75f);
                banana.transform.localPosition = Vector3.Lerp(banana.transform.localPosition, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
                banana.transform.localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 24f * Mathf.Sin(Time.time * 5f + i));
                banana.transform.localScale = Vector3.one * (1.15f + Mathf.Abs(Mathf.Sin(Time.time * 6f + i)) * .18f);
            }
        }
        foreach(KeyValuePair<int,GameObject> pair in companionDogs)
        {
            if(pair.Value==null||!gamePlayers.TryGetValue(pair.Key,out Transform owner))continue;
            float attackSpeed=1.5f+(lobby.teamBuffRemaining>0?lobby.teamBuffBonus/30f:0f);
            float phase=Time.time*attackSpeed*Mathf.PI*2f;
            Vector3 followPosition=owner.position-owner.forward*.9f+owner.right*.85f+Vector3.up*.2f;
            bool chasing=spider!=null&&spider.root!=null&&lobby.spiderHealth>0f&&FlatDistance(owner.position,spider.root.position)<=9f;
            Vector3 destination=followPosition;
            Vector3 facing=owner.forward;
            if(chasing)
            {
                Vector3 toSpider=spider.root.position-pair.Value.transform.position;
                toSpider.y=0f;
                if(toSpider.sqrMagnitude>.001f)
                {
                    facing=toSpider.normalized;
                    destination=spider.root.position-facing*1.15f+Vector3.up*.2f;
                }
            }
            Vector3 previous=pair.Value.transform.position;
            pair.Value.transform.position=Vector3.MoveTowards(previous,destination,(chasing?4.5f:6f)*Time.deltaTime);
            bool walking=(pair.Value.transform.position-previous).sqrMagnitude>.0001f;
            bool inAttackRange=chasing&&FlatDistance(pair.Value.transform.position,spider.root.position)<=1.7f;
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
            lobby.spiderX = 0f;
            lobby.spiderZ = 11f;
            lobby.spiderYaw = 180f;
            lobby.spiderHealth = 50f;
        }
        SyncSpider();
        Camera camera = Camera.main;
        if (camera != null)
        {
            camera.enabled = true;
            camera.cullingMask = ~0 & ~(1 << 30);
            camera.fieldOfView = 62f;
        }
        cameraYaw = localPlayer != null ? localPlayer.eulerAngles.y : 0f;
        if (mySlot >= 0 && mySlot < 5) currentMana = lobby.mana[mySlot];
        cameraPitch = 60f;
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
        if (!isHost)
        {
            currentHealth = Mathf.Min(GetEffectiveStat(0), currentHealth + Time.deltaTime);
            currentMana = Mathf.Min(GetEffectiveStat(1), currentMana + Time.deltaTime);
        }
        else if (mySlot >= 0) { currentHealth = lobby.health[mySlot]; currentMana = lobby.mana[mySlot]; }
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) { UpdateStamina(false); ApplyNetworkPlayerTransforms(); AnimateWalkRigs(false); return; }
        if (keyboard.iKey.wasPressedThisFrame) SetStatsVisible(!statsVisible);
        if (keyboard.escapeKey.wasPressedThisFrame && statsVisible) SetStatsVisible(false);
        if (!statsVisible && (selectedCharacter == 0 || selectedCharacter == 2 || IsMagicRangedCharacter(selectedCharacter)))
        {
            if (keyboard.qKey.wasPressedThisFrame) TryUseAbility(0);
            if (keyboard.eKey.wasPressedThisFrame) TryUseAbility(2);
            if (keyboard.rKey.wasPressedThisFrame) TryUseAbility(3);
        }
        Mouse abilityMouse = Mouse.current;
        if (!statsVisible && selectedCharacter == 0 && abilityMouse != null && abilityMouse.rightButton.wasPressedThisFrame) TryUseAbility(1);
        if (!statsVisible && selectedCharacter == 2 && abilityMouse != null && abilityMouse.rightButton.wasPressedThisFrame)
        {
            Vector3 beamAim = GetCursorAimDirection(localPlayer != null ? localPlayer.position : Vector3.zero);
            if (isHost)
            {
                if (mySlot >= 0 && lobby.mana[mySlot] >= 1f)
                {
                    lobby.mana[mySlot] -= 1f;
                    currentMana = lobby.mana[mySlot];
                    TryLVBeam(mySlot, beamAim);
                    BroadcastState();
                }
            }
            else if (currentMana >= 1f)
            {
                currentMana -= 1f;
                TryLVBeam(mySlot, beamAim);
                SendToHost("LVBEAM|" + beamAim.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "|" + beamAim.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "|" + beamAim.z.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            }
        }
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
        if (lobby.posX == null || lobby.posX.Length != 5) lobby.posX = new float[5];
        if (lobby.posZ == null || lobby.posZ.Length != 5) lobby.posZ = new float[5];
        if (lobby.yaw == null || lobby.yaw.Length != 5) lobby.yaw = new float[5];
        if (lobby.mana == null || lobby.mana.Length != 5) lobby.mana = new float[5];
        if (lobby.health == null || lobby.health.Length != 5) lobby.health = new float[5];
        if (lobby.shieldRemaining == null || lobby.shieldRemaining.Length != 5) lobby.shieldRemaining = new float[5];
        if (lobby.revealRemaining == null || lobby.revealRemaining.Length != 5) lobby.revealRemaining = new float[5];
        if (lobby.transformRemaining == null || lobby.transformRemaining.Length != 5) lobby.transformRemaining = new float[5];
        if (lobby.lvBananaRemaining == null || lobby.lvBananaRemaining.Length != 5) lobby.lvBananaRemaining = new float[5];
        if (lobby.lvInvisibleRemaining == null || lobby.lvInvisibleRemaining.Length != 5) lobby.lvInvisibleRemaining = new float[5];
        if (lobby.magicOrbitRemaining == null || lobby.magicOrbitRemaining.Length != 5) lobby.magicOrbitRemaining = new float[5];
        if (lobby.magicWaveSequence == null || lobby.magicWaveSequence.Length != 5) lobby.magicWaveSequence = new int[5];
        if (lobby.magicExplosionSequence == null || lobby.magicExplosionSequence.Length != 5) lobby.magicExplosionSequence = new int[5];
        if (lobby.dogActive == null || lobby.dogActive.Length != 5) lobby.dogActive = new bool[5];
        if (lobby.dogRemaining == null || lobby.dogRemaining.Length != 5) lobby.dogRemaining = new float[5];
        if (lobby.dogHealth == null || lobby.dogHealth.Length != 5) lobby.dogHealth = new float[5];
        if (lobby.attackSequence == null || lobby.attackSequence.Length != 5) lobby.attackSequence = new int[5];
        if (lobby.attackDirX == null || lobby.attackDirX.Length != 5) lobby.attackDirX = new float[5];
        if (lobby.attackDirY == null || lobby.attackDirY.Length != 5) lobby.attackDirY = new float[5];
        if (lobby.attackDirZ == null || lobby.attackDirZ.Length != 5) lobby.attackDirZ = new float[5];
    }

    private void TickHostCombatState()
    {
        float dt = Time.deltaTime;
        bool changed = false;
        for (int i=0;i<5;i++)
        {
            if (string.IsNullOrEmpty(lobby.names[i])) continue;
            float oldMana = lobby.mana[i], oldHealth = lobby.health[i];
            lobby.mana[i] = Mathf.Min(SlotBaseStat(i,1), lobby.mana[i] + dt);
            lobby.health[i] = Mathf.Min(SlotBaseStat(i,0), lobby.health[i] + dt);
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
            if (lobby.magicOrbitRemaining[i] > 0f)
            {
                lobby.magicOrbitRemaining[i] = Mathf.Max(0f, lobby.magicOrbitRemaining[i] - dt);
                changed = true;
                if (lobby.magicOrbitRemaining[i] <= 0f) RemoveMagicQOrbs(i);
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
                if (pair.Value == null || lobby.health[pair.Key] <= 0f) continue;
                float distance = FlatDistance(spider.root.position, pair.Value.position);
                if (distance < closest) { closest = distance; target = pair.Value; targetSlot = pair.Key; }
            }
            foreach (KeyValuePair<int,GameObject> pair in companionDogs)
            {
                if (pair.Value == null || !lobby.dogActive[pair.Key] || lobby.dogHealth[pair.Key] <= 0f) continue;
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
                                lobby.health[targetSlot] = Mathf.Max(0f, lobby.health[targetSlot] - damage);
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
                if (FlatDistance(dog.transform.position, spider.root.position) > 1.7f || Time.time < dogNextAttackTime[slot]) continue;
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
            for (int slot = 0; slot < 5 && lobby.spiderHealth > 0f; slot++)
            {
                if (lobby.magicOrbitRemaining[slot] <= 0f ||
                    !gamePlayers.TryGetValue(slot, out Transform owner) || owner == null) continue;
                Vector3 offset = spider.root.position - owner.position;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distance < .5f || distance > 2.5f) continue;
                float targetAngle = Mathf.Atan2(offset.z, offset.x) * Mathf.Rad2Deg;
                float spinDegrees = Time.time * 170f;
                for (int line = 0; line < 8; line++)
                {
                    if (magicQLineHasHit[slot, line]) continue;
                    float lineAngle = spinDegrees + line * 45f;
                    if (Mathf.Abs(Mathf.DeltaAngle(lineAngle, targetAngle)) > 18f) continue;
                    magicQLineHasHit[slot, line] = true;
                    lobby.spiderHealth = Mathf.Max(0f, lobby.spiderHealth - 15f);
                    changed = true;
                }
            }
            if (lobby.spiderHealth <= 0f) BeginSpiderDeath();
        }
        if (lobby.teamBuffRemaining > 0)
        {
            lobby.teamBuffRemaining = Mathf.Max(0,lobby.teamBuffRemaining-dt); changed = true;
            if(lobby.teamBuffRemaining<=0)
                foreach(int owner in new List<int>(dogAttackDamage.Keys)) dogAttackDamage[owner]=15f+(dogMaximumHealth[owner]-50f)*2f;
        }
        SyncAuraObjects();
        if (mySlot >= 0) { currentMana = lobby.mana[mySlot]; currentHealth = lobby.health[mySlot]; }
        hostCombatBroadcastTimer += dt;
        if (hostCombatBroadcastTimer >= .15f && changed) { hostCombatBroadcastTimer = 0; BroadcastState(); }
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
        else if (parts[0] == "MAGICMANA")
        {
            if (lobby.mana[item.slot] >= 5f)
                lobby.mana[item.slot] -= 5f;
        }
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
