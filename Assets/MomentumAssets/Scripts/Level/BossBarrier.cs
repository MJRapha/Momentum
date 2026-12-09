// BossBarrier.cs
//
// A glowing wall (or box of walls) that blocks the way until a boss dies.
// When the boss is defeated it shrinks away and the path opens.
//
// SETUP: put this on a parent object whose children are the barrier walls
// (with colliders), and assign the boss. Build Level 02 does this around the
// finish gate.

using System.Collections;
using UnityEngine;

public class BossBarrier : MonoBehaviour
{
    [SerializeField] private EnemyBoss boss;

    private bool opened;

    private void Start()
    {
        if (boss == null || boss.IsDead)
        {
            Open();
            return;
        }
        boss.Defeated += Open;
    }

    private void OnDestroy()
    {
        if (boss != null)
        {
            boss.Defeated -= Open;
        }
    }

    private void Open()
    {
        if (opened)
        {
            return;
        }
        opened = true;

        foreach (Collider wall in GetComponentsInChildren<Collider>())
        {
            wall.enabled = false;
        }

        Sfx.Play(SfxLibrary.Checkpoint, 0.8f, 0.8f, 0f);
        Fx.FloatingText(transform.position + Vector3.up * 6f, "THE EXIT IS OPEN!", new Color(0.4f, 1f, 0.6f), 0.1f);
        StartCoroutine(ShrinkAway());
    }

    private IEnumerator ShrinkAway()
    {
        Vector3 start = transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
        {
            transform.localScale = new Vector3(start.x, start.y * (1f - t), start.z);
            yield return null;
        }
        Destroy(gameObject);
    }
}
