using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

/// <summary>Procedural voxel title screen for the project's first scene.</summary>
public sealed class FetterMainMenu : MonoBehaviour
{
    private enum Page { Home, Story, Join, Load, Settings, Lobby }
    [Serializable] private sealed class LobbyState
    {
        public string[] names = new string[5];
        public string[] characters = new string[5];
        public bool[] confirmed = new bool[5];
        public bool started;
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
    private Page page;
    private readonly List<Transform> treeLayers = new List<Transform>();
    private readonly List<Transform> grass = new List<Transform>();
    private GUIStyle title, subtitle, button, small, panelTitle;
    private Texture2D panelTexture, buttonTexture, hoverTexture;
    private Transform characterPreviewRoot;
    private GameObject characterPreviewModel;
    private Camera characterPreviewCamera;
    private RenderTexture characterPreviewTexture;
    private float previewYaw;
    private float started;
    private float volume = 0.75f;
    private const int Port = 47777;
    private static readonly string[] CharacterNames = { "gitanial", "Mooncheck", "LV", "Fetter", "Teodoro" };
    private static readonly string[] CharacterModelFiles = { "Character01_Uniform", "Character02_HoodedParka", "Character03_GlassesPortrait", "Character04_BlackTee", "Character05_LongCoat" };
    private string nickname;
    private string address = "127.0.0.1";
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
    }

    private Texture2D Solid(Color c)
    {
        var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t;
    }

    private void Update()
    {
        ProcessNetwork();
        if (characterPreviewRoot != null)
        {
            previewYaw = (previewYaw + 16f * Time.deltaTime) % 360f;
            characterPreviewRoot.rotation = Quaternion.Euler(0, previewYaw, 0);
            characterPreviewRoot.gameObject.SetActive(page == Page.Lobby);
            if (characterPreviewCamera != null) characterPreviewCamera.enabled = page == Page.Lobby;
        }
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
        else DrawSubpage(panel, s);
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
            if (isHost && AllConfirmed()) { lobby.started = true; BroadcastState(); }
            else if (isHost) { lobby.confirmed[mySlot] = true; BroadcastState(); }
            else SendToHost("CONFIRM");
        }
        if (isHost && !AllConfirmed()) GUI.Label(new Rect(rightX, charY + Mathf.Min(350*s, h*.52f), rightW, 48*s), "Ждём подтверждения всех игроков", small);
        if (lobby.started) GUI.Label(new Rect(rightX, charY + Mathf.Min(350*s, h*.52f), rightW, 48*s), "Игра запущена", small);
        if (!string.IsNullOrEmpty(networkMessage)) GUI.Label(new Rect(w*.08f, h*.82f, w*.84f, 34*s), networkMessage, small);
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
        characterPreviewRoot.SetParent(transform, true);
        characterPreviewRoot.rotation = Quaternion.Euler(0, previewYaw, 0);
        characterPreviewTexture = new RenderTexture(512, 768, 24, RenderTextureFormat.ARGB32);
        characterPreviewTexture.name = "Character preview texture";
        characterPreviewTexture.Create();
        GameObject cameraObject = new GameObject("Character preview camera");
        cameraObject.transform.SetParent(transform, true);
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
            if (candidate.name == "Selected character preview" || candidate.name == "Character preview camera")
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
            lobby = new LobbyState(); lobby.names[0] = nickname; lobby.characters[0] = CharacterNames[selectedCharacter];
            networkMessage = "Ожидание игроков · порт " + Port; page = Page.Lobby;
        }
        catch (Exception e) { networkMessage = "Не удалось создать лобби: " + e.Message; }
    }

    private void JoinHost()
    {
        if (!SaveNickname()) return;
        try
        {
            client = new TcpClient(); client.NoDelay = true; client.Connect(address.Trim(), Port);
            clientWriter = new StreamWriter(client.GetStream(), Encoding.UTF8) { AutoFlush = true };
            clientWriter.WriteLine("JOIN|" + nickname); page = Page.Lobby; isHost = false; mySlot = -1;
            networkMessage = "Подключено к " + address.Trim();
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
        string[] parts = item.line.Split(new[] { '|' }, 2);
        if (parts[0] == "JOIN" && parts.Length > 1) { lobby.names[item.slot] = parts[1]; lobby.characters[item.slot] = CharacterNames[0]; }
        else if (parts[0] == "PICK" && parts.Length > 1 && Array.IndexOf(CharacterNames, parts[1]) >= 0)
        { lobby.characters[item.slot] = parts[1]; lobby.confirmed[item.slot] = false; }
        else if (parts[0] == "CONFIRM") lobby.confirmed[item.slot] = true;
        BroadcastState();
    }

    private void HandleClientMessage(string line)
    {
        if (line == "DISCONNECTED") { networkMessage = "Соединение с хостом потеряно"; StopNetwork(false); page = Page.Story; return; }
        if (string.IsNullOrEmpty(line)) return;
        try
        {
            lobby = JsonUtility.FromJson<LobbyState>(line);
            for (int i = 0; i < 5; i++) if (lobby.names[i] == nickname) { mySlot = i; break; }
            if (mySlot >= 0 && !string.IsNullOrEmpty(lobby.characters[mySlot]))
            {
                int index = Array.IndexOf(CharacterNames, lobby.characters[mySlot]);
                if (index >= 0 && index != selectedCharacter) { selectedCharacter = index; SetCharacterPreview(index); }
            }
            if (lobby.started) networkMessage = "Все готовы! Лобби запущено.";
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
