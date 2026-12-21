using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace Core.BossFight
{
    /// <summary>
    /// Abstract base class that manages positioning, smooth transitions,
    /// and the combat lifecycle of a boss encounter.
    /// </summary>
    public abstract class BossBase : MonoBehaviour
    {
        [Header("Position Anchors")]
        [SerializeField] protected LaneAnchorSet midAnchors;
        [SerializeField] protected LaneAnchorSet behindAnchors;
        [SerializeField] protected Transform frontCatchAnchor;

        [Header("Movement Durations")]
        [SerializeField, Min(0.01f)] protected float enterDuration = 3f;
        [SerializeField, Min(0.01f)] protected float retreatDuration = 2f;
        [SerializeField, Min(0.01f)] protected float frontMoveDuration = 2f;

        [Header("Fight Timing")]
        [SerializeField, Min(0f)] protected float midHoldDuration = 3f;
        [SerializeField, Min(0f)] protected float fightDuration = 30f;

        [Header("Fight Settings")]
        [SerializeField] protected bool movePlayerToBossPosition = true;

        [Header("Events")]
        [SerializeField] private UnityEvent onBossActivatedUnityEvent;
        [SerializeField] private UnityEvent onBossDeactivatedUnityEvent;

        protected BossPosition _currentPosition = BossPosition.Behind;
        protected bool _isActiveBoss;

        private ILaneProvider _laneProvider;
        private Coroutine _moveCoroutine;
        private Coroutine _fightCoroutine;
        private Coroutine _holdCoroutine;

        /// <summary>
        /// Indicates whether the player should move to a dedicated boss-fight position when this encounter starts.
        /// </summary>
        public bool MovePlayerToBossPosition => movePlayerToBossPosition;

        /// <summary>
        /// Gets the boss's current logical position state.
        /// </summary>
        public BossPosition CurrentPosition => _currentPosition;

        /// <summary>
        /// Gets whether the boss is currently in its active combat phase.
        /// </summary>
        public bool IsActiveBoss => _isActiveBoss;

        /// <summary>
        /// Invoked when the boss reaches the mid combat anchor and begins fighting.
        /// </summary>
        public event Action OnBossActivated;

        /// <summary>
        /// Invoked when the boss finishes its active combat phase and returns to the back anchor.
        /// </summary>
        public event Action OnBossDeactivated;

        /// <summary>
        /// Assigns an external lane provider so the boss aligns with the level's current elevation.
        /// </summary>
        /// <param name="laneProvider">Implementation supplying the active <see cref="VerticalLane"/>.</param>
        public void SetLaneProvider(ILaneProvider laneProvider)
        {
            _laneProvider = laneProvider;
        }

        /// <summary>
        /// Defines the boss's opening routine once it reaches the combat position
        /// (for example: charging, hovering, or starting attack patterns).
        /// </summary>
        /// <returns>Coroutine enumerator.</returns>
        protected abstract IEnumerator OnFightStart();

        /// <summary>
        /// Cleans up active boss behaviors when the encounter ends or is interrupted
        /// (for example: disabling hitboxes, stopping projectiles, or resetting animations).
        /// </summary>
        protected abstract void OnFightEnd();

        /// <summary>
        /// Begins the encounter by moving the boss into its combat position.
        /// </summary>
        public void EnterFight()
        {
            MoveToMidPosition();
        }

        /// <summary>
        /// Immediately snaps the boss to the back anchor for the current vertical lane
        /// and resets its active combat state.
        /// </summary>
        public void PlaceBehind()
        {
            StopActiveRoutines();

            Transform target = behindAnchors.GetAnchor(GetCurrentLane());
            if (target != null)
            {
                transform.position = target.position;
            }

            _currentPosition = BossPosition.Behind;
            _isActiveBoss = false;
        }

        /// <summary>
        /// Starts a timed wait in the mid position before retreating to the back anchor.
        /// </summary>
        public void StartMidPositionHold()
        {
            if (_holdCoroutine != null)
            {
                StopCoroutine(_holdCoroutine);
            }

            _holdCoroutine = StartCoroutine(HoldMidPositionRoutine());
        }

        /// <summary>
        /// Advances or retreats the boss based on its current logical position.
        /// </summary>
        public void ToggleCombatPosition()
        {
            if (_currentPosition == BossPosition.Mid)
            {
                RetreatToBack();
            }
            else if (_currentPosition == BossPosition.Behind)
            {
                MoveToMidPosition();
            }
        }

        /// <summary>
        /// Smoothly moves the boss to the mid combat anchor matching the current vertical lane.
        /// </summary>
        public void MoveToMidPosition()
        {
            Transform target = midAnchors.GetAnchor(GetCurrentLane());
            StartMoveRoutine(target, BossPosition.Mid, enterDuration);
        }

        /// <summary>
        /// Smoothly moves the boss to the back anchor matching the current vertical lane.
        /// </summary>
        public void RetreatToBack()
        {
            Transform target = behindAnchors.GetAnchor(GetCurrentLane());
            StartMoveRoutine(target, BossPosition.Behind, retreatDuration);
        }

        /// <summary>
        /// Interrupts all active combat routines, runs cleanup, and moves the boss
        /// toward the front catch anchor.
        /// </summary>
        public void MoveToFront()
        {
            StopActiveRoutines();

            if (_isActiveBoss)
            {
                _isActiveBoss = false;
                OnFightEnd();
            }

            StartMoveRoutine(frontCatchAnchor, BossPosition.Front, frontMoveDuration);
        }

        /// <summary>
        /// Resolves the current vertical lane from the assigned provider, defaulting to Middle.
        /// </summary>
        /// <returns>The active <see cref="VerticalLane"/>.</returns>
        private VerticalLane GetCurrentLane()
        {
            return _laneProvider != null ? _laneProvider.CurrentLane : VerticalLane.Middle;
        }

        /// <summary>
        /// Stops any previous movement coroutine and begins interpolating toward the target anchor.
        /// </summary>
        /// <param name="target">Destination Transform.</param>
        /// <param name="destinationState">Logical position state assigned upon arrival.</param>
        /// <param name="duration">Transition duration in seconds.</param>
        private void StartMoveRoutine(Transform target, BossPosition destinationState, float duration)
        {
            if (target == null)
            {
                Debug.LogWarning($"[BossBase] Missing anchor Transform for state '{destinationState}' on '{name}'.");
                return;
            }

            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
            }

            _moveCoroutine = StartCoroutine(MoveToRoutine(target, destinationState, duration));
        }

        /// <summary>
        /// Smoothly interpolates the boss toward a potentially moving target Transform,
        /// then triggers activation or deactivation callbacks upon arrival.
        /// </summary>
        /// <param name="objective">Destination Transform to track during interpolation.</param>
        /// <param name="newPosition">Logical position state reached at the end of the move.</param>
        /// <param name="duration">Duration of the transition in seconds.</param>
        /// <returns>Coroutine enumerator.</returns>
        protected IEnumerator MoveToRoutine(Transform objective, BossPosition newPosition, float duration)
        {
            float elapsed = 0f;
            Vector3 initialOffset = transform.position - objective.position;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                Vector3 currentStart = objective.position + initialOffset;
                transform.position = Vector3.Lerp(currentStart, objective.position, progress);
                yield return null;
            }

            transform.position = objective.position;
            _currentPosition = newPosition;
            _moveCoroutine = null;

            if (newPosition == BossPosition.Mid)
            {
                _isActiveBoss = true;
                OnBossActivated?.Invoke();
                onBossActivatedUnityEvent?.Invoke();
                _fightCoroutine = StartCoroutine(FightFlowRoutine());
            }
            else if (newPosition == BossPosition.Behind && _isActiveBoss)
            {
                _isActiveBoss = false;
                OnBossDeactivated?.Invoke();
                onBossDeactivatedUnityEvent?.Invoke();
            }
        }

        /// <summary>
        /// Executes the full combat lifecycle: opening sequence, active fight timer,
        /// cleanup, and retreat to the back anchor.
        /// </summary>
        /// <returns>Coroutine enumerator.</returns>
        private IEnumerator FightFlowRoutine()
        {
            yield return StartCoroutine(OnFightStart());
            yield return new WaitForSeconds(fightDuration);
            OnFightEnd();
            _fightCoroutine = null;
            RetreatToBack();
        }

        /// <summary>
        /// Waits for <see cref="midHoldDuration"/> seconds before ordering the boss to retreat.
        /// </summary>
        /// <returns>Coroutine enumerator.</returns>
        private IEnumerator HoldMidPositionRoutine()
        {
            yield return new WaitForSeconds(midHoldDuration);
            _holdCoroutine = null;
            RetreatToBack();
        }

        /// <summary>
        /// Cancels any active movement, fight, or hold coroutines managed by this base class.
        /// </summary>
        private void StopActiveRoutines()
        {
            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
                _moveCoroutine = null;
            }

            if (_fightCoroutine != null)
            {
                StopCoroutine(_fightCoroutine);
                _fightCoroutine = null;
            }

            if (_holdCoroutine != null)
            {
                StopCoroutine(_holdCoroutine);
                _holdCoroutine = null;
            }
        }
    }
}