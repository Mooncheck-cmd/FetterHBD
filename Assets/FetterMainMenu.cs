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
    private float previewYaw;
    private float dialogueStartedAt;
    private float transitionStartedAt;
    private bool transitionActive;
    private int lastNovelLine = -1;
    private float movementSendTimer;
    private float cameraYaw;
    private float cameraPitch = 15f;
    private bool statsVisible;
    private bool gameplayBuilt;
    private Transform localPlayer;
    private Transform gameRoot;
    private readonly Dictionary<int, Transform> gamePlayers = new Dictionary<int, Transform>();
    private readonly Dictionary<int, WalkRig> walkRigs = new Dictionary<int, WalkRig>();
    private readonly float[] baseStats = { 100, 100, 100, 100, 100, 100, 100 };
    private readonly float[] itemStatModifiers = new float[7];
    private readonly float[] abilityStatModifiers = new float[7];
    private float started;
    private float volume = 0.75f;
    private const int Port = 47777;
    private static readonly string[] NovelLines = { "Всем привет", "я играю", "в майнкрафт" };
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

    private void Update()
    {
        ProcessNetwork();
        if (characterPreviewRoot != null)
        {
            if (page == Page.Lobby) previewYaw = (previewYaw + 16f * Time.deltaTime) % 360f;
            characterPreviewRoot.rotation = Quaternion.Euler(0, page == Page.Lobby ? previewYaw : 0f, 0);
            bool showPreview = page == Page.Lobby || (page == Page.Gameplay && statsVisible);
            characterPreviewRoot.gameObject.SetActive(showPreview);
            if (characterPreviewCamera != null) characterPreviewCamera.enabled = showPreview;
        }
        if (page == Page.Gameplay) UpdateGameplay();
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
        else if (page == Page.Gameplay) DrawGameplay(s);
        else DrawSubpage(panel, s);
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
        for (int i = 0; i < 4; i++)
        {
            Rect slot = new Rect(centerX + i*(abilityW+abilityGap), panel.y + 100*s, abilityW, 64*s);
            GUI.DrawTexture(slot, buttonTexture);
            GUI.Label(slot, new[] { "Q", "W", "E", "R" }[i], small);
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
            GUI.Label(new Rect(statX + statW - 58*s, y, 58*s, rowH), Mathf.RoundToInt(CurrentStat(i)).ToString(), small);
        }
        if (GUI.Button(new Rect(panel.xMax - 150*s, panel.yMax - 56*s, 126*s, 42*s), "Закрыть  I", button)) SetStatsVisible(false);
    }

    private float CurrentStat(int index) => baseStats[index] + itemStatModifiers[index] + abilityStatModifiers[index];

    public void AddStatModifier(int statIndex, float amount, bool fromAbility)
    {
        if (statIndex < 0 || statIndex >= baseStats.Length) return;
        if (fromAbility) abilityStatModifiers[statIndex] += amount;
        else itemStatModifiers[statIndex] += amount;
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
        Camera camera = Camera.main;
        if (camera != null)
        {
            camera.enabled = true;
            camera.cullingMask = ~0 & ~(1 << 30);
            camera.fieldOfView = 62f;
        }
        cameraYaw = localPlayer != null ? localPlayer.eulerAngles.y : 0f;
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
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) { ApplyNetworkPlayerTransforms(); AnimateWalkRigs(false); return; }
        if (keyboard.iKey.wasPressedThisFrame) SetStatsVisible(!statsVisible);
        if (keyboard.escapeKey.wasPressedThisFrame && statsVisible) SetStatsVisible(false);
        if (statsVisible)
        {
            ApplyNetworkPlayerTransforms(); AnimateWalkRigs(false); UpdateGameplayCamera(); return;
        }

        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            Vector2 delta = mouse.delta.ReadValue();
            cameraYaw += delta.x * .12f;
            cameraPitch = Mathf.Clamp(cameraPitch - delta.y * .10f, -8f, 36f);
        }
        if (localPlayer == null) return;

        Vector3 forward = Quaternion.Euler(0, cameraYaw, 0) * Vector3.forward;
        Vector3 right = Quaternion.Euler(0, cameraYaw, 0) * Vector3.right;
        Vector3 movement = Vector3.zero;
        if (keyboard.wKey.isPressed) movement += forward;
        if (keyboard.sKey.isPressed) movement -= forward;
        if (keyboard.dKey.isPressed) movement += right;
        if (keyboard.aKey.isPressed) movement -= right;
        if (movement.sqrMagnitude > .001f)
        {
            movement.Normalize();
            float speed = Mathf.Max(.1f, CurrentStat(6) / 100f * 4f);
            localPlayer.position += movement * speed * Time.deltaTime;
            Quaternion desiredRotation = Quaternion.LookRotation(movement, Vector3.up);
            localPlayer.rotation = Quaternion.Slerp(localPlayer.rotation, desiredRotation, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
        UpdateGameplayCamera();
        ApplyNetworkPlayerTransforms();
        AnimateWalkRigs(movement.sqrMagnitude > .001f);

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
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = visible;
    }

    private void EnsureStateArrays()
    {
        if (lobby.posX == null || lobby.posX.Length != 5) lobby.posX = new float[5];
        if (lobby.posZ == null || lobby.posZ.Length != 5) lobby.posZ = new float[5];
        if (lobby.yaw == null || lobby.yaw.Length != 5) lobby.yaw = new float[5];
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
            if (isHost) { lobby.characters[mySlot] = CharacterNames[selectedCharacter]; lobby.confirmed[mySlot] = false; BroadcastState(); }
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
            lobby = new LobbyState(); lobby.names[0] = nickname; lobby.characters[0] = CharacterNames[selectedCharacter];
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
        if (parts[0] == "JOIN" && parts.Length > 1) { lobby.names[item.slot] = parts[1]; lobby.characters[item.slot] = CharacterNames[0]; }
        else if (parts[0] == "PICK" && parts.Length > 1 && Array.IndexOf(CharacterNames, parts[1]) >= 0)
        { lobby.characters[item.slot] = parts[1]; lobby.confirmed[item.slot] = false; }
        else if (parts[0] == "CONFIRM") lobby.confirmed[item.slot] = true;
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
