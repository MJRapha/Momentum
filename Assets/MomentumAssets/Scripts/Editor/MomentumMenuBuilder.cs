// MomentumMenuBuilder.cs
//
// Menus:
//   Momentum > Build Main Menu
//       Creates Assets/Scenes/MainMenu.unity (camera + MainMenu script) and
//       puts it FIRST in the build scene list, so a built game opens on it.
//   Momentum > Add Pause Menu To Scene
//       Adds a PauseMenu (ESC) to the open scene if it doesn't have one.

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MomentumSceneBuilder
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Momentum/Build Main Menu")]
    public static void BuildMainMenu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath) != null &&
            !EditorUtility.DisplayDialog("Build Main Menu",
                "MainMenu already exists. Rebuild it?", "Rebuild", "Cancel"))
        {
            return;
        }

        EnsureFolder("Assets/Scenes");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // The menu UI covers the screen; the camera just needs a plain background.
        Camera camera = Object.FindFirstObjectByType<Camera>();
        if (camera != null)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
        }

        new GameObject("MainMenu").AddComponent<MainMenu>();

        EditorSceneManager.SaveScene(scene, MainMenuPath);
        SetFirstInBuildSettings(MainMenuPath);

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Level01Path) == null)
        {
            Debug.LogWarning("MainMenu built, but Level_01 doesn't exist yet. Run Momentum > Build Level 01 so PLAY has a level to load.");
        }
        Debug.Log("MainMenu built and set as the first scene in the build list. Press Play to try it.");
    }

    [MenuItem("Momentum/Add Pause Menu To Scene")]
    public static void AddPauseMenuToScene()
    {
        if (Object.FindFirstObjectByType<PauseMenu>() != null)
        {
            Debug.Log("MomentumSceneBuilder: the scene already has a PauseMenu.");
            return;
        }

        GameObject pause = new GameObject("PauseMenu");
        Undo.RegisterCreatedObjectUndo(pause, "Create PauseMenu");
        pause.AddComponent<PauseMenu>();

        EditorSceneManager.MarkSceneDirty(pause.scene);
        Debug.Log("PauseMenu added. Save the scene (Ctrl+S); press ESC in Play mode to pause.");
    }

    private static void SetFirstInBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == path);
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
#endif
