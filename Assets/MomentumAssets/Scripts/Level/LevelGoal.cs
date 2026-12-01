// LevelGoal.cs
//
// The finish line. When the player enters this trigger, the level is
// complete: the timer stops and the HUD shows the results.
//
// SETUP: a GameObject with a Collider set to "Is Trigger" and this script.
// Needs a LevelManager in the scene.

using UnityEngine;

[RequireComponent(typeof(Collider))]
public class LevelGoal : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || player.IsDead)
        {
            return;
        }

        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.CompleteLevel();
        }
        else
        {
            Debug.LogWarning("LevelGoal: no LevelManager in the scene.");
        }
    }
}
