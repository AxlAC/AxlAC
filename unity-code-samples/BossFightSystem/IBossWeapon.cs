namespace Core.BossFight
{
    /// <summary>
    /// Defines a weapon or attack controller that a <see cref="RangedBoss"/> can prepare,
    /// activate, and deactivate during a boss encounter.
    /// </summary>
    public interface IBossWeapon
    {
        /// <summary>
        /// Prepares the weapon before firing begins (for example: aiming, charging, or resetting ammo).
        /// </summary>
        void PrepareAttack();

        /// <summary>
        /// Starts the weapon's active firing or attack cycle.
        /// </summary>
        void StartAttacking();

        /// <summary>
        /// Stops the attack cycle and cleans up any active weapon state.
        /// </summary>
        void StopAttacking();
    }
}