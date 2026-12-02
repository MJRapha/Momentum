// MainMenu.cs
//
// The title screen: PLAY, SETTINGS and QUIT, plus your best time.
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
    [SerializeField] private string firstLevelScene = "Level_01";

    private GameObject mainGroup;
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
        if (Input.GetKeyDown(KeyCode.Escape) && settingsPanel.activeSelf)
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

        MenuUI.CreateButton(main, "PLAY", new Vector2(0f, 40f), Play);
        MenuUI.CreateButton(main, "SETTINGS", new Vector2(0f, -45f), ShowSettings);
        MenuUI.CreateButton(main, "QUIT", new Vector2(0f, -130f), Quit);

        float best = LevelManager.GetBestTime(firstLevelScene);
        string bestText = best > 0f ? $"BEST TIME   {LevelManager.FormatTime(best)}" : "No best time yet - go set one!";
        MenuUI.CreateText(main, "BestTime", bestText, 28, new Vector2(0f, -240f), new Vector2(1000f, 40f)).color = MenuUI.Accent;

        MenuUI.CreateText(main, "Controls",
            "WASD move   SPACE jump   SHIFT sprint   C slide   Q dash   LMB grapple   RMB attack   ESC pause   R restart",
            22, new Vector2(0f, -470f), new Vector2(1800f, 40f)).color = new Color(1f, 1f, 1f, 0.5f);

        settingsPanel = MenuUI.CreateSettingsPanel(canvas, ShowMain).gameObject;
        settingsPanel.SetActive(false);
    }

    private void Play()
    {
        if (!Application.CanStreamedLevelBeLoaded(firstLevelScene))
        {
            Debug.LogWarning($"MainMenu: scene '{firstLevelScene}' is not in the build list. " +
                             "Run Momentum > Build Level 01, or add it under File > Build Profiles.");
            return;
        }
        SceneManager.LoadScene(firstLevelScene);
    }

    private void ShowSettings()
    {
        mainGroup.SetActive(false);
        settingsPanel.SetActive(true);
    }

    private void ShowMain()
    {
        settingsPanel.SetActive(false);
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
