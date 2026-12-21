using System;
using UnityEngine;
using UnityEngine.Events;

namespace Core.BossFight
{
    /// <summary>
    /// Manages boss selection (sequential or non-repeating random), activation,
    /// lifecycle coordination, and event forwarding across encounters.
    /// </summary>
    public class BossCycleManager : MonoBehaviour
    {
        [Header("Boss Roster")]
        [SerializeField] private BossBase[] bosses;
        [SerializeField] private bool randomizeOrder;

        [Header("Events")]
        [SerializeField] private UnityEvent<BossBase> onBossPrepared;
        [SerializeField] private UnityEvent onBossDeactivatedUnityEvent;

        private int _currentIndex = -1;
        private ILaneProvider _laneProvider;

        /// <summary>
        /// Singleton instance of the <see cref="BossCycleManager"/> in the active scene.
        /// </summary>
        public static BossCycleManager Instance { get; private set; }

        /// <summary>
        /// Gets the currently selected boss instance.
        /// </summary>
        public BossBase CurrentBoss { get; private set; }

        /// <summary>
        /// Invoked when the currently active boss finishes its encounter and deactivates.
        /// </summary>
        public event Action OnBossDeactivated;

        /// <summary>
        /// Enforces the Singleton pattern and destroys duplicate instances.
        /// </summary>
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        /// <summary>
        /// Deactivates all configured boss GameObjects on startup.
        /// </summary>
        private void Start()
        {
            if (bosses == null)
            {
                return;
            }

            foreach (BossBase boss in bosses)
            {
                if (boss != null)
                {
                    boss.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Unsubscribes from the active boss events and clears the Singleton reference on destruction.
        /// </summary>
        private void OnDestroy()
        {
            if (CurrentBoss != null)
            {
                CurrentBoss.OnBossDeactivated -= ForwardBossDeactivated;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Assigns a shared <see cref="ILaneProvider"/> that will be passed to every boss when prepared.
        /// </summary>
        /// <param name="laneProvider">Lane provider implementation for the current level.</param>
        public void SetLaneProvider(ILaneProvider laneProvider)
        {
            _laneProvider = laneProvider;

            if (CurrentBoss != null)
            {
                CurrentBoss.SetLaneProvider(_laneProvider);
            }
        }

        /// <summary>
        /// Selects, activates, and positions the next boss in the cycle behind the arena.
        /// Call this before starting the encounter transition.
        /// </summary>
        /// <returns>The prepared <see cref="BossBase"/> instance, or null if no bosses are configured.</returns>
        public BossBase PrepareNextBoss()
        {
            SelectNextBoss();
            return CurrentBoss;
        }

        /// <summary>
        /// Orders the currently prepared boss to enter its combat position and begin fighting.
        /// Connect this method to your player positioning or cutscene-finished event.
        /// </summary>
        public void StartCurrentBoss()
        {
            if (CurrentBoss != null)
            {
                CurrentBoss.EnterFight();
            }
        }

        /// <summary>
        /// Orders the active boss to retreat to its back anchor if it is currently active in the scene.
        /// Useful for external level triggers such as elevation changes or stairs.
        /// </summary>
        public void RetreatCurrentBoss()
        {
            if (CurrentBoss != null && CurrentBoss.gameObject.activeInHierarchy)
            {
                CurrentBoss.RetreatToBack();
            }
        }

        /// <summary>
        /// Deactivates the previous boss, picks the next boss sequentially or randomly without
        /// repeating the previous index, activates it behind the arena, and subscribes to its events.
        /// </summary>
        private void SelectNextBoss()
        {
            if (bosses == null || bosses.Length == 0)
            {
                Debug.LogWarning("[BossCycleManager] No bosses assigned in the roster.");
                return;
            }

            if (CurrentBoss != null)
            {
                CurrentBoss.OnBossDeactivated -= ForwardBossDeactivated;
                CurrentBoss.gameObject.SetActive(false);
            }

            if (randomizeOrder && bosses.Length > 1)
            {
                int nextIndex;
                do
                {
                    nextIndex = UnityEngine.Random.Range(0, bosses.Length);
                } while (nextIndex == _currentIndex);

                _currentIndex = nextIndex;
            }
            else
            {
                _currentIndex = (_currentIndex + 1) % bosses.Length;
            }

            CurrentBoss = bosses[_currentIndex];
            if (CurrentBoss == null)
            {
                Debug.LogError($"[BossCycleManager] Boss entry at index {_currentIndex} is null.");
                return;
            }

            CurrentBoss.SetLaneProvider(_laneProvider);
            CurrentBoss.gameObject.SetActive(true);
            CurrentBoss.PlaceBehind();
            CurrentBoss.OnBossDeactivated += ForwardBossDeactivated;

            onBossPrepared?.Invoke(CurrentBoss);
        }

        /// <summary>
        /// Forwards the active boss's deactivation event to external C# and UnityEvent subscribers.
        /// </summary>
        private void ForwardBossDeactivated()
        {
            OnBossDeactivated?.Invoke();
            onBossDeactivatedUnityEvent?.Invoke();
        }
    }
}