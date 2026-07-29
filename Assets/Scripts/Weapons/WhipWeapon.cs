using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WhipWeapon : ProjectileWeapon
{
    int currentSpawnCount; // How many whips have already been spawned in this attack sequence.

    protected override bool Attack(int attackCount = 1)
    {
        // If no projectile prefab is assigned, leave a warning message.
        if (!currentStats.projectilePrefab)
        {
            ActivateCooldown();
            return false;
        }

        // If there is no projectile assigned, set the weapon on cooldown.
        if (!CanAttack())
            return false;

        // Total number of whips that should spawn in this sequence.
        // This is the true source of "how many hits total", computed the same
        // way Weapon.Update() computes it when it kicks off a fresh sequence.
        int fullCount = currentStats.number + owner.Stats.amount;

        // If number is 99 or higher, only attack once.
        if (fullCount >= 99)
        {
            attackCount = 1;
        }
        // If this call received the *full* hit count, it must be the first
        // attack of a brand new sequence (chained calls always pass a smaller
        // remaining count), so reset the spawn index.
        // NOTE: we deliberately do NOT use "currentCooldown <= 0" here -
        // currentCooldown ticks down every frame independently of the
        // attack-interval chain, so it can hit 0 mid-sequence and wrongly
        // reset currentSpawnCount, causing every hit to re-trigger as index 0
        // (forward) and the backward/spread hits to never happen.
        if (attackCount >= fullCount || fullCount >= 99)
        {
            currentSpawnCount = 0;
        }

        // Total number of whips that will spawn in this sequence
        // (the ones already spawned + the ones still remaining, including this one).
        int totalCount = currentSpawnCount + attackCount;

        // The direction the player is currently facing (0 = right, 180 = left).
        float facingAngle = movement.lastMovedVector.x < 0 ? 180f : 0f;

        float spawnAngle =
            (fullCount >= 99 || currentSpawnCount % 2 == 0) ? facingAngle : facingAngle + 180f;

        Vector2 baseOffset = new Vector2(
            Random.Range(currentStats.spawnVariance.xMin, currentStats.spawnVariance.xMax),
            Random.Range(currentStats.spawnVariance.yMin, currentStats.spawnVariance.yMax)
        );
        Vector2 spawnOffset = Quaternion.Euler(0, 0, spawnAngle) * baseOffset;

        // if there is a proc effect, play it on the player.
        if (currentStats.procEffect)
        {
            Destroy(Instantiate(currentStats.procEffect, owner.transform), 5f);
        }

        // And spawn a copy of the projectile.
        Projectile prefab = Instantiate(
            currentStats.projectilePrefab,
            owner.transform.position + (Vector3)spawnOffset,
            Quaternion.identity
        );
        prefab.owner = owner; // Set ourselves to be the owner.

        // Rotate the whip so it visually points towards its spawn angle.
        prefab.transform.rotation = Quaternion.Euler(0, 0, spawnAngle);

        // Flip the sprite when it's facing the left half of the circle,
        // so the art doesn't render upside-down.
        bool facingLeft = Mathf.Abs(Mathf.DeltaAngle(spawnAngle, 180f)) < 90f;
        if (facingLeft)
        {
            prefab.transform.localScale = new Vector3(
                -Mathf.Abs(prefab.transform.localScale.x),
                prefab.transform.localScale.y,
                prefab.transform.localScale.z
            );
        }

        // Assign the stats.
        prefab.weapon = this;
        ActivateCooldown();
        attackCount--;
        currentSpawnCount++;

        // Do we perform another attack?
        if (attackCount > 0)
        {
            currentAttackCount = attackCount;
            currentAttackInterval = ((WeaponData)data).baseStats.projectileInterval;
        }
        return true;
    }
}
