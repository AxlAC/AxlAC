using UnityEngine;

namespace Core.CharacterSelection
{
    /// <summary>
    /// Defines how a character can be acquired by the player.
    /// </summary>
    public enum CharacterUnlockType
    {
        Free,
        SoftCurrency,
        RealMoneyIAP,
        Unavailable
    }

    /// <summary>
    /// ScriptableObject holding all visual assets, metadata, and pricing rules for a selectable character.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCharacterData", menuName = "Core/Character Selection/Character Data")]
    public class CharacterDataSO : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string characterId;
        [SerializeField] private string displayName;

        [Header("Visuals")]
        [SerializeField] private Sprite unlockedIcon;
        [SerializeField] private Sprite lockedIcon;
        [SerializeField] private Sprite unlockedPreview;
        [SerializeField] private Sprite lockedPreview;

        [Header("Unlock & Pricing")]
        [SerializeField] private CharacterUnlockType unlockType = CharacterUnlockType.SoftCurrency;
        [SerializeField, Min(0)] private int softCurrencyPrice;
        [SerializeField] private string iapProductId;

        public string CharacterId => characterId;
        public string DisplayName => displayName;
        public Sprite UnlockedIcon => unlockedIcon;
        public Sprite LockedIcon => lockedIcon;
        public Sprite UnlockedPreview => unlockedPreview;
        public Sprite LockedPreview => lockedPreview;
        public CharacterUnlockType UnlockType => unlockType;
        public int SoftCurrencyPrice => softCurrencyPrice;
        public string IapProductId => iapProductId;
    }
}