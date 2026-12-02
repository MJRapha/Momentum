// FxRunner.cs
//
// Hidden helper object (created on demand, survives scene loads) that runs
// timed effects needing a coroutine, such as hit-stop.

using System.Collections;
using UnityEngine;

public class FxRunner : MonoBehaviour
{
    private const float HitStopTimeScale = 0.05f;

    private static FxRunner instance;
    private Coroutine hitStopRoutine;

    public static FxRunner Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("FxRunner");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<FxRunner>();
            }
            return instance;
        }
    }

    /// <summary>Nearly freezes time for 'duration' real seconds to make a hit feel heavy.</summary>
    public void HitStop(float duration)
    {
        if (PauseMenu.IsPaused)
        {
            return;
        }

        if (hitStopRoutine != null)
        {
            StopCoroutine(hitStopRoutine);
        }
        hitStopRoutine = StartCoroutine(HitStopRoutine(duration));
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        Time.timeScale = HitStopTimeScale;
        yield return new WaitForSecondsRealtime(duration);

        // Don't un-freeze a game the player paused in the meantime.
        if (!PauseMenu.IsPaused)
        {
            Time.timeScale = 1f;
        }
        hitStopRoutine = null;
    }
}
