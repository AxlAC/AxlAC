using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Core.CharacterSelection
{
    /// <summary>
    /// Coordinates the character selection UI, preview updates, soft-currency unlocking,
    /// and real-money IAP integration via <see cref="CharacterIapHandler"/>.
    /// </summary>
    public class CharacterSelectionManager : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private List<CharacterDataSO> characters = new List<CharacterDataSO>();
        [SerializeField] private CharacterIapHandler iapHandler;

        [Header("Character Grid")]
        [SerializeField] private Button[] characterSlotButtons;

        [Header("Action Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button buySoftCurrencyButton;
        [SerializeField] private Button buyRealMoneyButton;
        [SerializeField] private Button restorePurchasesButton;

        [Header("Preview & Currency UI")]
        [SerializeField] private Image characterPreviewImage;
        [SerializeField] private TextMeshProUGUI characterNameText;
        [SerializeField] private GameObject priceContainer;
        [SerializeField] private TextMeshProUGUI characterPriceText;
        [SerializeField] private TextMeshProUGUI playerCurrencyText;
        [SerializeField] private GameObject insufficientCurrencyPopup;
        [SerializeField, Min(0.5f)] private float popupDuration = 3f;

        [Header("Events")]
        [SerializeField] private UnityEvent onUiButtonClicked;
        [SerializeField] private UnityEvent<string> onCharacterUnlocked;
        [SerializeField] private UnityEvent<string> onPlayRequested;

        private ICharacterDataProvider _dataProvider;
        private int _selectedIndex = -1;
        private bool _isTransactionInProgress;
        private bool _isPlayLocked;
        private Coroutine _popupCoroutine;

        /// <summary>
        /// Injects a custom persistence provider before Start() runs.
        /// If not called, a default <see cref="PlayerPrefsCharacterDataProvider"/> is used.
        /// </summary>
        /// <param name="dataProvider">Persistence provider implementation for currency and unlock state.</param>
        public void SetDataProvider(ICharacterDataProvider dataProvider)
        {
            _dataProvider = dataProvider;
        }

        /// <summary>
        /// Initializes the fallback data provider, hides temporary UI elements,
        /// binds button listeners, and subscribes to IAP events.
        /// </summary>
        private void Awake()
        {
            _dataProvider ??= new PlayerPrefsCharacterDataProvider();

            if (insufficientCurrencyPopup != null)
            {
                insufficientCurrencyPopup.SetActive(false);
            }

            if (priceContainer != null)
            {
                priceContainer.SetActive(false);
            }

            BindActionButtons();
            SubscribeIapEvents();
        }

        /// <summary>
        /// Populates currency display and character slots, initializes Unity IAP if assigned,
        /// and selects the initial character.
        /// </summary>
        private void Start()
        {
            RefreshCurrencyDisplay();
            InitializeCharacterSlots();

            if (iapHandler != null)
            {
                iapHandler.Initialize(characters);
            }

            SelectInitialCharacter();
        }

        /// <summary>
        /// Cleans up IAP event subscriptions when the object is destroyed.
        /// </summary>
        private void OnDestroy()
        {
            UnsubscribeIapEvents();
        }

        /// <summary>
        /// Binds click listeners for play, soft-currency purchase, real-money purchase,
        /// and purchase restoration buttons.
        /// </summary>
        private void BindActionButtons()
        {
            if (playButton != null)
            {
                playButton.onClick.AddListener(HandlePlayClicked);
            }

            if (buySoftCurrencyButton != null)
            {
                buySoftCurrencyButton.onClick.AddListener(HandleSoftCurrencyPurchase);
            }

            if (buyRealMoneyButton != null)
            {
                buyRealMoneyButton.onClick.AddListener(HandleRealMoneyPurchase);
            }

            if (restorePurchasesButton != null && iapHandler != null)
            {
                restorePurchasesButton.onClick.AddListener(() =>
                {
                    onUiButtonClicked?.Invoke();
                    iapHandler.RestorePurchases();
                });
            }
        }

        /// <summary>
        /// Subscribes to initialization, purchase success, and purchase failure events
        /// exposed by <see cref="CharacterIapHandler"/>.
        /// </summary>
        private void SubscribeIapEvents()
        {
            if (iapHandler == null)
            {
                return;
            }

            iapHandler.OnIapInitialized += HandleIapInitialized;
            iapHandler.OnProductPurchased += HandleIapProductPurchased;
            iapHandler.OnProductPurchaseFailed += HandleIapPurchaseFailed;
        }

        /// <summary>
        /// Unsubscribes from all <see cref="CharacterIapHandler"/> events.
        /// </summary>
        private void UnsubscribeIapEvents()
        {
            if (iapHandler == null)
            {
                return;
            }

            iapHandler.OnIapInitialized -= HandleIapInitialized;
            iapHandler.OnProductPurchased -= HandleIapProductPurchased;
            iapHandler.OnProductPurchaseFailed -= HandleIapPurchaseFailed;
        }

        /// <summary>
        /// Unlocks any free characters, updates each slot's icon, and binds click handlers
        /// to select the corresponding character.
        /// </summary>
        private void InitializeCharacterSlots()
        {
            int count = Mathf.Min(characters.Count, characterSlotButtons.Length);

            for (int i = 0; i < count; i++)
            {
                int slotIndex = i;
                CharacterDataSO data = characters[i];

                if (data.UnlockType == CharacterUnlockType.Free && !_dataProvider.IsCharacterUnlocked(data.CharacterId))
                {
                    _dataProvider.UnlockCharacter(data.CharacterId);
                }

                UpdateSlotVisual(slotIndex);

                characterSlotButtons[i].onClick.RemoveAllListeners();
                characterSlotButtons[i].onClick.AddListener(() => SelectCharacter(slotIndex, playSound: true));
            }
        }

        /// <summary>
        /// Selects the previously saved character if unlocked; otherwise falls back
        /// to the first unlocked character or index zero.
        /// </summary>
        private void SelectInitialCharacter()
        {
            if (characters.Count == 0)
            {
                return;
            }

            string savedId = _dataProvider.GetSelectedCharacter();
            int initialIndex = characters.FindIndex(c => c.CharacterId == savedId && _dataProvider.IsCharacterUnlocked(c.CharacterId));

            if (initialIndex < 0)
            {
                initialIndex = characters.FindIndex(c => _dataProvider.IsCharacterUnlocked(c.CharacterId));
            }

            SelectCharacter(Mathf.Max(0, initialIndex), playSound: false);
        }

        /// <summary>
        /// Displays the selected character's preview, localized or soft-currency price,
        /// and available action buttons.
        /// </summary>
        /// <param name="index">Index of the character in the <see cref="characters"/> list.</param>
        /// <param name="playSound">If true, invokes <see cref="onUiButtonClicked"/> for UI audio feedback.</param>
        public void SelectCharacter(int index, bool playSound = true)
        {
            if (index < 0 || index >= characters.Count)
            {
                return;
            }

            HideInsufficientCurrencyPopup();
            _isTransactionInProgress = false;

            if (playSound)
            {
                onUiButtonClicked?.Invoke();
            }

            _selectedIndex = index;
            CharacterDataSO data = characters[index];
            bool isUnlocked = _dataProvider.IsCharacterUnlocked(data.CharacterId);

            if (characterNameText != null)
            {
                characterNameText.text = data.DisplayName;
            }

            if (characterPreviewImage != null)
            {
                characterPreviewImage.sprite = isUnlocked ? data.UnlockedPreview : data.LockedPreview;
            }

            UpdateActionButtons(data, isUnlocked);
        }

        /// <summary>
        /// Toggles play, purchase, and price UI elements based on the character's unlock state
        /// and configured <see cref="CharacterUnlockType"/>.
        /// </summary>
        /// <param name="data">Character metadata asset to evaluate.</param>
        /// <param name="isUnlocked">Whether the player currently owns this character.</param>
        private void UpdateActionButtons(CharacterDataSO data, bool isUnlocked)
        {
            SetButtonState(playButton, isUnlocked, interactable: !_isPlayLocked);
            SetButtonState(buySoftCurrencyButton, false);
            SetButtonState(buyRealMoneyButton, false);

            if (priceContainer != null)
            {
                priceContainer.SetActive(false);
            }

            if (isUnlocked)
            {
                return;
            }

            switch (data.UnlockType)
            {
                case CharacterUnlockType.SoftCurrency:
                    SetButtonState(buySoftCurrencyButton, true);
                    if (characterPriceText != null)
                    {
                        characterPriceText.text = data.SoftCurrencyPrice.ToString();
                    }
                    if (priceContainer != null)
                    {
                        priceContainer.SetActive(true);
                    }
                    break;

                case CharacterUnlockType.RealMoneyIAP:
                    SetButtonState(buyRealMoneyButton, true);
                    if (iapHandler != null && iapHandler.TryGetLocalizedPrice(data.IapProductId, out string localizedPrice))
                    {
                        if (characterPriceText != null)
                        {
                            characterPriceText.text = localizedPrice;
                        }
                        if (priceContainer != null)
                        {
                            priceContainer.SetActive(true);
                        }
                    }
                    break;

                case CharacterUnlockType.Unavailable:
                default:
                    break;
            }
        }

        /// <summary>
        /// Saves the selected unlocked character, locks further play clicks,
        /// and raises <see cref="onPlayRequested"/>.
        /// </summary>
        private void HandlePlayClicked()
        {
            if (_isPlayLocked || _selectedIndex < 0)
            {
                return;
            }

            CharacterDataSO data = characters[_selectedIndex];
            if (!_dataProvider.IsCharacterUnlocked(data.CharacterId))
            {
                return;
            }

            onUiButtonClicked?.Invoke();
            _isPlayLocked = true;

            if (playButton != null)
            {
                playButton.interactable = false;
            }

            _dataProvider.SaveSelectedCharacter(data.CharacterId);
            onPlayRequested?.Invoke(data.CharacterId);
        }

        /// <summary>
        /// Attempts to purchase the selected character using soft currency.
        /// Displays the insufficient currency popup if the player lacks funds.
        /// </summary>
        private void HandleSoftCurrencyPurchase()
        {
            if (_isTransactionInProgress || _selectedIndex < 0)
            {
                return;
            }

            CharacterDataSO data = characters[_selectedIndex];
            onUiButtonClicked?.Invoke();
            _isTransactionInProgress = true;

            if (buySoftCurrencyButton != null)
            {
                buySoftCurrencyButton.interactable = false;
            }

            if (_dataProvider.TrySpendCurrency(data.SoftCurrencyPrice))
            {
                CompleteCharacterUnlock(_selectedIndex);
                RefreshCurrencyDisplay();
                _isTransactionInProgress = false;
            }
            else
            {
                _popupCoroutine = StartCoroutine(ShowInsufficientCurrencyRoutine());
            }
        }

        /// <summary>
        /// Initiates a real-money IAP transaction for the currently selected character.
        /// Re-enables the purchase button if the request could not be started.
        /// </summary>
        private void HandleRealMoneyPurchase()
        {
            if (_isTransactionInProgress || _selectedIndex < 0 || iapHandler == null)
            {
                return;
            }

            CharacterDataSO data = characters[_selectedIndex];
            onUiButtonClicked?.Invoke();
            _isTransactionInProgress = true;

            if (buyRealMoneyButton != null)
            {
                buyRealMoneyButton.interactable = false;
            }

            if (!iapHandler.TryBuyProduct(data.IapProductId))
            {
                _isTransactionInProgress = false;
                if (buyRealMoneyButton != null)
                {
                    buyRealMoneyButton.interactable = true;
                }
            }
        }

        /// <summary>
        /// Refreshes the active selection once Unity IAP finishes initializing
        /// so localized store prices appear immediately.
        /// </summary>
        private void HandleIapInitialized()
        {
            if (_selectedIndex >= 0)
            {
                SelectCharacter(_selectedIndex, playSound: false);
            }
        }

        /// <summary>
        /// Handles a completed or restored IAP purchase by unlocking the matching character.
        /// </summary>
        /// <param name="productId">Store product ID returned by Unity IAP.</param>
        private void HandleIapProductPurchased(string productId)
        {
            for (int i = 0; i < characters.Count; i++)
            {
                CharacterDataSO data = characters[i];
                if (data.UnlockType == CharacterUnlockType.RealMoneyIAP &&
                    string.Equals(data.IapProductId, productId, StringComparison.Ordinal))
                {
                    CompleteCharacterUnlock(i);
                    break;
                }
            }

            _isTransactionInProgress = false;
        }

        /// <summary>
        /// Resets transaction state and re-enables the IAP button when a purchase fails or is canceled.
        /// </summary>
        /// <param name="productId">Store product ID whose purchase failed.</param>
        /// <param name="reason">Failure reason reported by Unity IAP.</param>
        private void HandleIapPurchaseFailed(string productId, string reason)
        {
            _isTransactionInProgress = false;
            if (buyRealMoneyButton != null)
            {
                buyRealMoneyButton.interactable = true;
            }
        }

        /// <summary>
        /// Persists the unlock state, updates the slot icon, notifies listeners,
        /// and refreshes the preview if the unlocked character is currently selected.
        /// </summary>
        /// <param name="index">Index of the character being unlocked.</param>
        private void CompleteCharacterUnlock(int index)
        {
            CharacterDataSO data = characters[index];
            _dataProvider.UnlockCharacter(data.CharacterId);
            UpdateSlotVisual(index);
            onCharacterUnlocked?.Invoke(data.CharacterId);

            if (_selectedIndex == index)
            {
                SelectCharacter(index, playSound: false);
            }
        }

        /// <summary>
        /// Updates the grid button sprite to reflect whether the character at the given index is unlocked.
        /// </summary>
        /// <param name="index">Slot index in <see cref="characterSlotButtons"/> and <see cref="characters"/>.</param>
        private void UpdateSlotVisual(int index)
        {
            if (index < 0 || index >= characterSlotButtons.Length || index >= characters.Count)
            {
                return;
            }

            Image slotImage = characterSlotButtons[index].GetComponent<Image>();
            if (slotImage == null)
            {
                return;
            }

            CharacterDataSO data = characters[index];
            bool isUnlocked = _dataProvider.IsCharacterUnlocked(data.CharacterId);
            slotImage.sprite = isUnlocked ? data.UnlockedIcon : data.LockedIcon;
        }

        /// <summary>
        /// Updates the currency text label with the latest balance from <see cref="_dataProvider"/>.
        /// </summary>
        private void RefreshCurrencyDisplay()
        {
            if (playerCurrencyText != null)
            {
                playerCurrencyText.text = _dataProvider.GetCurrency().ToString();
            }
        }

        /// <summary>
        /// Displays the insufficient currency popup for <see cref="popupDuration"/> seconds,
        /// then hides it and re-enables soft-currency purchases.
        /// </summary>
        /// <returns>Coroutine enumerator.</returns>
        private IEnumerator ShowInsufficientCurrencyRoutine()
        {
            if (insufficientCurrencyPopup != null)
            {
                insufficientCurrencyPopup.SetActive(true);
            }

            yield return new WaitForSeconds(popupDuration);

            HideInsufficientCurrencyPopup();
            _isTransactionInProgress = false;

            if (buySoftCurrencyButton != null)
            {
                buySoftCurrencyButton.interactable = true;
            }
        }

        /// <summary>
        /// Stops any active insufficient currency coroutine and hides the popup immediately.
        /// </summary>
        private void HideInsufficientCurrencyPopup()
        {
            if (_popupCoroutine != null)
            {
                StopCoroutine(_popupCoroutine);
                _popupCoroutine = null;
            }

            if (insufficientCurrencyPopup != null)
            {
                insufficientCurrencyPopup.SetActive(false);
            }
        }

        /// <summary>
        /// Safely updates a button's active and interactable states when the reference is assigned.
        /// </summary>
        /// <param name="button">Target UI button.</param>
        /// <param name="active">Whether the button GameObject should be active.</param>
        /// <param name="interactable">Whether the button should accept input.</param>
        private static void SetButtonState(Button button, bool active, bool interactable = true)
        {
            if (button == null)
            {
                return;
            }

            button.gameObject.SetActive(active);
            button.interactable = interactable;
        }
    }
}