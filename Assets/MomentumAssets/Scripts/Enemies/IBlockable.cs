// IBlockable.cs
//
// Something that can block a melee hit outright (e.g. a Guardian's shield).
// MomentumMeleeAttack asks this BEFORE dealing damage; if TryBlock returns
// true the hit does nothing (the blocker plays its own block effect).

using UnityEngine;

public interface IBlockable
{
    /// <param name="damage">Damage the hit would deal (it scales with the attacker's speed).</param>
    /// <param name="attackerPosition">Where the attacker is, to tell front from flank.</param>
    /// <returns>True if the hit was blocked and should deal no damage.</returns>
    bool TryBlock(float damage, Vector3 attackerPosition);
}
