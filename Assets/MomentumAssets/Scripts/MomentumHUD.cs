// MomentumHUD.cs
//
// The in-game HUD. It builds its own uGUI Canvas at runtime, so there is
// no prefab or manual UI setup to maintain.
//
// Shows:
//   - Health bar (bottom-left) with a lagging "damage trail" and HP text.
//   - Momentum meter (bottom-right): current speed and the damage a melee
//     swing would deal right now. Turns orange/red as speed builds.
//   - Crosshair (center): ticks light up when the grapple can latch on.
//   - Red screen flash when hit; dark overlay + "YOU DIED" while dead.
//   - Short center message when a new checkpoint is reached.
//   - With a LevelManager in the scene: run timer and enemy counter (top)
//     and a "LEVEL COMPLETE" results screen at the finish.
//
// SETUP: put this on any GameObject in the scene (e.g. one named "HUD").
// It finds the player automatically. (Momentum > Add HUD To Scene does it.)

using UnityEngine;
using UnityEngine.UI;

public class MomentumHUD : MonoBehaviour
{
    [Header("Player (auto-found if empty)")]
    [SerializeField] private PlayerHealth health;
    [SerializeField] private PlayerMovementController movement;
    [SerializeField] private GrappleHookController grapple;
    [SerializeField] private MomentumMeleeAttack attack;

    [Header("Momentum Meter")]
    [SerializeField] private float maxDisplaySpeed = 25f; // speed that fills the meter
    [SerializeField] private float fastSpeed = 10f;       // turns orange from here
    [SerializeField] private float veryFastSpeed = 18f;   // turns red from here

    [Header("Look")]
    [SerializeField] private Color healthColor = new Color(0.25f, 0.85f, 0.35f);
    [SerializeField] private Color lowHealthColor = new Color(0.95f, 0.25f, 0.2f);
    [SerializeField] private Color grappleReadyColor = new Color(0.3f, 0.9f, 1f);

    /// <summary>True while a HUD is running (PlayerHealth hides its debug readout).</summary>
    public static bool IsActive { get; private set; }

    private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.45f);
    private static readonly Color SlowColor = Color.white;
    private static readonly Color FastColor = new Color(1f, 0.6f, 0.1f);
    private static readonly Color VeryFastColor = new Color(1f, 0.2f, 0.15f);

    private Font font;

    // Health bar
    private RectTransform healthFill;
    private RectTransform healthTrail;
    private Image healthFillImage;
    private Text healthText;
    private float displayedTrail = 1f;

    // Momentum meter
    private RectTransform speedFill;
    private Image speedFillImage;
    private Text speedText;
    private Text damageText;

    // Crosshair
    private Text dashText;
    private Image crosshairDot;
    private Image[] crosshairTicks;

    // Overlays & messages
    private Image damageFlash;
    private Image deathOverlay;
    private Text centerText;
    private float messageTimer;
    private float flashAlpha;
    private float lastHealth = -1f;

    // Level (only when a LevelManager exists)
    private LevelManager level;
    private Text timerText;
    private Text enemiesText;
    private GameObject completePanel;
    private Text completeTimeText;
    private Text completeBestText;
    private Text completeEnemiesText;
    private Text completeHintText;

    // Boss health bar (shown while a boss is engaged)
    private GameObject bossPanel;
    private Text bossNameText;
    private RectTransform bossFill;

    // ---------------- Lifecycle ----------------

    private void Awake()
    {
        if (health == null) health = FindFirstObjectByType<PlayerHealth>();
        if (health != null)
        {
            if (movement == null) movement = health.GetComponent<PlayerMovementController>();
            if (grapple == null) grapple = health.GetComponent<GrappleHookController>();
            if (attack == null) attack = health.GetComponent<MomentumMeleeAttack>();
        }
        if (health == null)
        {
            Debug.LogWarning("MomentumHUD: no PlayerHealth found in the scene. Health parts of the HUD stay hidden.");
        }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildUI();
    }

    private void OnEnable()
    {
        IsActive = true;
        if (health != null)
        {
            health.HealthChanged += OnHealthChanged;
            health.Died += OnDied;
            health.Respawned += OnRespawned;
            health.CheckpointReached += OnCheckpointReached;
        }
    }

    private void OnDisable()
    {
        IsActive = false;
        if (health != null)
        {
            health.HealthChanged -= OnHealthChanged;
            health.Died -= OnDied;
            health.Respawned -= OnRespawned;
            health.CheckpointReached -= OnCheckpointReached;
        }
    }

    private void Start()
    {
        if (health != null)
        {
            lastHealth = health.CurrentHealth;
            SetHealth(health.CurrentHealth, health.MaxHealth, instant: true);
        }

        level = LevelManager.Instance;
        timerText.enabled = level != null;
        enemiesText.enabled = level != null;
        if (level != null)
        {
            level.LevelCompleted += OnLevelCompleted;
        }
    }

    private void OnDestroy()
    {
        if (level != null)
        {
            level.LevelCompleted -= OnLevelCompleted;
        }
    }

    private void Update()
    {
        UpdateHealthTrail();
        UpdateMomentumMeter();
        UpdateCrosshair();
        UpdateOverlays();
        UpdateLevelInfo();
    }

    // ---------------- Event handlers ----------------

    private void OnHealthChanged(float current, float max)
    {
        if (lastHealth >= 0f && current < lastHealth && current > 0f)
        {
            flashAlpha = 0.35f; // got hit
        }
        lastHealth = current;
        SetHealth(current, max, instant: false);
    }

    private void OnDied()
    {
        flashAlpha = 0.5f;
        deathOverlay.enabled = true;
        ShowMessage("YOU DIED", new Color(1f, 0.25f, 0.2f), float.PositiveInfinity);
    }

    private void OnRespawned()
    {
        deathOverlay.enabled = false;
        HideMessage();
    }

    private void OnCheckpointReached()
    {
        if (health != null && health.IsDead)
        {
            return;
        }
        ShowMessage("CHECKPOINT", grappleReadyColor, 1.5f);
    }

    private void OnLevelCompleted(float time, float best, bool isNewBest)
    {
        HideMessage();
        completeTimeText.text = $"TIME   {LevelManager.FormatTime(time)}";
        completeBestText.text = isNewBest ? "NEW BEST TIME!" : $"BEST   {LevelManager.FormatTime(best)}";
        completeBestText.color = isNewBest ? new Color(1f, 0.85f, 0.2f) : Color.white;
        completeEnemiesText.text = $"ENEMIES DEFEATED   {level.EnemiesDefeated} / {level.EnemiesTotal}";
        completeHintText.text = level.NextLevelScene != null
            ? "N - next level        R - play again        M - main menu"
            : "R - play again        M - main menu";
        completePanel.SetActive(true);
    }

    // ---------------- Per-frame updates ----------------

    private void UpdateLevelInfo()
    {
        if (level == null)
        {
            return;
        }

        timerText.text = LevelManager.FormatTime(level.ElapsedTime);
        enemiesText.text = $"ENEMIES  {level.EnemiesDefeated} / {level.EnemiesTotal}";

        EnemyBoss boss = EnemyBoss.Current;
        bool showBoss = boss != null && boss.IsEngaged && !boss.IsDead && !level.IsComplete;
        bossPanel.SetActive(showBoss);
        if (showBoss)
        {
            bossNameText.text = boss.IsEnraged ? boss.BossName + "  -  ENRAGED" : boss.BossName;
            bossFill.anchorMax = new Vector2(boss.HealthFraction, 1f);
        }
    }

    private void SetHealth(float current, float max, bool instant)
    {
        float fraction = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        healthFill.anchorMax = new Vector2(fraction, 1f);
        healthFillImage.color = Color.Lerp(lowHealthColor, healthColor, Mathf.InverseLerp(0.15f, 0.6f, fraction));
        healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";

        if (instant || fraction > displayedTrail)
        {
            displayedTrail = fraction;
            healthTrail.anchorMax = new Vector2(fraction, 1f);
        }
    }

    private void UpdateHealthTrail()
    {
        if (health == null)
        {
            return;
        }

        // The white trail catches up to the real value, showing how much was just lost.
        float target = healthFill.anchorMax.x;
        if (displayedTrail > target)
        {
            displayedTrail = Mathf.MoveTowards(displayedTrail, target, 0.6f * Time.deltaTime);
            healthTrail.anchorMax = new Vector2(displayedTrail, 1f);
        }
    }

    private void UpdateMomentumMeter()
    {
        if (movement == null)
        {
            return;
        }

        float speed = movement.Velocity.magnitude;
        float fraction = Mathf.Clamp01(speed / maxDisplaySpeed);
        speedFill.anchorMax = new Vector2(fraction, 1f);

        Color color = speed < fastSpeed
            ? Color.Lerp(SlowColor, FastColor, speed / fastSpeed)
            : Color.Lerp(FastColor, VeryFastColor, Mathf.InverseLerp(fastSpeed, veryFastSpeed, speed));
        speedFillImage.color = color;
        speedText.text = $"{speed:0.0} m/s";

        if (attack != null)
        {
            damageText.text = $"HIT  {attack.PredictedDamage:0}";
            damageText.color = color;
        }
    }

    private void UpdateCrosshair()
    {
        bool dead = health != null && health.IsDead;
        crosshairDot.enabled = !dead;

        bool grappling = grapple != null && grapple.IsGrappling;
        bool canGrapple = !dead && grapple != null && grapple.enabled && !grappling && grapple.CanGrapple();

        if (movement != null)
        {
            // DASH label: bright when a dash is available, faded while recharging.
            dashText.enabled = !dead;
            dashText.color = movement.DashReady ? new Color(grappleReadyColor.r, grappleReadyColor.g, grappleReadyColor.b, 0.9f)
                                                : new Color(1f, 1f, 1f, 0.2f);
        }

        foreach (Image tick in crosshairTicks)
        {
            tick.enabled = !dead && (canGrapple || grappling);
            tick.color = grappling ? Color.white : grappleReadyColor;
        }
    }

    private void UpdateOverlays()
    {
        if (flashAlpha > 0f)
        {
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, 1.2f * Time.deltaTime);
        }
        damageFlash.color = new Color(0.8f, 0f, 0f, flashAlpha);
        damageFlash.enabled = flashAlpha > 0.001f;

        if (centerText.enabled && !float.IsPositiveInfinity(messageTimer))
        {
            messageTimer -= Time.deltaTime;
            Color c = centerText.color;
            c.a = Mathf.Clamp01(messageTimer / 0.4f); // fade out over the last 0.4 s
            centerText.color = c;
            if (messageTimer <= 0f)
            {
                HideMessage();
            }
        }
    }

    private void ShowMessage(string text, Color color, float duration)
    {
        centerText.text = text;
        centerText.color = color;
        centerText.enabled = true;
        messageTimer = duration;
    }

    private void HideMessage()
    {
        centerText.enabled = false;
    }

    // ---------------- UI construction ----------------

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("HUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = canvasObject.GetComponent<RectTransform>();

        // Full-screen overlays (behind everything else).
        damageFlash = CreateImage(root, "DamageFlash", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        deathOverlay = CreateImage(root, "DeathOverlay", new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        deathOverlay.enabled = false;

        BuildHealthBar(root);
        BuildMomentumMeter(root);
        BuildCrosshair(root);

        BuildLevelInfo(root);

        centerText = CreateText(root, "CenterMessage", "", 56, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(900f, 90f));
        centerText.fontStyle = FontStyle.Bold;
        centerText.enabled = false;
    }

    private void BuildHealthBar(RectTransform root)
    {
        Vector2 corner = new Vector2(0f, 0f);
        Image panel = CreateImage(root, "HealthPanel", PanelColor, corner, corner, new Vector2(40f, 40f), new Vector2(420f, 70f));
        panel.rectTransform.pivot = Vector2.zero;
        RectTransform panelRect = panel.rectTransform;

        CreateText(panelRect, "HealthLabel", "HEALTH", 18, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -6f), new Vector2(200f, 24f), pivot: new Vector2(0f, 1f));
        healthText = CreateText(panelRect, "HealthText", "100 / 100", 18, TextAnchor.UpperRight,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -6f), new Vector2(200f, 24f), pivot: new Vector2(1f, 1f));

        // Bar background, trail and fill, stretched inside the panel.
        Image barBack = CreateImage(panelRect, "BarBack", new Color(1f, 1f, 1f, 0.12f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 12f), new Vector2(-24f, 22f));
        barBack.rectTransform.pivot = new Vector2(0.5f, 0f);

        healthTrail = CreateFillRect(barBack.rectTransform, "Trail", new Color(1f, 1f, 1f, 0.75f)).rectTransform;
        healthFillImage = CreateFillRect(barBack.rectTransform, "Fill", healthColor);
        healthFill = healthFillImage.rectTransform;
    }

    private void BuildMomentumMeter(RectTransform root)
    {
        Vector2 corner = new Vector2(1f, 0f);
        Image panel = CreateImage(root, "MomentumPanel", PanelColor, corner, corner, new Vector2(-40f, 40f), new Vector2(420f, 70f));
        panel.rectTransform.pivot = new Vector2(1f, 0f);
        RectTransform panelRect = panel.rectTransform;

        speedText = CreateText(panelRect, "SpeedText", "0.0 m/s", 18, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -6f), new Vector2(200f, 24f), pivot: new Vector2(0f, 1f));
        damageText = CreateText(panelRect, "DamageText", "HIT  0", 18, TextAnchor.UpperRight,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -6f), new Vector2(200f, 24f), pivot: new Vector2(1f, 1f));
        damageText.fontStyle = FontStyle.Bold;

        Image barBack = CreateImage(panelRect, "BarBack", new Color(1f, 1f, 1f, 0.12f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 12f), new Vector2(-24f, 22f));
        barBack.rectTransform.pivot = new Vector2(0.5f, 0f);

        speedFillImage = CreateFillRect(barBack.rectTransform, "Fill", SlowColor);
        speedFill = speedFillImage.rectTransform;
        speedFill.anchorMax = new Vector2(0f, 1f);
    }

    private void BuildCrosshair(RectTransform root)
    {
        Vector2 center = new Vector2(0.5f, 0.5f);
        crosshairDot = CreateImage(root, "CrosshairDot", Color.white, center, center, Vector2.zero, new Vector2(6f, 6f));
        dashText = CreateText(root, "DashReady", "DASH", 16, TextAnchor.MiddleCenter,
            center, center, new Vector2(0f, -44f), new Vector2(120f, 24f));
        dashText.fontStyle = FontStyle.Bold;

        // Four short ticks around the dot, shown when the grapple can latch on.
        const float gap = 14f;
        crosshairTicks = new[]
        {
            CreateImage(root, "TickUp", grappleReadyColor, center, center, new Vector2(0f, gap), new Vector2(3f, 10f)),
            CreateImage(root, "TickDown", grappleReadyColor, center, center, new Vector2(0f, -gap), new Vector2(3f, 10f)),
            CreateImage(root, "TickLeft", grappleReadyColor, center, center, new Vector2(-gap, 0f), new Vector2(10f, 3f)),
            CreateImage(root, "TickRight", grappleReadyColor, center, center, new Vector2(gap, 0f), new Vector2(10f, 3f)),
        };
    }

    private void BuildLevelInfo(RectTransform root)
    {
        Vector2 top = new Vector2(0.5f, 1f);
        timerText = CreateText(root, "Timer", "00:00.00", 36, TextAnchor.UpperCenter,
            top, top, new Vector2(0f, -24f), new Vector2(400f, 50f), pivot: new Vector2(0.5f, 1f));
        timerText.fontStyle = FontStyle.Bold;

        Vector2 topRight = new Vector2(1f, 1f);
        enemiesText = CreateText(root, "Enemies", "", 22, TextAnchor.UpperRight,
            topRight, topRight, new Vector2(-40f, -32f), new Vector2(400f, 40f), pivot: new Vector2(1f, 1f));

        // Boss health bar under the timer.
        Image bossBack = CreateImage(root, "BossPanel", PanelColor, top, top, new Vector2(0f, -80f), new Vector2(760f, 56f));
        bossBack.rectTransform.pivot = new Vector2(0.5f, 1f);
        bossPanel = bossBack.gameObject;
        bossNameText = CreateText(bossBack.rectTransform, "BossName", "", 18, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(740f, 24f), pivot: new Vector2(0.5f, 1f));
        bossNameText.fontStyle = FontStyle.Bold;
        bossNameText.color = new Color(1f, 0.45f, 0.35f);
        Image bossBar = CreateImage(bossBack.rectTransform, "BossBar", new Color(1f, 1f, 1f, 0.12f),
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(-24f, 16f));
        bossBar.rectTransform.pivot = new Vector2(0.5f, 0f);
        bossFill = CreateFillRect(bossBar.rectTransform, "Fill", new Color(0.9f, 0.2f, 0.2f)).rectTransform;
        bossPanel.SetActive(false);

        // Results screen, hidden until the goal is reached.
        Vector2 center = new Vector2(0.5f, 0.5f);
        Image panel = CreateImage(root, "LevelCompletePanel", new Color(0f, 0f, 0f, 0.75f),
            center, center, Vector2.zero, new Vector2(720f, 360f));
        completePanel = panel.gameObject;
        RectTransform panelRect = panel.rectTransform;

        Text title = CreateText(panelRect, "Title", "LEVEL COMPLETE", 56, TextAnchor.MiddleCenter,
            center, center, new Vector2(0f, 120f), new Vector2(700f, 70f));
        title.fontStyle = FontStyle.Bold;
        title.color = grappleReadyColor;

        completeTimeText = CreateText(panelRect, "Time", "", 34, TextAnchor.MiddleCenter,
            center, center, new Vector2(0f, 40f), new Vector2(700f, 50f));
        completeBestText = CreateText(panelRect, "Best", "", 28, TextAnchor.MiddleCenter,
            center, center, new Vector2(0f, -10f), new Vector2(700f, 44f));
        completeEnemiesText = CreateText(panelRect, "Enemies", "", 24, TextAnchor.MiddleCenter,
            center, center, new Vector2(0f, -60f), new Vector2(700f, 40f));
        completeHintText = CreateText(panelRect, "Hint", "R - play again        M - main menu", 22, TextAnchor.MiddleCenter,
            center, center, new Vector2(0f, -130f), new Vector2(700f, 40f));
        completeHintText.color = new Color(1f, 1f, 1f, 0.7f);

        completePanel.SetActive(false);
    }

    // ---------------- UI helpers ----------------

    private static Image CreateImage(RectTransform parent, string name, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // A child that fills its parent from the left; its width is driven by anchorMax.x.
    private static Image CreateFillRect(RectTransform parent, string name, Color color)
    {
        Image image = CreateImage(parent, name, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        image.rectTransform.pivot = new Vector2(0f, 0.5f);
        return image;
    }

    private Text CreateText(RectTransform parent, string name, string content, int size, TextAnchor alignment,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Vector2 sizeDelta, Vector2? pivot = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;

        Text text = go.GetComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }
}
