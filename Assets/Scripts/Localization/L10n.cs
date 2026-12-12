using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace SnakeWords
{
    public enum GameLanguage { Russian, English }

    /// <summary>Game text facade. Unity Localization.SelectedLocale is the only active language state.</summary>
    public static class L10n
    {
        public const string TableName = "SnakeWords UI";
        public const string PreferenceKey = "SnakeWords.Language";
        private static bool ready;
        private static Dictionary<string, SourcePair> sources;
        private static readonly Dictionary<string, string> resolved = new Dictionary<string, string>();
        public static event Action Changed;

        [Serializable] public sealed class SourcePair { public string russian; public string english; }
        [Serializable] public sealed class SourceCatalog { public SourcePair[] entries; }

        public static GameLanguage Language
        {
            get
            {
                if (LocalizationSettings.HasSettings)
                {
                    var selected = LocalizationSettings.SelectedLocaleAsync;
                    if (selected.IsValid() && selected.IsDone && selected.Result != null)
                        return selected.Result.Identifier.Code.StartsWith("ru", StringComparison.OrdinalIgnoreCase)
                            ? GameLanguage.Russian : GameLanguage.English;
                }
                return PreferredLanguage;
            }
        }
        public static bool IsEnglish => Language == GameLanguage.English;
        public static GameLanguage PreferredLanguage => PlayerPrefs.HasKey(PreferenceKey)
            ? (PlayerPrefs.GetString(PreferenceKey) == "ru" ? GameLanguage.Russian : GameLanguage.English)
            : Application.isEditor || Application.systemLanguage == SystemLanguage.Russian ? GameLanguage.Russian : GameLanguage.English;

        public static IEnumerator Initialize()
        {
            if (!LocalizationSettings.HasSettings) yield break;
            LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
            yield return LocalizationSettings.InitializationOperation;
            var preferred = LocalizationSettings.AvailableLocales.GetLocale(PreferredLanguage == GameLanguage.Russian ? "ru" : "en");
            if (preferred != null) LocalizationSettings.SelectedLocale = preferred;
            foreach (var locale in LocalizationSettings.AvailableLocales.Locales)
                yield return LocalizationSettings.StringDatabase.PreloadTables(TableName, locale);
            ready = true;
            resolved.Clear();
            Changed?.Invoke();
        }

        public static void SetLanguage(GameLanguage language)
        {
            string code = language == GameLanguage.Russian ? "ru" : "en";
            PlayerPrefs.SetString(PreferenceKey, code);
            PlayerPrefs.Save();
            if (!LocalizationSettings.HasSettings) return;
            var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (locale != null) LocalizationSettings.SelectedLocale = locale;
        }

        public static string Tr(string russian, string english)
        {
            if (russian == null) return english ?? string.Empty;
            string key = Key(russian, english);
            string cacheKey = (IsEnglish ? "en_" : "ru_") + key;
            if (resolved.TryGetValue(cacheKey, out string value)) return value;
            value = IsEnglish ? english : russian;
            if (ready && LocalizationSettings.HasSettings)
            {
                // Both tables are preloaded during bootstrap, so this never stalls a gameplay frame.
                var table = LocalizationSettings.StringDatabase.GetTable(TableName);
                if (table != null && table.GetEntry(key) != null)
                    value = LocalizationSettings.StringDatabase.GetLocalizedString(TableName, key);
            }
            resolved[cacheKey] = value;
            return value;
        }

        public static string LocalizeExisting(string value)
        {
            return TryGetPair(value, out var pair) ? Tr(pair.russian, pair.english) : value;
        }

        public static bool TryGetPair(string value, out SourcePair pair)
        {
            if (sources == null)
            {
                sources = new Dictionary<string, SourcePair>(StringComparer.Ordinal);
                var asset = Resources.Load<TextAsset>("LocalizationSources");
                var catalog = asset != null ? JsonUtility.FromJson<SourceCatalog>(asset.text) : null;
                if (catalog?.entries != null)
                    foreach (var entry in catalog.entries)
                    {
                        if (!string.IsNullOrEmpty(entry.russian)) sources.TryAdd(entry.russian, entry);
                        if (!string.IsNullOrEmpty(entry.english)) sources.TryAdd(entry.english, entry);
                    }
            }
            pair = null;
            return !string.IsNullOrEmpty(value) && sources.TryGetValue(value, out pair);
        }

        public static void ReloadSources() { sources = null; resolved.Clear(); }

        public static string Key(string russian, string english)
        {
            // FNV-1a over UTF-16 units: deterministic on every Unity target, independent of process hash seeds.
            ulong hash = 14695981039346656037UL;
            string source = russian + "\0" + english;
            unchecked { foreach (char c in source) { hash ^= c; hash *= 1099511628211UL; } }
            return "text_" + hash.ToString("x16");
        }

        private static void OnLocaleChanged(Locale locale)
        {
            resolved.Clear();
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            if (LocalizationSettings.HasSettings) LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
            ready = false;
            sources = null;
            resolved.Clear();
            Changed = null;
        }
    }

    [Serializable]
    public sealed class SavedLocaleSelector : IStartupLocaleSelector
    {
        public Locale GetStartupLocale(ILocalesProvider availableLocales) =>
            availableLocales.GetLocale(L10n.PreferredLanguage == GameLanguage.Russian ? "ru" : "en");
    }
}
