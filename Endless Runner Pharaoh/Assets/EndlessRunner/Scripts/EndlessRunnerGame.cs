using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

// Controls the simple runner: scene setup, spawning, score and menu UI.
public partial class EndlessRunnerGame : MonoBehaviour
{
    [Header("Scene objects (visible and editable in the Hierarchy)")]
    [SerializeField] GameObject playerObject;
    [SerializeField] Transform environmentRoot, backgroundRoot, sunRoot, mountainsRoot, palmTreesRoot;
    [SerializeField] Transform bridgeRoot, groundRoot, supportPillarsRoot;
    [SerializeField] Transform gameplayRoot, managersRoot, audioManagerRoot, obstacleRoot, coinRoot, hudRoot;
    [SerializeField] Canvas gameCanvas;
    [SerializeField] GameObject bridgeSegmentPrefab;
    [SerializeField] Transform[] groundTiles = new Transform[4];
    [SerializeField] Transform[] backgroundTiles = new Transform[2];
    [SerializeField] List<Transform> sceneryPalms = new List<Transform>();
    [SerializeField] List<Transform> scenerySupports = new List<Transform>();

    [Header("Reusable prefabs")]
    public GameObject obstaclePrefab, coinPrefab;

    [Header("Player visuals and audio")]
    public Sprite[] runFrames;
    public Sprite jumpFrame;
    public AudioClip jumpSound, coinSound, hitSound;
    public AudioClip gameMusic, gameOverMusic;

    [Header("World sprites")]
    public Sprite backgroundSprite, groundSprite, bridgeSurfaceSprite, obstacleSprite, coinSprite;
    public Sprite skySprite, sunSprite, palmTreeA, palmTreeB;
    public Sprite[] stoneBlocks, supportPillars;

    [Header("Gameplay tuning")]
    [SerializeField] float bridgeHeight = -2.4f;
    [SerializeField] float playerX = -5f;
    [SerializeField] float bridgeSegmentWidth = 6.24f;
    [SerializeField] float bridgeThickness = 3.05f;
    [SerializeField] float bridgeWalkSurfaceThickness = 0.14f;
    [SerializeField] float pillarSpacing = 3.12f;
    [SerializeField] Vector3 playerScale = new Vector3(0.42f, 0.42f, 0.42f);
    [SerializeField] Vector2 playerColliderSize = new Vector2(0.8f, 1.3f);
    [SerializeField] float playerGravity = 3f;
    [SerializeField] float jumpVelocity = 9f;
    [SerializeField, Range(1, 3)] int maxJumpCount = 2;
    [SerializeField] float initialSpeed = 7f;
    [SerializeField] float speedPerScore = 0.015f;
    [SerializeField] Vector2 obstacleSpawnInterval = new Vector2(1.6f, 2.5f);
    [SerializeField] float obstacleSpawnX = 11f;
    [SerializeField] float obstacleSpawnHeight = 0f;
    [SerializeField] Vector2 coinSpacing = new Vector2(1.55f, 0.45f);
    [SerializeField] float coinSpawnX = 11f;
    [SerializeField] float coinScale = 0.8f;
    [SerializeField] float coinHeightBesideBridge = 0.8f;
    [SerializeField] float coinArcHeight = 1.65f;
    [SerializeField] float coinSideOffset = 3.1f;
    [SerializeField] float coinPatternChance = 0.5f;
    [SerializeField] int scoreForDoubleMultiplier = 100;
    [SerializeField] float musicVolume = 0.45f;
    [SerializeField] float mountainParallax = 0.15f;
    [SerializeField] float palmParallax = 0.35f;
    [SerializeField] float palmLoopWidth = 42f;
    [SerializeField] float palmLeftLimit = -14f;
    [SerializeField] Vector3 sunPosition = new Vector3(0f, 1.3f, 4f);
    [SerializeField] float sunScale = 2.75f;
    [SerializeField] Color sunColor = new Color(1f, 0.9f, 0.18f, 1f);

    [SerializeField] GameObject menuPanel, gameOverPanel;
    [SerializeField] Text bestLabel, gameOverLabel, hudLabel, scoreLabel, timerLabel, coinCountLabel;
    [SerializeField] Image coinIcon;
    [SerializeField] AudioSource musicSource, audioSource;
    [SerializeField] SpriteRenderer playerRenderer;
    [SerializeField] Rigidbody2D playerBody;
    [SerializeField] BoxCollider2D playerCollider;
    readonly List<GameObject> movingObjects = new List<GameObject>();
    float spawnTimer, frameTimer, score, elapsedTime;
    Vector2 playerStartPosition;
    int coins, best;
    int jumpsRemaining;
    bool playing;

    void Start()
    {
        best = PlayerPrefs.GetInt(BestKey, 0);
        ResolveSceneObjects();
        if (!playerObject || !playerBody || !playerCollider || !playerRenderer || !gameCanvas || !groundRoot) {
            Debug.LogError("Editable scene objects are missing. Use the Endless Runner Game component menu: Build Editable Scene Objects.", this);
            enabled = false;
            return;
        }
        playerStartPosition = playerObject.transform.position;
        SnapPlayerToBridge();
        playerStartPosition = playerObject.transform.position;
        // The shipped scene stores the legacy three-jump value.
        maxJumpCount=2;
        PrepareArt();
        CreateMenus();
#if RUNNER_SMOKE
        StartCoroutine(Smoke());
#endif
        if (musicSource) { musicSource.Stop(); musicSource.loop = true; musicSource.volume = musicVolume; }
    }

#if UNITY_EDITOR
    [ContextMenu("Build Editable Scene Objects")]
    public void BuildEditableSceneObjects()
    {
        if (playerObject || groundRoot || backgroundRoot || gameCanvas) {
            return;
        }

        best = PlayerPrefs.GetInt(BestKey, 0);
        MakeWorld();
        MakePlayer();
        MakeUI();
        if (obstaclePrefab) {
            var obstaclePreview = UnityEditor.PrefabUtility.InstantiatePrefab(obstaclePrefab, obstacleRoot) as GameObject;
            if (obstaclePreview) {
                obstaclePreview.name = "Obstacle Prefab Preview";
                var sr = obstaclePreview.GetComponent<SpriteRenderer>();
                obstaclePreview.transform.localPosition = new Vector3(100f, bridgeHeight + (sr ? sr.bounds.extents.y : 0.5f) + obstacleSpawnHeight, 0f);
            }
        }
        if (coinPrefab) {
            var coinPreview = UnityEditor.PrefabUtility.InstantiatePrefab(coinPrefab, coinRoot) as GameObject;
            if (coinPreview) { coinPreview.name = "Coin Prefab Preview"; coinPreview.transform.localPosition = new Vector3(102f, bridgeHeight + coinHeightBesideBridge, 0f); }
        }
        gameObject.name = "GameManager";
        transform.SetParent(managersRoot, false);
        var audioManager = new GameObject("AudioManager");
        audioManager.transform.SetParent(managersRoot, false);
        audioManagerRoot = audioManager.transform;
        audioSource = audioManager.AddComponent<AudioSource>();
        musicSource = audioManager.AddComponent<AudioSource>();
        musicSource.playOnAwake = false; musicSource.loop = true; musicSource.volume = musicVolume;

        Camera cam = Camera.main;
        if (cam) { cam.orthographic = true; cam.orthographicSize = 5f; cam.transform.position = new Vector3(0, 0, -10); }
        var sceneView = UnityEditor.SceneView.lastActiveSceneView;
        if (sceneView) {
            sceneView.in2DMode = true;
            sceneView.LookAt(Vector3.zero, Quaternion.identity, 12f, false, false);
            sceneView.Repaint();
        }
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(gameObject.scene);
        if (UnityEditor.SceneView.lastActiveSceneView)
            UnityEditor.SceneView.lastActiveSceneView.Frame(new Bounds(Vector3.zero, new Vector3(24f, 11f, 0f)), false);
    }
#endif

    void ResolveSceneObjects()
    {
        if (!playerObject) playerObject = GameObject.Find("Gameplay/Pharaoh");
        if (!playerObject) playerObject = GameObject.Find("Player");
        if (playerObject) {
            if (!playerBody) playerBody = playerObject.GetComponent<Rigidbody2D>();
            if (!playerCollider) playerCollider = playerObject.GetComponent<BoxCollider2D>();
            if (!playerRenderer) playerRenderer = playerObject.GetComponentInChildren<SpriteRenderer>();
            var events = playerObject.GetComponent<RunnerPlayerEvents>();
            if (events) events.SetGame(this);
        }
        if (!groundRoot) { var root = GameObject.Find("Environment/Bridge/BridgeSurface"); if (root) groundRoot = root.transform; }
        if (!groundRoot) { var root = GameObject.Find("Ground"); if (root) groundRoot = root.transform; }
        if (!backgroundRoot) { var root = GameObject.Find("Environment/Background"); if (root) backgroundRoot = root.transform; }
        if (!backgroundRoot) { var root = GameObject.Find("Background"); if (root) backgroundRoot = root.transform; }
        if (!obstacleRoot) { var root = GameObject.Find("Gameplay/Obstacles"); if (root) obstacleRoot = root.transform; }
        if (!obstacleRoot) { var root = GameObject.Find("Obstacles"); if (root) obstacleRoot = root.transform; }
        if (!coinRoot) { var root = GameObject.Find("Gameplay/Coins"); if (root) coinRoot = root.transform; }
        if (!coinRoot) { var root = GameObject.Find("Coins"); if (root) coinRoot = root.transform; }
        if (!gameCanvas) { var canvas = GameObject.Find("UI"); if (canvas) gameCanvas = canvas.GetComponent<Canvas>(); }
        if (gameCanvas) {
            if (!menuPanel) menuPanel = gameCanvas.transform.Find("Main Menu")?.gameObject;
            if (!gameOverPanel) gameOverPanel = gameCanvas.transform.Find("Game Over Panel")?.gameObject;
            if (!bestLabel && menuPanel) bestLabel = menuPanel.transform.Find("Best Score")?.GetComponent<Text>();
            if (!gameOverLabel && gameOverPanel) gameOverLabel = gameOverPanel.transform.Find("Final Results")?.GetComponent<Text>();
            if (!hudRoot) { var hud = gameCanvas.transform.Find("HUD"); if (hud) hudRoot = hud; }
            Transform hudParent = hudRoot ? hudRoot : gameCanvas.transform;
            if (!hudLabel) hudLabel = hudParent.Find("Multiplier")?.GetComponent<Text>();
            if (!scoreLabel) scoreLabel = hudParent.Find("Score")?.GetComponent<Text>();
            if (!timerLabel) timerLabel = hudParent.Find("Timer")?.GetComponent<Text>();
            if (!coinCountLabel) coinCountLabel = hudParent.Find("CoinCounter")?.GetComponent<Text>();
            if (!coinIcon) coinIcon = hudParent.Find("Coin Icon")?.GetComponent<Image>();
        }
        if (groundTiles == null || groundTiles.Length != 4) groundTiles = new Transform[4];
        if (backgroundTiles == null || backgroundTiles.Length != 2) backgroundTiles = new Transform[2];
        if (groundRoot) for (int i = 0; i < groundTiles.Length; i++)
            if (!groundTiles[i]) { var found = groundRoot.Find("Bridge Section " + i); if (found) groundTiles[i] = found; }
        if (mountainsRoot == null) { var t = GameObject.Find("Environment/Mountains"); if (t) mountainsRoot = t.transform; }
        if (mountainsRoot) for (int i = 0; i < backgroundTiles.Length; i++)
            if (!backgroundTiles[i]) { var found = mountainsRoot.Find("Mountain Layer " + i); if (found) backgroundTiles[i] = found; }
        if (supportPillarsRoot == null) { var t = GameObject.Find("Environment/Bridge/SupportPillars"); if (t) supportPillarsRoot = t.transform; }
        if (environmentRoot == null) { var t = GameObject.Find("Environment"); if (t) environmentRoot = t.transform; }
        if (sunRoot == null) { var t = GameObject.Find("Environment/Sun"); if (t) sunRoot = t.transform; }
        if (bridgeRoot == null) { var t = GameObject.Find("Environment/Bridge"); if (t) bridgeRoot = t.transform; }
        if (palmTreesRoot == null) { var t = GameObject.Find("Environment/PalmTrees"); if (t) palmTreesRoot = t.transform; }
        if (gameplayRoot == null) { var t = GameObject.Find("Gameplay"); if (t) gameplayRoot = t.transform; }
        if (managersRoot == null) { var t = GameObject.Find("Managers"); if (t) managersRoot = t.transform; }
        if (audioManagerRoot == null) { var t = GameObject.Find("Managers/AudioManager"); if (t) audioManagerRoot = t.transform; }
    }

    void OnDisable() { Time.timeScale = 1f; AudioListener.pause=false; }

    void PlayGameMusic()
    {
        if (!musicSource || !gameMusic) return;
        if (musicSource.clip != gameMusic) musicSource.clip = gameMusic;
        musicSource.loop = true;
        if (!musicSource.isPlaying) musicSource.Play();
    }

    void MakeWorld()
    {
        EnsureWorldRoots();
        Camera cam = Camera.main;
        float viewWidth = cam ? cam.orthographicSize * cam.aspect * 2f : 18f;
        if (skySprite) {
            var sky = new GameObject("Sunset Sky"); sky.transform.SetParent(backgroundRoot, false);
            var renderer = sky.AddComponent<SpriteRenderer>(); renderer.sprite = skySprite; renderer.sortingOrder = -20;
            sky.transform.localScale = new Vector3(viewWidth / skySprite.bounds.size.x, 10f / skySprite.bounds.size.y, 1f);
        }
        if (sunSprite && sunRoot) {
            var sunRenderer = sunRoot.GetComponent<SpriteRenderer>();
            if (!sunRenderer) sunRenderer = sunRoot.gameObject.AddComponent<SpriteRenderer>();
            sunRenderer.sprite = sunSprite; sunRenderer.color = sunColor; sunRenderer.sortingOrder = -17;
            sunRoot.localPosition = sunPosition; sunRoot.localScale = Vector3.one * sunScale;
        }
        if (backgroundSprite) {
            float width = backgroundSprite.bounds.size.x;
            for (int i = 0; i < backgroundTiles.Length; i++) {
                var bg = new GameObject("Mountain Layer " + i); bg.transform.SetParent(mountainsRoot, false);
                var sr = bg.AddComponent<SpriteRenderer>(); sr.sprite = backgroundSprite; sr.sortingOrder = -15;
                bg.transform.localPosition = new Vector3(i * width, -0.6f, 5); backgroundTiles[i] = bg.transform;
            }
        }

        for (int i = 0; i < groundTiles.Length; i++) {
            GameObject section;
#if UNITY_EDITOR
            if (bridgeSegmentPrefab)
                section = UnityEditor.PrefabUtility.InstantiatePrefab(bridgeSegmentPrefab, groundRoot) as GameObject;
            else
#endif
                section = new GameObject("Bridge Section " + i);
            if (!section) continue;
            section.name = "Bridge Section " + i;
            section.transform.SetParent(groundRoot, false);
            section.transform.localPosition = new Vector3(-bridgeSegmentWidth + i * bridgeSegmentWidth, bridgeHeight, 0f);
            var collider = section.GetComponent<BoxCollider2D>();
            if (!collider) collider = section.AddComponent<BoxCollider2D>();
            collider.offset = new Vector2(0f, -bridgeWalkSurfaceThickness * 0.5f);
            collider.size = new Vector2(bridgeSegmentWidth, bridgeWalkSurfaceThickness);
            if (!bridgeSegmentPrefab) BuildBridgeSegmentVisuals(section.transform);
            groundTiles[i] = section.transform;
        }
        MakeScenery();
    }

    void BuildBridgeSegmentVisuals(Transform section)
    {
        Sprite wallSprite = bridgeSurfaceSprite ? bridgeSurfaceSprite : groundSprite;
        if (wallSprite) {
            var wall = new GameObject("Bridge Wall"); wall.transform.SetParent(section, false);
            var renderer = wall.AddComponent<SpriteRenderer>(); renderer.sprite = wallSprite; renderer.sortingOrder = 3;
            float scaleX = bridgeSegmentWidth / wallSprite.bounds.size.x;
            float scaleY = bridgeThickness / wallSprite.bounds.size.y;
            wall.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            wall.transform.localPosition = new Vector3(0f, -wallSprite.bounds.max.y * scaleY, 0f);
        }
    }

    void EnsureWorldRoots()
    {
        if (!environmentRoot) environmentRoot = CreateSceneRoot("Environment").transform;
        if (!backgroundRoot) backgroundRoot = CreateChildRoot(environmentRoot, "Background");
        if (!sunRoot) sunRoot = CreateChildRoot(environmentRoot, "Sun");
        if (!mountainsRoot) mountainsRoot = CreateChildRoot(environmentRoot, "Mountains");
        if (!palmTreesRoot) palmTreesRoot = CreateChildRoot(environmentRoot, "PalmTrees");
        if (!bridgeRoot) bridgeRoot = CreateChildRoot(environmentRoot, "Bridge");
        if (!groundRoot) groundRoot = CreateChildRoot(bridgeRoot, "BridgeSurface");
        if (!supportPillarsRoot) supportPillarsRoot = CreateChildRoot(bridgeRoot, "SupportPillars");
        if (!gameplayRoot) gameplayRoot = CreateSceneRoot("Gameplay").transform;
        if (!obstacleRoot) obstacleRoot = CreateChildRoot(gameplayRoot, "Obstacles");
        if (!coinRoot) coinRoot = CreateChildRoot(gameplayRoot, "Coins");
        if (!managersRoot) managersRoot = CreateSceneRoot("Managers").transform;
    }

    Transform CreateChildRoot(Transform parent, string objectName)
    {
        var child = CreateSceneRoot(objectName).transform;
        child.SetParent(parent, false);
        return child;
    }

    GameObject CreateSceneRoot(string objectName)
    {
        var root = new GameObject(objectName);
        return root;
    }

    void MakeScenerySprite(string objectName, Sprite sprite, Transform parent, Vector3 position, float scale, int order, List<Transform> moving, Color? tint = null)
    {
        if (!sprite) return;
        var item = new GameObject(objectName); item.transform.SetParent(parent, false); item.transform.localPosition = position; item.transform.localScale = Vector3.one * scale;
        var renderer = item.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = order;
        if (tint.HasValue) renderer.color = tint.Value;
        if (moving != null) moving.Add(item.transform);
    }

    void MakeScenery()
    {
        for (int i = 0; i < 7; i++) {
            Sprite palm = i % 2 == 0 ? palmTreeA : palmTreeB;
            MakeScenerySprite("Palm Tree " + i, palm, palmTreesRoot, new Vector3(-9f + i * 7f, bridgeHeight + 2.15f, 0), 1f, -10, sceneryPalms);
        }
        if (supportPillars != null && supportPillars.Length > 0) {
            float loopWidth = bridgeSegmentWidth * groundTiles.Length;
            int count = Mathf.Max(1, Mathf.CeilToInt(loopWidth / pillarSpacing));
            for (int i = 0; i < count; i++) {
                Sprite support = supportPillars[i % supportPillars.Length];
                const float supportScale = 0.65f;
                float x = -loopWidth * 0.5f + pillarSpacing * 0.5f + i * pillarSpacing;
                float y = bridgeHeight - bridgeThickness - support.bounds.max.y * supportScale;
                MakeScenerySprite("Pillar " + i, support, supportPillarsRoot, new Vector3(x, y, 0), supportScale, 2, scenerySupports);
            }
        }
    }

    void MakePlayer()
    {
        playerObject = new GameObject("Pharaoh");
        playerObject.transform.SetParent(gameplayRoot, false);
        var p = playerObject;
        p.transform.localPosition = new Vector3(playerX, bridgeHeight + playerColliderSize.y * playerScale.y * 0.5f, 0);
        playerStartPosition = p.transform.position;
        p.transform.localScale = playerScale;
        var visual = new GameObject("Pharaoh Visual"); visual.transform.SetParent(p.transform, false);
        playerRenderer = visual.AddComponent<SpriteRenderer>();
        if (runFrames != null && runFrames.Length > 0) playerRenderer.sprite = runFrames[0];
        float visualHalfHeight = playerRenderer.sprite ? playerRenderer.sprite.bounds.extents.y : playerColliderSize.y * 0.5f;
        visual.transform.localPosition = new Vector3(0f, visualHalfHeight - playerColliderSize.y * 0.5f, 0f);
        playerRenderer.sortingOrder = 6;
        playerBody = p.AddComponent<Rigidbody2D>(); playerBody.freezeRotation = true; playerBody.gravityScale = playerGravity;
        playerCollider = p.AddComponent<BoxCollider2D>(); playerCollider.size = playerColliderSize;
        var events = p.AddComponent<RunnerPlayerEvents>(); events.SetGame(this);
    }

    void MakeUI()
    {
        var canvasObject = new GameObject("UI");
        gameCanvas = canvasObject.AddComponent<Canvas>(); gameCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObject.AddComponent<GraphicRaycaster>();
        if (EventSystem.current == null) {
            var events = new GameObject("Event System"); events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        var hudObject = new GameObject("HUD", typeof(RectTransform)); hudObject.transform.SetParent(canvasObject.transform, false);
        var hudRect = hudObject.GetComponent<RectTransform>(); hudRect.anchorMin = Vector2.zero; hudRect.anchorMax = Vector2.one; hudRect.offsetMin = Vector2.zero; hudRect.offsetMax = Vector2.zero;
        hudRoot = hudObject.transform;

        menuPanel = MakePanel("Main Menu");
        MakeText(menuPanel.transform, "Title", "ENDLESS RUNNER", 58, new Vector2(0.5f, 0.82f), new Vector2(-350, -40), new Vector2(350, 40));
        bestLabel = MakeText(menuPanel.transform, "Best Score", "Best Score: " + best, 36, new Vector2(0.5f, 0.56f), new Vector2(-300, -30), new Vector2(300, 30));
        MakeButton(menuPanel.transform, "Play Button", "PLAY", new Vector2(0.5f, 0.28f), StartRun);

        gameOverPanel = MakePanel("Game Over Panel");
        gameOverLabel = MakeText(gameOverPanel.transform, "Final Results", "GAME OVER", 46, new Vector2(0.5f, 0.64f), new Vector2(-320, -60), new Vector2(320, 60));
        MakeButton(gameOverPanel.transform, "Restart Button", "RESTART", new Vector2(0.5f, 0.28f), StartRun);
        gameOverPanel.SetActive(false);
        hudLabel = MakeHudText(hudObject.transform, "Multiplier", "1x", 42, new Vector2(0, 1), new Vector2(24, -68), new Vector2(130, -18));
        scoreLabel = MakeHudText(hudObject.transform, "Score", "Score: 0", 25, new Vector2(0, 1), new Vector2(24, -112), new Vector2(260, -74));
        timerLabel = MakeHudText(hudObject.transform, "Timer", "00:00", 42, new Vector2(0.5f, 1), new Vector2(-140, -68), new Vector2(140, -18));
        coinCountLabel = MakeHudText(hudObject.transform, "CoinCounter", "0", 42, new Vector2(1, 1), new Vector2(-105, -68), new Vector2(-24, -18));
        var iconObject = new GameObject("Coin Icon", typeof(RectTransform), typeof(Image)); iconObject.transform.SetParent(hudObject.transform, false);
        coinIcon = iconObject.GetComponent<Image>(); coinIcon.sprite = coinSprite;
        var iconRect = iconObject.GetComponent<RectTransform>(); iconRect.anchorMin = iconRect.anchorMax = new Vector2(1, 1);
        iconRect.anchoredPosition = new Vector2(-137, -43); iconRect.sizeDelta = new Vector2(34, 34);
        SetHudActive(false);
    }

    Text MakeHudText(Transform parent, string objectName, string value, int size, Vector2 anchor, Vector2 offsetMin, Vector2 offsetMax)
    {
        var label = MakeText(parent, objectName, value, size, anchor, offsetMin, offsetMax);
        label.color = new Color(1f, 0.82f, 0.25f); label.fontStyle = FontStyle.Bold;
        var outline = label.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(0.12f, 0.08f, 0.04f); outline.effectDistance = new Vector2(2, -2);
        return label;
    }

    void SetHudActive(bool active)
    {
        if (hudLabel) hudLabel.gameObject.SetActive(active);
        if (scoreLabel) scoreLabel.gameObject.SetActive(active);
        if (timerLabel) timerLabel.gameObject.SetActive(active);
        if (coinCountLabel) coinCountLabel.gameObject.SetActive(active);
        if (coinIcon) coinIcon.gameObject.SetActive(active);
    }

    GameObject MakePanel(string objectName)
    {
        var panel = new GameObject(objectName, typeof(RectTransform), typeof(Image)); panel.transform.SetParent(gameCanvas.transform, false);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f); rect.sizeDelta = new Vector2(760, 500);
        panel.GetComponent<Image>().color = new Color(0.05f, 0.08f, 0.15f, 0.88f);
        return panel;
    }

    Text MakeText(Transform parent, string objectName, string value, int size, Vector2 anchor, Vector2 offsetMin, Vector2 offsetMax)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text)); textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = anchor; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        var label = textObject.GetComponent<Text>(); label.text = value; label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = size; label.alignment = TextAnchor.MiddleCenter; label.color = Color.white;
        return label;
    }

    void MakeButton(Transform parent, string objectName, string caption, Vector2 anchor, UnityEngine.Events.UnityAction action)
    {
        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button)); buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = new Vector2(360, 90);
        var image = buttonObject.GetComponent<Image>(); image.color = new Color(0.78f, 0.43f, 0.13f, 1f);
        var button = buttonObject.GetComponent<Button>(); button.targetGraphic = image;
#if UNITY_EDITOR
        if (!Application.isPlaying) UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, action);
        else button.onClick.AddListener(action);
#else
        button.onClick.AddListener(action);
#endif
        var text = MakeText(buttonObject.transform, "Button Text", caption, 38, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var textRect = text.GetComponent<RectTransform>(); textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero; textRect.offsetMax = Vector2.zero;
    }

    void Scroll(float speed)
    {
        MoveScenery(sceneryPalms, speed * palmParallax, palmLoopWidth, palmLeftLimit);
        float bridgeLoopWidth = bridgeSegmentWidth * groundTiles.Length;
        MoveScenery(scenerySupports, speed, bridgeLoopWidth, -bridgeLoopWidth * 0.5f - pillarSpacing * 0.5f);
        for (int i = movingObjects.Count - 1; i >= 0; i--) {
            var item = movingObjects[i];
            if (!item) { movingObjects.RemoveAt(i); continue; }
            item.transform.position += Vector3.left * speed * Time.deltaTime;
            if (item.name == "Runner Coin") {
                float pulse = Mathf.Abs(Mathf.Sin(frameTimer*5 + item.transform.position.x*.3f));
                item.transform.localScale = new Vector3(.55f + pulse*.45f,1,1)*coinScale;
                if (Random.value < Time.deltaTime*1.2f)
                    Burst(item.transform.position+Vector3.up*.19f,1,Gold,.14f);
                if (magnet>0 && Vector3.Distance(item.transform.position,playerBody.position)<4.8f)
                    item.transform.position=Vector3.MoveTowards(item.transform.position,playerBody.position,Time.deltaTime*24f);
            }


            if (item.transform.position.x < -12f) { Destroy(item); movingObjects.RemoveAt(i); }
        }
        // Keep the floor beneath the runner and loop the editable bridge tiles.
        for (int i = 0; i < groundTiles.Length; i++) {
            if (!groundTiles[i]) continue;
            groundTiles[i].position += Vector3.left * speed * Time.deltaTime;
            if (groundTiles[i].position.x < -bridgeLoopWidth * 0.5f) groundTiles[i].position += Vector3.right * bridgeLoopWidth;
        }
    }

    void MoveScenery(List<Transform> scenery, float speed, float loopWidth, float leftLimit)
    {
        foreach (Transform item in scenery) {
            if (!item) continue;
            item.position += Vector3.left * speed * Time.deltaTime;
            if (item.position.x < leftLimit) item.position += Vector3.right * loopWidth;
        }
    }

    bool IsPlayerGrounded()
    {
        Bounds feet = playerCollider.bounds;
        for (int i = 0; i < groundTiles.Length; i++) {
            if (!groundTiles[i]) continue;
            var floor = groundTiles[i].GetComponent<Collider2D>();
            if (!floor) continue;
            Bounds floorBounds = floor.bounds;
            bool horizontalOverlap = feet.max.x > floorBounds.min.x && feet.min.x < floorBounds.max.x;
            bool feetAtSurface = Mathf.Abs(feet.min.y - floorBounds.max.y) <= 0.1f;
            if (horizontalOverlap && feetAtSurface) return true;
        }
        return false;
    }

    void SnapPlayerToBridge()
    {
        if (!playerBody || !playerCollider || groundTiles == null) return;
        float surfaceY = GetBridgeSurfaceY();
        float colliderOffsetY = playerCollider.offset.y * playerObject.transform.lossyScale.y;
        float centerY = surfaceY - colliderOffsetY + playerCollider.bounds.extents.y;
        playerBody.position = new Vector2(playerBody.position.x, centerY);
        playerBody.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }

    float GetBridgeSurfaceY()
    {
        for (int i = 0; i < groundTiles.Length; i++) {
            if (!groundTiles[i]) continue;
            var floor = groundTiles[i].GetComponent<Collider2D>();
            if (floor) return floor.bounds.max.y;
        }
        return bridgeHeight;
    }

    void SpawnCoins()
    {
        bool aboveObstacle = Random.value < coinPatternChance;
        // Keep ground coins behind the hazard, away from the approaching relic.
        float side = 1f;
        for (int i = 0; i < 3; i++) {
            var c = coinPrefab ? Instantiate(coinPrefab, coinRoot) : new GameObject("Runner Coin");
            if (!coinPrefab && coinRoot) c.transform.SetParent(coinRoot, false);
            c.name = "Runner Coin";
            float centeredIndex = i - 1;
            float x = aboveObstacle
                ? coinSpawnX + centeredIndex * coinSpacing.x
                : coinSpawnX + side * coinSideOffset + centeredIndex * coinSpacing.x;
            float y = aboveObstacle
                ? GetBridgeSurfaceY() + coinArcHeight - Mathf.Abs(centeredIndex) * coinSpacing.y
                : GetBridgeSurfaceY() + coinHeightBesideBridge;
            c.transform.position = new Vector3(x, y, 0);
            c.transform.localScale = Vector3.one * coinScale;
            movingObjects.Add(c);
        }
    }

}
