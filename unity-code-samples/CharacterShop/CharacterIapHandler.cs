#pragma warning disable 0618

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace Core.CharacterSelection
{
    /// <summary>
    /// Handles Unity IAP initialization, non-consumable character purchases, localized pricing,
    /// and cross-platform purchase restoration (Apple App Store & Google Play).
    /// Requires the Unity In-App Purchasing package (com.unity.purchasing).
    /// </summary>
    public class CharacterIapHandler : MonoBehaviour, IDetailedStoreListener
    {
        public event Action OnIapInitialized;
        public event Action<string> OnProductPurchased;
        public event Action<string, string> OnProductPurchaseFailed;
        public event Action<bool, string> OnRestoreCompleted;

        private IStoreController _storeController;
        private IExtensionProvider _extensionProvider;

        public bool IsInitialized => _storeController != null && _extensionProvider != null;

        /// <summary>
        /// Registers all real-money character products and initializes Unity Purchasing.
        /// </summary>
        /// <param name="characters">Collection of character assets to inspect for IAP product IDs.</param>
        public void Initialize(IEnumerable<CharacterDataSO> characters)
        {
            if (IsInitialized)
            {
                return;
            }

            ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

            foreach (CharacterDataSO character in characters)
            {
                if (character != null &&
                    character.UnlockType == CharacterUnlockType.RealMoneyIAP &&
                    !string.IsNullOrWhiteSpace(character.IapProductId))
                {
                    builder.AddProduct(character.IapProductId, ProductType.NonConsumable);
                }
            }

            UnityPurchasing.Initialize(this, builder);
        }

        /// <summary>
        /// Retrieves the store-localized price string for a given IAP product ID.
        /// </summary>
        public bool TryGetLocalizedPrice(string productId, out string localizedPrice)
        {
            localizedPrice = string.Empty;

            if (!IsInitialized || string.IsNullOrWhiteSpace(productId))
            {
                return false;
            }

            Product product = _storeController.products.WithID(productId);
            if (product == null || product.metadata == null)
            {
                return false;
            }

            localizedPrice = product.metadata.localizedPriceString;
            return true;
        }

        /// <summary>
        /// Initiates a real-money purchase flow for the specified product ID.
        /// </summary>
        /// <returns>True if the purchase request was dispatched to the store; otherwise false.</returns>
        public bool TryBuyProduct(string productId)
        {
            if (!IsInitialized || string.IsNullOrWhiteSpace(productId))
            {
                Debug.LogWarning("[CharacterIapHandler] Store is not initialized or product ID is empty.");
                return false;
            }

            Product product = _storeController.products.WithID(productId);
            if (product != null && product.availableToPurchase)
            {
                _storeController.InitiatePurchase(product);
                return true;
            }

            Debug.LogError($"[CharacterIapHandler] Product '{productId}' is unavailable or not configured in the store.");
            return false;
        }

        /// <summary>
        /// Restores previously purchased non-consumable products on Apple and Google Play platforms.
        /// </summary>
        public void RestorePurchases()
        {
            if (!IsInitialized)
            {
                Debug.LogWarning("[CharacterIapHandler] Cannot restore purchases before IAP initialization completes.");
                return;
            }

            if (Application.platform == RuntimePlatform.IPhonePlayer ||
                Application.platform == RuntimePlatform.OSXPlayer ||
                Application.platform == RuntimePlatform.tvOS)
            {
                IAppleExtensions apple = _extensionProvider.GetExtension<IAppleExtensions>();
                apple.RestoreTransactions((result, message) =>
                {
                    Debug.Log($"[CharacterIapHandler] Apple restore finished. Success: {result}. Message: {message}");
                    OnRestoreCompleted?.Invoke(result, message);
                });
            }
            else if (Application.platform == RuntimePlatform.Android)
            {
                IGooglePlayStoreExtensions google = _extensionProvider.GetExtension<IGooglePlayStoreExtensions>();
                google.RestoreTransactions((result, message) =>
                {
                    Debug.Log($"[CharacterIapHandler] Google Play restore finished. Success: {result}. Message: {message}");
                    OnRestoreCompleted?.Invoke(result, message);
                });
            }
        }

        #region IDetailedStoreListener Implementation
        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _storeController = controller;
            _extensionProvider = extensions;
            OnIapInitialized?.Invoke();
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            string purchasedId = args.purchasedProduct.definition.id;
            OnProductPurchased?.Invoke(purchasedId);
            return PurchaseProcessingResult.Complete;
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            Debug.LogError($"[CharacterIapHandler] IAP initialization failed: {error}");
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            Debug.LogError($"[CharacterIapHandler] IAP initialization failed: {error} - {message}");
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            Debug.LogError($"[CharacterIapHandler] Purchase failed for '{product?.definition?.id}': {failureReason}");
            OnProductPurchaseFailed?.Invoke(product?.definition?.id, failureReason.ToString());
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            Debug.LogError($"[CharacterIapHandler] Purchase failed for '{product?.definition?.id}': {failureDescription.message}");
            OnProductPurchaseFailed?.Invoke(product?.definition?.id, failureDescription.message);
        }
        #endregion
    }
}