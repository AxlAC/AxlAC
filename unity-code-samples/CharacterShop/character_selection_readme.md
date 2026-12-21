# Unity Character Selection & IAP System

A modular, data-driven **Character Selection** system for Unity supporting soft-currency unlocking, real-money In-App Purchases (Unity IAP), cross-platform purchase restoration, and decoupled persistence.

## Features

* **ScriptableObject-Driven Data:** Each character is defined by a `CharacterDataSO` asset, eliminating error-prone parallel Inspector arrays.
* **Decoupled Persistence:** Uses the `ICharacterDataProvider` interface to abstract save data, with a plug-and-play `PlayerPrefsCharacterDataProvider` included for quick prototyping.
* **Separated IAP Layer:** `CharacterIapHandler` isolates Unity IAP (`IDetailedStoreListener`), localized pricing, and Apple/Google Play restoration from UI logic.
* **Event-Driven Hooks:** Exposes `UnityEvent` callbacks (`onUiButtonClicked`, `onCharacterUnlocked`, `onPlayRequested`) to connect audio managers, analytics, or scene loaders without hard dependencies.

## Requirements

* **TextMeshPro** (`com.unity.textmeshpro`)
* **Unity In-App Purchasing** (`com.unity.purchasing`) if using `CharacterIapHandler`

## Files Included

| File | Description |
| ----- | ----- |
| `CharacterDataSO.cs` | ScriptableObject defining character ID, display name, sprites, unlock type, and pricing. |
| `ICharacterDataProvider.cs` | Interface for currency and unlock persistence, plus a default `PlayerPrefs` implementation. |
| `CharacterIapHandler.cs` | Handles Unity IAP initialization, non-consumable purchases, localized prices, and store restoration. |
| `CharacterSelectionManager.cs` | Coordinates the character grid, preview panel, currency display, and purchase workflows. |

## Setup

1. Copy the `CharacterSelection` folder into your project's `Assets/Scripts/` directory.
2. Create character assets via **Right Click > Create > Core > Character Selection > Character Data** and assign their IDs, sprites, and unlock settings.
3. Attach `CharacterSelectionManager` (and optionally `CharacterIapHandler`) to a UI controller `GameObject` in your scene.
4. Populate the **Characters** list and wire up your UI references (slot buttons, preview image, action buttons, and currency text) in the Inspector.
5. Connect your audio and scene-loading methods to the exposed **Events** in the Inspector.

## Usage Examples

### 1. Injecting a Custom Save Provider

Implement `ICharacterDataProvider` and inject it before `Start()` runs to connect your own backend or save system:

```csharp
using Core.CharacterSelection;
using UnityEngine;

/// <summary>
/// Bootstraps the character selection screen by injecting a custom persistence provider.
/// </summary>
public class CharacterSelectionBootstrap : MonoBehaviour
{
    [SerializeField] private CharacterSelectionManager selectionManager;

    /// <summary>
    /// Injects the custom data provider during Awake so it is ready before Start executes.
    /// </summary>
    private void Awake()
    {
        selectionManager.SetDataProvider(new CustomCloudDataProvider());
    }
}

/// <summary>
/// Example skeleton showing how to implement a custom persistence backend.
/// </summary>
public class CustomCloudDataProvider : ICharacterDataProvider
{
    /// <summary>
    /// Returns the player's current soft currency balance.
    /// </summary>
    public int GetCurrency() => 500;

    /// <summary>
    /// Attempts to deduct the specified amount of soft currency.
    /// </summary>
    public bool TrySpendCurrency(int amount) => true;

    /// <summary>
    /// Checks whether the specified character ID has been unlocked.
    /// </summary>
    public bool IsCharacterUnlocked(string characterId) => characterId == "hero_default";

    /// <summary>
    /// Marks the specified character ID as unlocked in persistent storage.
    /// </summary>
    public void UnlockCharacter(string characterId) { }

    /// <summary>
    /// Saves the currently selected character ID for the next gameplay session.
    /// </summary>
    public void SaveSelectedCharacter(string characterId) { }

    /// <summary>
    /// Retrieves the last selected character ID.
    /// </summary>
    public string GetSelectedCharacter() => "hero_default";
}
```

### 2. Handling Play & Audio Events

Hook a lightweight listener script to the `UnityEvent` fields on `CharacterSelectionManager` in the Inspector:

```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Listens to CharacterSelectionManager events to handle scene transitions and UI feedback.
/// </summary>
public class CharacterSelectionFlowListener : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "Gameplay";

    /// <summary>
    /// Invoked by CharacterSelectionManager.onPlayRequested when the player confirms their character.
    /// </summary>
    /// <param name="selectedCharacterId">The unique ID of the selected character.</param>
    public void OnPlayCharacter(string selectedCharacterId)
    {
        Debug.Log($"Starting game with character: {selectedCharacterId}");
        SceneManager.LoadScene(gameplaySceneName);
    }
}
```

## Notes

* If a character's `UnlockType` is set to `Free`, `CharacterSelectionManager` automatically unlocks it on initialization.
* Localized IAP prices refresh automatically once `CharacterIapHandler` finishes initializing with the platform store.