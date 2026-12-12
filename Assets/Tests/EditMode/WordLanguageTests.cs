using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class WordLanguageTests
    {
        [Serializable] private sealed class WordJson { public List<WordData> entries; }

        [TestCase(GameLanguage.Russian, "words.json", "[А-ЯЁ]+")]
        [TestCase(GameLanguage.English, "words.en.json", "[A-Z]+")]
        public void CatalogOffersAtLeast350UniqueWordsAcrossTenCategories(GameLanguage language,
            string fileName, string alphabet)
        {
            WordJson source = JsonUtility.FromJson<WordJson>(File.ReadAllText(
                Path.Combine(Application.dataPath, "Data/Words", fileName)));
            Assert.That(source.entries.Count, Is.GreaterThanOrEqualTo(350));
            var words = new HashSet<string>(StringComparer.Ordinal);
            var categories = new HashSet<string>(StringComparer.Ordinal);
            foreach (WordData entry in source.entries)
            {
                Assert.That(entry.word.Length, Is.InRange(3, 8), entry.word);
                Assert.That(entry.word, Does.Match("^" + alphabet + "$"), entry.word);
                Assert.That(words.Add(entry.word), Is.True, "Duplicate: " + entry.word);
                Assert.That(entry.category, Is.Not.Null.And.Not.Empty);
                categories.Add(entry.category);
            }
            Assert.That(categories.Count, Is.GreaterThanOrEqualTo(10));
            IReadOnlyList<WordData> runtime = WordCatalog.Load(language);
            Assert.That(runtime.Count, Is.EqualTo(source.entries.Count));
            for (int i = 0; i < runtime.Count; i++)
            {
                Assert.That(runtime[i].word, Is.EqualTo(source.entries[i].word));
                Assert.That(runtime[i].category, Is.EqualTo(source.entries[i].category));
            }
        }

        [TestCase("cat", true)]
        [TestCase("MUSIC", true)]
        [TestCase("ice-cream", false)]
        [TestCase("CAFÉ", false)]
        [TestCase("ſun", false)] // Unicode long S must not normalize into ASCII.
        [TestCase("ıce", false)] // Dotless I is outside the English alphabet.
        [TestCase("CАT", false)] // The middle letter is Cyrillic.
        [TestCase("КОТ", false)]
        public void EnglishValidationAcceptsOnlyAsciiLetters(string value, bool valid)
        {
            Assert.That(WordData.IsValid(value, 3, 8, GameLanguage.English), Is.EqualTo(valid));
        }

        [Test]
        public void DefaultValidationRemainsRussianIncludingYo()
        {
            Assert.That(WordData.IsValid("ЁЖИК"), Is.True);
            Assert.That(WordData.IsValid("cat"), Is.False);
            Assert.That(WordData.IsValid("КOТ"), Is.False); // Latin O.
            Assert.That(WordData.IsRussianLetter('ё'), Is.True);
            Assert.That(WordData.IsEnglishLetter('z'), Is.True);
            Assert.That(WordData.IsLetter('Я', GameLanguage.English), Is.False);
        }

        [Test]
        public void EnglishDatabaseFiltersMixedAlphabetAndDeduplicatesNormalizedWords()
        {
            var database = ScriptableObject.CreateInstance<WordDatabase>();
            try
            {
                database.SetEntries(new[]
                {
                    new WordData(" cat ", "Animals"), new WordData("CAT", "Duplicate"),
                    new WordData("КОТ", "Wrong alphabet"), new WordData("CАT", "Mixed alphabet"),
                    new WordData("ſun", "Unicode lookalike"),
                    new WordData("MUSIC", null), new WordData("GO", "Too short")
                }, GameLanguage.English);
                Assert.That(database.Language, Is.EqualTo(GameLanguage.English));
                Assert.That(database.Entries.Count, Is.EqualTo(2));
                Assert.That(database.Entries[0].word, Is.EqualTo("CAT"));
                Assert.That(database.Entries[1].category, Is.EqualTo("Objects"));
                Assert.That(database.GetCandidates(4, 8).Count, Is.EqualTo(1));
            }
            finally { UnityEngine.Object.DestroyImmediate(database); }
        }

        [TestCase(GameLanguage.Russian, "КОТ", "Животные")]
        [TestCase(GameLanguage.English, "CAT", "Animals")]
        public void EmptyDatabaseUsesFallbackInItsOwnLanguage(GameLanguage language, string word,
            string category)
        {
            var database = ScriptableObject.CreateInstance<WordDatabase>();
            try
            {
                database.SetEntries(null, language);
                var manager = new WordManager(database, new System.Random(1));
                Assert.That(manager.SelectNext(), Is.EqualTo(word));
                Assert.That(manager.Category, Is.EqualTo(category));
                Assert.That(manager.Language, Is.EqualTo(language));
            }
            finally { UnityEngine.Object.DestroyImmediate(database); }
        }

        [Test]
        public void EnglishManagerSupportsShortCampaignWordsAndRejectsRussianWords()
        {
            var database = ScriptableObject.CreateInstance<WordDatabase>();
            try
            {
                database.SetEntries(new[] { new WordData("HELLO", "Greetings") }, GameLanguage.English);
                var manager = new WordManager(database, new System.Random(2));
                Assert.That(manager.SelectNext(), Is.EqualTo("HELLO"));
                Assert.That(manager.Category, Is.EqualTo("Greetings"));
                manager.SetWord("i");
                Assert.That(manager.EatLetter('i'), Is.EqualTo(LetterResult.WordCompleted));
                Assert.Throws<ArgumentException>(() => manager.SetWord("ДА"));
                Assert.Throws<ArgumentException>(() => manager.SetWord("ſun"));
            }
            finally { UnityEngine.Object.DestroyImmediate(database); }
        }

        [TestCase(GameLanguage.Russian)]
        [TestCase(GameLanguage.English)]
        public void ClassicWordsGrowOneLetterPerCompletionAndStayAtEight(GameLanguage language)
        {
            var database = WordCatalog.CreateDatabase(language);
            try
            {
                var mode = new GameModeManager();
                mode.Configure(GameMode.Classic, .32f, 6, new DateTime(2026, 10, 5));
                var words = new WordManager(database, new System.Random(918));
                int completed = 0;
                foreach (int expected in new[] { 3, 4, 5, 6, 7, 8, 8, 8 })
                {
                    string word = words.SelectNext(mode.MinimumWordLength, mode.MaximumWordLength);
                    Assert.That(word.Length, Is.EqualTo(expected), word);
                    mode.OnWordCompleted(++completed);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(database); }
        }

        [Test]
        public void MissingClassicTierKeepsTheLongestAvailableWordLengthBelowIt()
        {
            var database = ScriptableObject.CreateInstance<WordDatabase>();
            try
            {
                database.SetEntries(new[] { new WordData("CAT", "Animals"), new WordData("FOREST", "Nature") },
                    GameLanguage.English);
                var words = new WordManager(database, new System.Random(2));
                foreach (int length in new[] { 3, 4, 5, 6, 7, 8 })
                    Assert.That(words.SelectNext(length, length).Length, Is.EqualTo(length < 6 ? 3 : 6));
            }
            finally { UnityEngine.Object.DestroyImmediate(database); }
        }

        [TestCase(GameLanguage.Russian)]
        [TestCase(GameLanguage.English)]
        public void RuntimeCatalogBuildsDatabaseAndOffersDifficultyRanges(GameLanguage language)
        {
            WordDatabase database = WordCatalog.CreateDatabase(language);
            try
            {
                Assert.That(database.Language, Is.EqualTo(language));
                Assert.That(database.Entries.Count, Is.GreaterThanOrEqualTo(350));
                foreach (var range in new[] { new[] { 3, 4 }, new[] { 5, 6 }, new[] { 7, 8 } })
                {
                    Assert.That(database.GetCandidates(range[0], range[1]).Count,
                        Is.GreaterThanOrEqualTo(20), $"{language}: {range[0]}–{range[1]} letters");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(database); }
        }
    }
}
