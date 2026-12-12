using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace SnakeWords.Tests
{
    public sealed class LocalizationDataTests
    {
        [Test]
        public void EverySourcePairHasMatchingRussianAndEnglishStringTableEntries()
        {
            var sourceAsset = Resources.Load<TextAsset>("LocalizationSources");
            Assert.That(sourceAsset, Is.Not.Null);
            var sources = JsonUtility.FromJson<L10n.SourceCatalog>(sourceAsset.text);
            Assert.That(sources.entries.Length, Is.GreaterThan(150));
            var tables = new Dictionary<string, StringTable>();
            foreach (string guid in AssetDatabase.FindAssets("t:StringTable", new[] { "Assets/Localization/Tables" }))
            {
                var table = AssetDatabase.LoadAssetAtPath<StringTable>(AssetDatabase.GUIDToAssetPath(guid));
                if (table && table.TableCollectionName == L10n.TableName) tables[table.LocaleIdentifier.Code] = table;
            }
            Assert.That(tables.Keys, Is.EquivalentTo(new[] { "ru", "en" }));
            var keys = new HashSet<string>();
            foreach (var pair in sources.entries)
            {
                string key = L10n.Key(pair.russian, pair.english);
                Assert.That(keys.Add(key), Is.True, "Duplicate/colliding key for " + pair.russian);
                Assert.That(pair.russian, Is.Not.Null.And.Not.Empty);
                Assert.That(pair.english, Is.Not.Null.And.Not.Empty);
                Assert.That(tables["ru"].GetEntry(key)?.Value, Is.EqualTo(pair.russian), key);
                Assert.That(tables["en"].GetEntry(key)?.Value, Is.EqualTo(pair.english), key);
            }
        }

        [TestCase("ru", "ru")]
        [TestCase("en", "en")]
        public void SavedLocaleSelectorUsesThePersistentPreference(string preference, string expectedCode)
        {
            bool hadPreference = PlayerPrefs.HasKey(L10n.PreferenceKey);
            string previous = PlayerPrefs.GetString(L10n.PreferenceKey);
            var provider = new TestLocales();
            var russian = Locale.CreateLocale("ru");
            var english = Locale.CreateLocale("en");
            provider.AddLocale(russian); provider.AddLocale(english);
            try
            {
                PlayerPrefs.SetString(L10n.PreferenceKey, preference);
                Assert.That(new SavedLocaleSelector().GetStartupLocale(provider).Identifier.Code, Is.EqualTo(expectedCode));
            }
            finally
            {
                if (hadPreference) PlayerPrefs.SetString(L10n.PreferenceKey, previous); else PlayerPrefs.DeleteKey(L10n.PreferenceKey);
                Object.DestroyImmediate(russian); Object.DestroyImmediate(english);
            }
        }

        [Test]
        public void SourcePairKeysAreStableAndIncludeBothLanguages()
        {
            Assert.That(L10n.Key("Привет", "Hello"), Is.EqualTo("text_dc80b3d328945aef"), "Existing table entry IDs must survive rebuilds.");
            Assert.That(L10n.Key("Привет", "Hello"), Is.Not.EqualTo(L10n.Key("Привет", "Hi")));
            Assert.That(L10n.Key("Ё", "E"), Is.Not.EqualTo(L10n.Key("Е", "E")));
        }

        private sealed class TestLocales : ILocalesProvider
        {
            public List<Locale> Locales { get; } = new List<Locale>();
            public Locale GetLocale(LocaleIdentifier id) => Locales.Find(locale => locale.Identifier == id);
            public void AddLocale(Locale locale) { Locales.Add(locale); }
            public bool RemoveLocale(Locale locale) => Locales.Remove(locale);
        }
    }
}
