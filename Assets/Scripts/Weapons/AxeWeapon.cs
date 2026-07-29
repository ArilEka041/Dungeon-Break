using UnityEngine;

public class AxeWeapon : ProjectileWeapon
{
    protected override float GetSpawnAngle()
    {
        // Rotate slightly left/right per axe in the volley
        int offset = currentAttackCount > 0 ? currentStats.number - currentAttackCount : 0;
        return 90f - Mathf.Sign(movement.lastMovedVector.x) * (5f * offset);
    }

    protected override Vector2 GetSpawnOffset(float spawnAngle = 0)
    {
        return new Vector2(
                Random.Range(currentStats.spawnVariance.xMin, currentStats.spawnVariance.xMax),
                Random.Range(currentStats.spawnVariance.yMin, currentStats.spawnVariance.yMax)
            ) + new Vector2(0, 0.5f); // nudge above player center
    }

    protected override bool Attack(int attackCount = 1)
    {
        if (!currentStats.projectilePrefab)
        {
            Debug.LogWarning($"Weapon {name} has no projectile prefab!");
            ActivateCooldown();
            return false;
        }

        if (!CanAttack())
            return false;

        float spawnAngle = GetSpawnAngle();

        if (currentStats.procEffect)
            Destroy(Instantiate(currentStats.procEffect, owner.transform), 5f);

        Projectile prefab = Instantiate(
            currentStats.projectilePrefab,
            owner.transform.position + (Vector3)GetSpawnOffset(spawnAngle),
            Quaternion.Euler(0, 0, spawnAngle)
        );

        prefab.weapon = this;
        prefab.owner = owner;

        // Tell the projectile to move upward in the facing direction
        // This assumes your Projectile has a Rigidbody2D
        Rigidbody2D rb = prefab.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic; // Override kinematic

            Vector2 launchDir = new Vector2(
                Mathf.Cos(spawnAngle * Mathf.Deg2Rad),
                Mathf.Sin(spawnAngle * Mathf.Deg2Rad)
            );
            rb.linearVelocity = launchDir * currentStats.speed;
            rb.gravityScale = 1f;
        }

        ActivateCooldown();
        attackCount--;

        if (attackCount > 0)
        {
            currentAttackCount = attackCount;
            currentAttackInterval = ((WeaponData)data).baseStats.projectileInterval;
        }

        return true;
    }
}
