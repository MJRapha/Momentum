// LevelManager.cs
//
// Runs one level: the run timer, the enemy kill counter, finishing the
// level (best time saved per level) and restarting.
//
// - Timer starts when the level loads and stops at the LevelGoal.
// - Best time is stored in PlayerPrefs, per scene name.
// - Press R at any time to restart the level.
// - The HUD reads everything from here (timer, kills, completion screen).
//
// SETUP: one per level scene (Momentum > Build Level 01 adds it).

using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelManager : MonoBehaviour
{
    [SerializeField] private KeyCode restartKey = KeyCode.R;
    [SerializeField] private KeyCode mainMenuKey = KeyCode.M; // only after finishing
    [SerializeField] private KeyCode nextLevelKey = KeyCode.N; // only after finishing
    [SerializeField] private string mainMenuScene = "MainMenu";

    public static LevelManager Instance { get; private set; }

    public float ElapsedTime { get; private set; }
    public int EnemiesTotal { get; private set; }
    public int EnemiesDefeated { get; private set; }
    public bool IsComplete { get; private set; }

    /// <summary>(runTime, bestTime, isNewBest)</summary>
    public event Action<float, float, bool> LevelCompleted;

    private static string BestTimeKeyFor(string sceneName) => "Momentum_BestTime_" + sceneName;
    private string BestTimeKey => BestTimeKeyFor(SceneManager.GetActiveScene().name);

    /// <summary>Best time for this level in seconds, or 0 if never finished.</summary>
    public float BestTime => PlayerPrefs.GetFloat(BestTimeKey, 0f);

    /// <summary>Scene of the next level if it exists and is in the build list, otherwise null.</summary>
    public string NextLevelScene
    {
        get
        {
            string next = LevelCatalog.NextScene(SceneManager.GetActiveScene().name);
            return next != null && Application.CanStreamedLevelBeLoaded(next) ? next : null;
        }
    }

    /// <summary>Best time for any level by scene name (used by the main menu), or 0.</summary>
    public static float GetBestTime(string sceneName) => PlayerPrefs.GetFloat(BestTimeKeyFor(sceneName), 0f);

    private void Awake()
    {
        Instance = this;
        EnemyBase.AnyEnemyDied += OnEnemyDied;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
        EnemyBase.AnyEnemyDied -= OnEnemyDied;
    }

    private void Start()
    {
        EnemiesTotal = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None).Length;
    }

    private void Update()
    {
        if (!IsComplete)
        {
            ElapsedTime += Time.deltaTime;
        }

        if (PauseMenu.IsPaused)
        {
            return;
        }

        if (Input.GetKeyDown(restartKey))
        {
            Restart();
        }
        else if (IsComplete && Input.GetKeyDown(mainMenuKey))
        {
            LoadMainMenu();
        }
        else if (IsComplete && Input.GetKeyDown(nextLevelKey) && NextLevelScene != null)
        {
            SceneManager.LoadScene(NextLevelScene);
        }
    }

    /// <summary>Call when an enemy is spawned during play (e.g. boss summons) so the counter stays right.</summary>
    public void RegisterEnemy()
    {
        EnemiesTotal++;
    }

    private void OnEnemyDied(EnemyBase enemy)
    {
        EnemiesDefeated++;
    }

    public void CompleteLevel()
    {
        if (IsComplete)
        {
            return;
        }
        IsComplete = true;

        PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
        if (player != null)
        {
            player.IsInvulnerable = true;
            player.SetControlsEnabled(false);
        }

        float best = BestTime;
        bool isNewBest = best <= 0f || ElapsedTime < best;
        if (isNewBest)
        {
            best = ElapsedTime;
            PlayerPrefs.SetFloat(BestTimeKey, best);
            PlayerPrefs.Save();
        }

        Debug.Log($"Level complete in {FormatTime(ElapsedTime)} (best {FormatTime(best)}), " +
                  $"enemies {EnemiesDefeated}/{EnemiesTotal}.");
        LevelCompleted?.Invoke(ElapsedTime, best, isNewBest);
    }

    public void LoadMainMenu()
    {
        if (Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            SceneManager.LoadScene(mainMenuScene);
        }
        else
        {
            Debug.LogWarning($"LevelManager: scene '{mainMenuScene}' is not in the build list. Run Momentum > Build Main Menu.");
        }
    }

    public void Restart()
    {
        Time.timeScale = 1f; // in case a hit-stop was running
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>Formats seconds as mm:ss.ff, e.g. 01:23.45.</summary>
    public static string FormatTime(float seconds)
    {
        int minutes = (int)(seconds / 60f);
        float rest = seconds - minutes * 60f;
        return $"{minutes:00}:{rest:00.00}";
    }
}
