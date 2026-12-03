// MainMenu.cs
//
// The title screen: PLAY (opens the level select), SETTINGS and QUIT.
// Levels come from LevelCatalog; each unlocks once the previous one is
// finished, and shows its best time.
// Builds its own UI at runtime (see MenuUI), so the MainMenu scene only
// needs a camera and a GameObject with this script.
//
// SETUP: Momentum > Build Main Menu creates the scene and puts it first in
// the build list, so a built game starts here.

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    private GameObject mainGroup;
    private GameObject levelSelectGroup;
    private GameObject settingsPanel;

    private void Awake()
    {
        Time.timeScale = 1f; // in case we arrived here from the pause menu
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        MenuUI.EnsureEventSystem();
        BuildUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && (settingsPanel.activeSelf || levelSelectGroup.activeSelf))
        {
            ShowMain();
        }
    }

    private void BuildUI()
    {
        RectTransform canvas = MenuUI.CreateCanvas(transform, "MainMenu_Canvas", 100);
        MenuUI.CreatePanel(canvas, "Background", new Color(0.04f, 0.05f, 0.08f), Vector2.zero);

        mainGroup = MenuUI.CreateGroup(canvas, "Main").gameObject;
        RectTransform main = mainGroup.GetComponent<RectTransform>();

        Text title = MenuUI.CreateText(main, "Title", "MOMENTUM", 140, new Vector2(0f, 290f), new Vector2(1400f, 180f),
            TextAnchor.MiddleCenter, FontStyle.Bold);
        title.color = MenuUI.Accent;
        MenuUI.CreateText(main, "Subtitle", "Speed is your weapon", 34, new Vector2(0f, 180f), new Vector2(1000f, 50f))
            .color = new Color(1f, 1f, 1f, 0.75f);

        MenuUI.CreateButton(main, "PLAY", new Vector2(0f, 40f), ShowLevelSelect);
        MenuUI.CreateButton(main, "SETTINGS", new Vector2(0f, -45f), ShowSettings);
        MenuUI.CreateButton(main, "QUIT", new Vector2(0f, -130f), Quit);

        int completed = 0;
        for (int i = 0; i < LevelCatalog.Levels.Length; i++)
        {
            if (LevelCatalog.IsCompleted(i)) completed++;
        }
        MenuUI.CreateText(main, "Progress", $"LEVELS COMPLETED   {completed} / {LevelCatalog.Levels.Length}", 28,
            new Vector2(0f, -240f), new Vector2(1000f, 40f)).color = MenuUI.Accent;

        MenuUI.CreateText(main, "Controls",
            "WASD move   SPACE jump   SHIFT sprint   C slide   Q dash   LMB grapple   RMB attack   ESC pause   R restart",
            22, new Vector2(0f, -470f), new Vector2(1800f, 40f)).color = new Color(1f, 1f, 1f, 0.5f);

        BuildLevelSelect(canvas);

        settingsPanel = MenuUI.CreateSettingsPanel(canvas, ShowMain).gameObject;
        settingsPanel.SetActive(false);
    }

    private void BuildLevelSelect(RectTransform canvas)
    {
        RectTransform group = MenuUI.CreateGroup(canvas, "LevelSelect");
        levelSelectGroup = group.gameObject;

        MenuUI.CreateText(group, "Title", "SELECT LEVEL", 72, new Vector2(0f, 300f), new Vector2(1200f, 100f),
            TextAnchor.MiddleCenter, FontStyle.Bold).color = MenuUI.Accent;

        float y = 160f;
        for (int i = 0; i < LevelCatalog.Levels.Length; i++)
        {
            LevelCatalog.LevelInfo info = LevelCatalog.Levels[i];
            bool unlocked = LevelCatalog.IsUnlocked(i);
            float best = LevelManager.GetBestTime(info.Scene);

            string status = !unlocked ? $"LOCKED - finish level {i} first"
                          : best > 0f ? $"BEST  {LevelManager.FormatTime(best)}"
                          : "NOT FINISHED YET";
            string label = $"{i + 1}.  {info.Title.ToUpper()}      {status}";

            string scene = info.Scene;
            Button button = MenuUI.CreateButton(group, label, new Vector2(0f, y), () => LoadLevel(scene), 900f);
            button.interactable = unlocked;
            y -= 90f;
        }

        MenuUI.CreateButton(group, "BACK", new Vector2(0f, y - 40f), ShowMain);
        levelSelectGroup.SetActive(false);
    }

    private static void LoadLevel(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"MainMenu: scene '{sceneName}' is not in the build list. " +
                             "Build it with the Momentum menu, or add it under File > Build Profiles.");
            return;
        }
        SceneManager.LoadScene(sceneName);
    }

    private void ShowLevelSelect()
    {
        mainGroup.SetActive(false);
        levelSelectGroup.SetActive(true);
    }

    private void ShowSettings()
    {
        mainGroup.SetActive(false);
        settingsPanel.SetActive(true);
    }

    private void ShowMain()
    {
        settingsPanel.SetActive(false);
        levelSelectGroup.SetActive(false);
        mainGroup.SetActive(true);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
