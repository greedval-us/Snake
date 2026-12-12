using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace SnakeWords.Editor
{
    /// <summary>Rebuilds complete RU/EN String Tables from literal L10n.Tr source pairs.</summary>
    public static class LocalizationSetup
    {
        private const string Root = "Assets/Localization";
        private static readonly Regex PairPattern = new Regex(
            @"L10n\.Tr\s*\(\s*(""(?:\\.|[^""\\])*"")\s*,\s*(""(?:\\.|[^""\\])*"")\s*\)",
            RegexOptions.Compiled);
        [Serializable] private sealed class Literal { public string value; }

        [MenuItem("Snake Words/Generate Russian and English Localization")]
        public static void Generate()
        {
            Directory.CreateDirectory(Root + "/Locales");
            Directory.CreateDirectory(Root + "/Tables");
            Directory.CreateDirectory("Assets/Resources");
            AssetDatabase.Refresh();
            var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (!settings)
            {
                var ids = AssetDatabase.FindAssets("t:LocalizationSettings", new[] { "Assets" });
                settings = ids.Length > 0 ? AssetDatabase.LoadAssetAtPath<LocalizationSettings>(AssetDatabase.GUIDToAssetPath(ids[0])) : null;
                if (!settings)
                {
                    settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                    AssetDatabase.CreateAsset(settings, Root + "/LocalizationSettings.asset");
                }
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }
            settings.GetStartupLocaleSelectors().Clear();
            settings.GetStartupLocaleSelectors().Add(new SavedLocaleSelector());
            var appInfo = LocalizationSettings.Metadata.GetMetadata<UnityEngine.Localization.Platform.Android.AppInfo>();
            if (appInfo == null)
            {
                appInfo = new UnityEngine.Localization.Platform.Android.AppInfo();
                LocalizationSettings.Metadata.AddMetadata(appInfo);
            }
            appInfo.DisplayName = new LocalizedString(L10n.TableName, L10n.Key("Змейка слов", "Word Snake"));
            var locales = new List<Locale>();
            foreach (string code in new[] { "ru", "en" })
            {
                var locale = LocalizationEditorSettings.GetLocales().FirstOrDefault(l => l.Identifier.Code == code);
                if (!locale)
                {
                    locale = Locale.CreateLocale(code);
                    AssetDatabase.CreateAsset(locale, Root + "/Locales/" + code + ".asset");
                    LocalizationEditorSettings.AddLocale(locale);
                }
                locales.Add(locale);
            }
            var collection = LocalizationEditorSettings.GetStringTableCollection(L10n.TableName)
                ?? LocalizationEditorSettings.CreateStringTableCollection(L10n.TableName, Root + "/Tables", locales);
            var pairs = ReadSourcePairs();
            var activeKeys = new HashSet<string>(pairs.Select(pair => L10n.Key(pair.russian, pair.english)), StringComparer.Ordinal);
            foreach (string oldKey in collection.SharedData.Entries.Select(entry => entry.Key).Where(key => !activeKeys.Contains(key)).ToArray())
                collection.RemoveEntry(oldKey);
            foreach (var locale in locales)
            {
                var table = collection.GetTable(locale.Identifier) as StringTable
                    ?? collection.AddNewTable(locale.Identifier) as StringTable;
                foreach (var pair in pairs)
                    table.AddEntry(L10n.Key(pair.russian, pair.english), locale.Identifier.Code == "ru" ? pair.russian : pair.english);
                LocalizationEditorSettings.SetPreloadTableFlag(table, true);
                EditorUtility.SetDirty(table);
            }
            File.WriteAllText("Assets/Resources/LocalizationSources.json", JsonUtility.ToJson(new L10n.SourceCatalog { entries = pairs }, true));
            EditorUtility.SetDirty(settings);
            var addressables = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
            addressables.BuildAddressablesWithPlayerBuild = UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            EditorUtility.SetDirty(addressables);
            EditorUtility.SetDirty(collection);
            EditorUtility.SetDirty(collection.SharedData);
            LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(typeof(LocalizationSetup), collection);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            L10n.ReloadSources();
            Debug.Log("SnakeWords localization: " + pairs.Length + " source pairs; " + Validate());
        }

        public static string Validate()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(L10n.TableName);
            if (!collection || collection.SharedData.Entries.Count == 0) throw new InvalidOperationException("No localization entries to validate.");
            int count = 0;
            foreach (var key in collection.SharedData.Entries)
                foreach (var table in collection.StringTables)
                {
                    count++;
                    if (string.IsNullOrWhiteSpace(table.GetEntry(key.Id)?.Value))
                        throw new InvalidOperationException("Missing translation: " + table.LocaleIdentifier.Code + " / " + key.Key);
                }
            return count + " localized values checked, no gaps";
        }

        public static L10n.SourcePair[] ReadSourcePairs()
        {
            var pairs = new SortedDictionary<string, L10n.SourcePair>(StringComparer.Ordinal);
            foreach (var file in Directory.GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories))
                foreach (Match match in PairPattern.Matches(File.ReadAllText(file)))
                {
                    string russian = JsonUtility.FromJson<Literal>("{\"value\":" + match.Groups[1].Value + "}").value;
                    string english = JsonUtility.FromJson<Literal>("{\"value\":" + match.Groups[2].Value + "}").value;
                    string key = L10n.Key(russian, english);
                    if (string.IsNullOrWhiteSpace(russian) || string.IsNullOrWhiteSpace(english))
                        throw new InvalidOperationException("Empty localization source pair in " + file);
                    if (pairs.TryGetValue(key, out var existing) && (existing.russian != russian || existing.english != english))
                        throw new InvalidOperationException("Localization key collision in " + file);
                    pairs[key] = new L10n.SourcePair { russian = russian, english = english };
                }
            if (pairs.Count == 0) throw new InvalidOperationException("No L10n.Tr source pairs found.");
            return pairs.Values.ToArray();
        }
    }
}
