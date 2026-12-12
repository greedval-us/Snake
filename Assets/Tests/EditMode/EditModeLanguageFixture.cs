using NUnit.Framework;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace SnakeWords.Tests
{
    /// <summary>Legacy Russian fixtures must not depend on the developer's selected language.</summary>
    [SetUpFixture]
    public sealed class EditModeLanguageFixture
    {
        bool hadPreference;
        string preference;
        GameLanguage previousLanguage;
        Locale previousLocale;

        [OneTimeSetUp]
        public void PreserveLanguageAndUseRussian()
        {
            hadPreference = PlayerPrefs.HasKey(L10n.PreferenceKey);
            preference = PlayerPrefs.GetString(L10n.PreferenceKey);
            previousLanguage = L10n.Language;
            if (LocalizationSettings.HasSettings)
            {
                var selected = LocalizationSettings.SelectedLocaleAsync;
                if (selected.IsValid() && selected.IsDone) previousLocale = selected.Result;
            }
            L10n.SetLanguage(GameLanguage.Russian);
        }

        [OneTimeTearDown]
        public void RestoreLanguageAndPreference()
        {
            L10n.SetLanguage(previousLanguage);
            if (previousLocale != null && LocalizationSettings.HasSettings)
                LocalizationSettings.SelectedLocale = previousLocale;
            if (hadPreference) PlayerPrefs.SetString(L10n.PreferenceKey, preference);
            else PlayerPrefs.DeleteKey(L10n.PreferenceKey);
            PlayerPrefs.Save();
        }
    }
}
