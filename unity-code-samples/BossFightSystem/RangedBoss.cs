using System.Collections;
using UnityEngine;

namespace Core.BossFight
{
    /// <summary>
    /// Concrete <see cref="BossBase"/> implementation for a ranged boss that activates
    /// an <see cref="IBossWeapon"/> after a configurable opening delay and disarms it when the fight ends.
    /// </summary>
    public class RangedBoss : BossBase
    {
        [Header("Ranged Combat")]
        [Tooltip("MonoBehaviour component implementing IBossWeapon. If left unassigned, searches this GameObject and its children.")]
        [SerializeField] private MonoBehaviour weaponComponent;

        [Tooltip("Delay in seconds after reaching the combat position before firing begins.")]
        [SerializeField, Min(0f)] private float attackStartDelay = 0.7f;

        private IBossWeapon _weapon;

        /// <summary>
        /// Resolves the <see cref="IBossWeapon"/> reference from the assigned component or hierarchy.
        /// </summary>
        private void Awake()
        {
            ResolveWeaponReference();
        }

        /// <summary>
        /// Validates in the Inspector that <see cref="weaponComponent"/> implements <see cref="IBossWeapon"/>.
        /// </summary>
        private void OnValidate()
        {
            if (weaponComponent != null && weaponComponent is not IBossWeapon)
            {
                Debug.LogWarning($"[RangedBoss] Assigned component '{weaponComponent.name}' must implement IBossWeapon.", this);
                weaponComponent = null;
            }
        }

        /// <summary>
        /// Assigns an <see cref="IBossWeapon"/> implementation dynamically at runtime.
        /// </summary>
        /// <param name="weapon">The weapon controller to use during combat.</param>
        public void SetWeapon(IBossWeapon weapon)
        {
            _weapon = weapon;
        }

        /// <summary>
        /// Waits for <see cref="attackStartDelay"/> seconds before preparing and starting the weapon's attack cycle.
        /// </summary>
        /// <returns>Coroutine enumerator.</returns>
        protected override IEnumerator OnFightStart()
        {
            if (attackStartDelay > 0f)
            {
                yield return new WaitForSeconds(attackStartDelay);
            }

            if (_weapon == null)
            {
                ResolveWeaponReference();
            }

            if (_weapon != null)
            {
                _weapon.PrepareAttack();
                _weapon.StartAttacking();
            }
            else
            {
                Debug.LogWarning($"[RangedBoss] No IBossWeapon assigned or found on '{name}'.", this);
            }
        }

        /// <summary>
        /// Stops the weapon's attack cycle when the boss encounter concludes or is interrupted.
        /// </summary>
        protected override void OnFightEnd()
        {
            _weapon?.StopAttacking();
        }

        /// <summary>
        /// Attempts to obtain an <see cref="IBossWeapon"/> from <see cref="weaponComponent"/>
        /// or from child components if none was explicitly assigned.
        /// </summary>
        private void ResolveWeaponReference()
        {
            if (weaponComponent is IBossWeapon assignedWeapon)
            {
                _weapon = assignedWeapon;
                return;
            }

            _weapon = GetComponentInChildren<IBossWeapon>();
        }
    }
}