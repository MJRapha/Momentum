// PauseMenu.cs
//
// ESC pauses the game: time freezes (Time.timeScale = 0), the cursor is
// freed and a menu offers RESUME, RESTART, SETTINGS and MAIN MENU.
// Player scripts check PauseMenu.IsPaused and ignore input while paused.
//
// SETUP: one per level scene (Momentum > Add Pause Menu To Scene, or it is
// included automatically by Momentum > Build Level 01).

using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] private string mainMenuScene = "MainMenu";

    /// <summary>True while the pause menu is open.</summary>
    public static bool IsPaused { get; private set; }

    private GameObject root;
    private GameObject mainPanel;
    private GameObject settingsPanel;

    private void Awake()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        MenuUI.EnsureEventSystem();
        BuildUI();
        root.SetActive(false);
    }

    private void OnDestroy()
    {
        // Never leave the game frozen when this scene unloads.
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        if (!IsPaused)
        {
            Pause();
        }
        else if (settingsPanel.activeSelf)
        {
            ShowMain();
        }
        else
        {
            Resume();
        }
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true; // game sounds pause too (menu clicks still play)
        root.SetActive(true);
        ShowMain();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        root.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Restart()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    private void GoToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogWarning($"PauseMenu: scene '{mainMenuScene}' is not in the build list. Run Momentum > Build Main Menu.");
            return;
        }
        LoadScene(mainMenuScene);
    }

    private static void LoadScene(string sceneName)
    {
        IsPaused = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(sceneName);
    }

    private void ShowMain()
    {
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    private void ShowSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    private void BuildUI()
    {
        RectTransform canvas = MenuUI.CreateCanvas(transform, "PauseMenu_Canvas", 200);
        root = canvas.gameObject;

        MenuUI.CreatePanel(canvas, "Dim", new Color(0f, 0f, 0f, 0.55f), Vector2.zero);

        RectTransform main = MenuUI.CreatePanel(canvas, "PausePanel", MenuUI.PanelColor, new Vector2(560f, 520f));
        mainPanel = main.gameObject;
        MenuUI.CreateText(main, "Title", "PAUSED", 64, new Vector2(0f, 180f), new Vector2(500f, 90f),
            TextAnchor.MiddleCenter, FontStyle.Bold).color = MenuUI.Accent;
        MenuUI.CreateButton(main, "RESUME", new Vector2(0f, 70f), Resume);
        MenuUI.CreateButton(main, "RESTART", new Vector2(0f, -15f), Restart);
        MenuUI.CreateButton(main, "SETTINGS", new Vector2(0f, -100f), ShowSettings);
        MenuUI.CreateButton(main, "MAIN MENU", new Vector2(0f, -185f), GoToMainMenu);

        settingsPanel = MenuUI.CreateSettingsPanel(canvas, ShowMain).gameObject;
    }
}
