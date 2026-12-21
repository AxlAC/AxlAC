using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Core.BossFight
{
    /// <summary>
    /// Controls a laser-based boss weapon that cycles between preparation and firing states,
    /// synchronizing Animator transitions, beam visibility, and audio/VFX events.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class LaserBossWeapon : MonoBehaviour, IBossWeapon
    {
        [Header("Laser Settings")]
        [SerializeField] private GameObject laserObject;
        [SerializeField, Min(0.05f)] private float shotDuration = 1.5f;

        [Header("Animation States")]
        [SerializeField] private string idleStateName = "Idle";
        [SerializeField] private string prepareShotStateName = "PrepareShot";
        [SerializeField] private string shotStateName = "Shot";
        [SerializeField, Min(0f)] private float crossFadeDuration = 0.05f;

        [Header("Events")]
        [SerializeField] private UnityEvent onLaserActivated;
        [SerializeField] private UnityEvent onLaserDeactivated;

        private Animator _animator;
        private Coroutine _shotCoroutine;
        private bool _isStopped = true;

        /// <summary>
        /// Caches the Animator component and ensures the laser beam starts deactivated.
        /// </summary>
        private void Awake()
        {
            _animator = GetComponent<Animator>();

            if (laserObject != null)
            {
                laserObject.SetActive(false);
            }
        }

        /// <summary>
        /// Deactivates the laser beam, notifies listeners, and transitions the Animator
        /// into the shot preparation state.
        /// </summary>
        public void PrepareAttack()
        {
            onLaserDeactivated?.Invoke();

            if (laserObject != null)
            {
                laserObject.SetActive(false);
            }

            if (_animator != null)
            {
                _animator.CrossFade(prepareShotStateName, crossFadeDuration);
            }
        }

        /// <summary>
        /// Enables the weapon's attack cycle so subsequent shots can execute.
        /// </summary>
        public void StartAttacking()
        {
            _isStopped = false;
        }

        /// <summary>
        /// Immediately stops the attack cycle, cancels any active shot timer,
        /// hides the laser beam, and returns the Animator to the idle state.
        /// </summary>
        public void StopAttacking()
        {
            _isStopped = true;

            if (_shotCoroutine != null)
            {
                StopCoroutine(_shotCoroutine);
                _shotCoroutine = null;
            }

            onLaserDeactivated?.Invoke();

            if (laserObject != null)
            {
                laserObject.SetActive(false);
            }

            if (_animator != null)
            {
                _animator.CrossFade(idleStateName, crossFadeDuration);
            }
        }

        /// <summary>
        /// Activates the laser beam, triggers firing audio/VFX events, plays the shot animation,
        /// and starts the duration timer. Designed to be invoked by an Animation Event
        /// at the end of the preparation animation or called directly from code.
        /// </summary>
        public void FireLaser()
        {
            if (_isStopped)
            {
                return;
            }

            onLaserActivated?.Invoke();

            if (_animator != null)
            {
                _animator.CrossFade(shotStateName, crossFadeDuration);
            }

            if (laserObject != null)
            {
                laserObject.SetActive(true);
            }

            if (_shotCoroutine != null)
            {
                StopCoroutine(_shotCoroutine);
            }

            _shotCoroutine = StartCoroutine(ShotDurationRoutine());
        }

        /// <summary>
        /// Keeps the laser active for <see cref="shotDuration"/> seconds and then
        /// loops back to <see cref="PrepareAttack"/> if the weapon has not been stopped.
        /// </summary>
        /// <returns>Coroutine enumerator.</returns>
        private IEnumerator ShotDurationRoutine()
        {
            yield return new WaitForSeconds(shotDuration);
            _shotCoroutine = null;

            if (!_isStopped)
            {
                PrepareAttack();
            }
        }
    }
}