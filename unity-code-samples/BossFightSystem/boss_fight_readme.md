# Unity Boss Fight & Cycle System

A modular, event-driven **Boss Fight** framework for Unity that manages boss rosters, smooth multi-lane positioning, timed combat lifecycles, and decoupled weapon controllers.

## Features

* **Sequential or Non-Repeating Random Cycles:** `BossCycleManager` selects, activates, and coordinates multiple bosses without repeating the same boss back-to-back.
* **Multi-Lane Elevation Support:** Uses `ILaneProvider` and `LaneAnchorSet` so bosses automatically align with Top, Middle, or Bottom level tiers.
* **Extensible Base Class:** `BossBase` handles movement interpolation, combat timers, and safe coroutine cancellation, leaving subclasses to implement only `OnFightStart()` and `OnFightEnd()`.
* **Decoupled Weapon Interface:** `IBossWeapon` separates attack execution from boss lifecycle logic, demonstrated by `RangedBoss` and `LaserBossWeapon`.
* **Event-Driven Integration:** Exposes C# `event Action` and Inspector `UnityEvent` hooks for audio managers, level bridges, cutscenes, and player positioning scripts.

## Files Included

| File | Description |
| ----- | ----- |
| `BossTypes.cs` | Core enums (`BossPosition`, `VerticalLane`), `ILaneProvider` interface, and `LaneAnchorSet` struct. |
| `BossBase.cs` | Abstract base class handling anchor transitions, fight duration, and activation/deactivation events. |
| `BossCycleManager.cs` | Singleton manager that prepares, starts, retreats, and cycles through configured bosses. |
| `IBossWeapon.cs` | Interface for boss weapons or attack controllers (`PrepareAttack`, `StartAttacking`, `StopAttacking`). |
| `RangedBoss.cs` | Concrete `BossBase` implementation that operates an `IBossWeapon` after a configurable opening delay. |
| `LaserBossWeapon.cs` | Concrete `IBossWeapon` implementation controlling an Animator-driven laser attack cycle. |

## Setup

1. Copy the `BossFight` folder into your project's `Assets/Scripts/` directory.
2. Create an empty `GameObject` in your scene and attach `BossCycleManager`.
3. Add one or more boss prefabs (e.g., using `RangedBoss`) to your scene and assign them to the **Bosses** array on `BossCycleManager`.
4. Configure each boss's **Mid Anchors**, **Behind Anchors**, and **Front Catch Anchor** Transforms in the Inspector.
5. If using `LaserBossWeapon`, attach it to the boss (or a child object) with an `Animator`, assign the **Laser Object**, and add an **Animation Event** calling `FireLaser()` at the end of the `PrepareShot` animation clip.
6. Connect your audio SFX and level triggers to the exposed **UnityEvents** in the Inspector.

## Usage Examples

### 1. Connecting a Lane Provider & Starting an Encounter

```csharp
using Core.BossFight;
using UnityEngine;

/// <summary>
/// Example level controller that supplies the active vertical lane
/// and triggers boss encounters through BossCycleManager.
/// </summary>
public class LevelBossTrigger : MonoBehaviour, ILaneProvider
{
    /// <summary>
    /// Gets the currently active vertical lane in the level.
    /// </summary>
    public VerticalLane CurrentLane { get; private set; } = VerticalLane.Middle;

    /// <summary>
    /// Registers this lane provider with the BossCycleManager on startup.
    /// </summary>
    private void Start()
    {
        BossCycleManager.Instance.SetLaneProvider(this);
        BossCycleManager.Instance.OnBossDeactivated += HandleBossEncounterEnded;
    }

    /// <summary>
    /// Unsubscribes from BossCycleManager events when destroyed.
    /// </summary>
    private void OnDestroy()
    {
        if (BossCycleManager.Instance != null)
        {
            BossCycleManager.Instance.OnBossDeactivated -= HandleBossEncounterEnded;
        }
    }

    /// <summary>
    /// Prepares the next boss in the roster and immediately starts the fight.
    /// </summary>
    public void TriggerEncounter()
    {
        BossBase nextBoss = BossCycleManager.Instance.PrepareNextBoss();
        if (nextBoss != null)
        {
            BossCycleManager.Instance.StartCurrentBoss();
        }
    }

    /// <summary>
    /// Invoked when the active boss finishes its encounter and retreats.
    /// </summary>
    private void HandleBossEncounterEnded()
    {
        Debug.Log("Boss encounter finished. Resuming normal level progression.");
    }
}
```

### 2. Creating a Custom Boss Subclass

```csharp
using System.Collections;
using Core.BossFight;
using UnityEngine;

/// <summary>
/// Example custom boss that performs a brief telegraph before enabling a hazard zone.
/// </summary>
public class HazardBoss : BossBase
{
    [SerializeField] private GameObject hazardZone;
    [SerializeField] private float telegraphDelay = 1f;

    /// <summary>
    /// Waits for the telegraph delay and activates the hazard zone.
    /// </summary>
    /// <returns>Coroutine enumerator.</returns>
    protected override IEnumerator OnFightStart()
    {
        yield return new WaitForSeconds(telegraphDelay);

        if (hazardZone != null)
        {
            hazardZone.SetActive(true);
        }
    }

    /// <summary>
    /// Disables the hazard zone when the fight ends or is interrupted.
    /// </summary>
    protected override void OnFightEnd()
    {
        if (hazardZone != null)
        {
            hazardZone.SetActive(false);
        }
    }
}
```