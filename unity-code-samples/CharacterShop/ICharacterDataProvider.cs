using UnityEngine;

namespace Core.CharacterSelection
{
    /// <summary>
    /// Abstraction for persisting player currency, unlocked characters, and the currently selected character.
    /// Implement this interface to connect your own save system (JSON, Cloud Save, PlayFab, etc.).
    /// </summary>
    public interface ICharacterDataProvider
    {
        int GetCurrency();
        bool TrySpendCurrency(int amount);
        bool IsCharacterUnlocked(string characterId);
        void UnlockCharacter(string characterId);
        void SaveSelectedCharacter(string characterId);
        string GetSelectedCharacter();
    }

    /// <summary>
    /// Lightweight default implementation using Unity's PlayerPrefs for plug-and-play testing.
    /// </summary>
    public class PlayerPrefsCharacterDataProvider : ICharacterDataProvider
    {
        private const string CurrencyKey = "CharSelect_Currency";
        private const string SelectedKey = "CharSelect_SelectedId";
        private const string UnlockPrefix = "CharSelect_Unlocked_";

        public int GetCurrency() => PlayerPrefs.GetInt(CurrencyKey, 0);

        public bool TrySpendCurrency(int amount)
        {
            int current = GetCurrency();
            if (current < amount)
            {
                return false;
            }

            PlayerPrefs.SetInt(CurrencyKey, current - amount);
            PlayerPrefs.Save();
            return true;
        }

        public bool IsCharacterUnlocked(string characterId)
        {
            return PlayerPrefs.GetInt(UnlockPrefix + characterId, 0) == 1;
        }

        public void UnlockCharacter(string characterId)
        {
            PlayerPrefs.SetInt(UnlockPrefix + characterId, 1);
            PlayerPrefs.Save();
        }

        public void SaveSelectedCharacter(string characterId)
        {
            PlayerPrefs.SetString(SelectedKey, characterId);
            PlayerPrefs.Save();
        }

        public string GetSelectedCharacter() => PlayerPrefs.GetString(SelectedKey, string.Empty);
    }
}