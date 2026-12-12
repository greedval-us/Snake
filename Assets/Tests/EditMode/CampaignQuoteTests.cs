using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace SnakeWords.Tests
{
    public sealed class CampaignQuoteTests
    {
        [Test]
        public void EverySavedLevelIdResolvesToAUniqueAttributedQuote()
        {
            var quotes = new HashSet<string>(StringComparer.Ordinal);
            var authors = new HashSet<string>(StringComparer.Ordinal);
            Assert.That(CampaignCatalog.TotalLevels, Is.EqualTo(60));
            for (int id = 1; id <= CampaignCatalog.TotalLevels; id++)
            {
                var level = CampaignCatalog.Get(id, GameLanguage.Russian);
                Assert.That(level.Id, Is.EqualTo(id));
                Assert.That(quotes.Add(level.QuoteText), Is.True, "Repeated quote at level " + id);
                Assert.That(level.QuoteAuthor, Is.Not.Null.And.Not.Empty);
                Assert.That(level.QuoteSource, Is.Not.Null.And.Not.Empty);
                Assert.That(Uri.TryCreate(level.QuoteSourceUrl, UriKind.Absolute, out var source), Is.True);
                Assert.That(source.Scheme, Is.EqualTo("https"));
                authors.Add(level.QuoteAuthor);
            }
            Assert.That(authors.Count, Is.GreaterThanOrEqualTo(34));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampaignCatalog.Get(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampaignCatalog.Get(61));
        }

        [Test]
        public void GoalsContainEveryRussianWordInTheDisplayedQuoteInOrder()
        {
            for (int id = 1; id <= CampaignCatalog.TotalLevels; id++)
            {
                var level = CampaignCatalog.Get(id, GameLanguage.Russian);
                var expectedWords = Regex.Matches(level.QuoteText.ToUpperInvariant(), "[А-ЯЁ]+");
                Assert.That(level.RequiredWords, Is.EqualTo(expectedWords.Count), "Level " + id);
                Assert.That(level.QuoteWords.Count, Is.EqualTo(expectedWords.Count));
                int minimum = int.MaxValue;
                int maximum = 0;
                for (int word = 0; word < expectedWords.Count; word++)
                {
                    Assert.That(level.QuoteWords[word], Is.EqualTo(expectedWords[word].Value));
                    minimum = Math.Min(minimum, level.QuoteWords[word].Length);
                    maximum = Math.Max(maximum, level.QuoteWords[word].Length);
                }
                Assert.That(level.MinimumWordLength, Is.EqualTo(minimum));
                Assert.That(level.MaximumWordLength, Is.EqualTo(maximum));
            }
        }

        [Test]
        public void QuoteGoalsPreserveRepeatedWordsInsteadOfDeduplicatingThem()
        {
            var finale = CampaignCatalog.Get(30, GameLanguage.Russian);
            Assert.That(finale.QuoteAuthor, Is.EqualTo("Лев Толстой"));
            CollectionAssert.AreEqual(new[] { "И", "НЕТ", "ВЕЛИЧИЯ", "ТАМ", "ГДЕ", "НЕТ", "ПРОСТОТЫ", "ДОБРА", "И", "ПРАВДЫ" },
                finale.QuoteWords);
        }

        [Test]
        public void QuoteGoalsKeepYoAndOneLetterWordsWhileRemovingPunctuation()
        {
            CollectionAssert.AreEqual(new[] { "А", "СУДЬИ", "КТО" }, CampaignCatalog.Get(1, GameLanguage.Russian).QuoteWords);
            CollectionAssert.AreEqual(new[] { "ЧЕМУ", "СМЕЁТЕСЬ", "НАД", "СОБОЮ", "СМЕЁТЕСЬ" },
                CampaignCatalog.Get(20, GameLanguage.Russian).QuoteWords);
            CollectionAssert.AreEqual(new[] { "В", "ЧЕЛОВЕКЕ", "ДОЛЖНО", "БЫТЬ", "ВСЁ", "ПРЕКРАСНО" },
                CampaignCatalog.Get(21, GameLanguage.Russian).QuoteWords);
        }

        [Test]
        public void SharedQuoteWordsCannotBeChangedBetweenAttempts()
        {
            var words = CampaignCatalog.Get(1, GameLanguage.Russian).QuoteWords;
            var mutable = words as IList<string>;
            if (mutable != null)
            {
                Assert.That(mutable.IsReadOnly, Is.True);
                Assert.Throws<NotSupportedException>(() => mutable[0] = "ПОДМЕНА");
            }
            Assert.That(CampaignCatalog.Get(1, GameLanguage.Russian).QuoteWords[0], Is.EqualTo("А"));
        }

        [Test]
        public void EveryQuoteWordCanBeCollectedByTheExistingLetterGame()
        {
            var words = new WordManager(null, new Random(17));
            for (int id = 1; id <= CampaignCatalog.TotalLevels; id++)
            {
                var level = CampaignCatalog.Get(id, GameLanguage.Russian);
                foreach (string token in level.QuoteWords)
                {
                    words.SetWord(token);
                    for (int letter = 0; letter < token.Length; letter++)
                    {
                        Assert.That(words.NextLetter, Is.EqualTo(token[letter]));
                        Assert.That(words.EatLetter(token[letter]), Is.EqualTo(letter == token.Length - 1
                            ? LetterResult.WordCompleted : LetterResult.Correct));
                    }
                }
            }
        }

        [Test]
        public void CampaignUsesShortSessionsWithGradualSpeedAndObstacleChanges()
        {
            var previous = CampaignCatalog.Get(1, GameLanguage.Russian);
            Assert.That(previous.TickInterval, Is.EqualTo(.38f).Within(.00001f));
            Assert.That(previous.LetterCount, Is.EqualTo(3));
            for (int id = 1; id <= 30; id++)
            {
                var level = CampaignCatalog.Get(id, GameLanguage.Russian);
                Assert.That(level.RequiredWords, Is.InRange(3, 10), "Level " + id);
                int letters = 0;
                foreach (string word in level.QuoteWords) letters += word.Length;
                Assert.That(letters, Is.LessThanOrEqualTo(48), "Level " + id);
                if (id <= 5)
                {
                    Assert.That(letters, Is.LessThanOrEqualTo(25));
                    Assert.That(level.ObstacleCount, Is.InRange(3, 5));
                }
                Assert.That(previous.TickInterval - level.TickInterval, Is.InRange(-.00001f, .005f));
                Assert.That(level.LetterCount, Is.InRange(previous.LetterCount, Math.Min(6, previous.LetterCount + 1)));
                Assert.That(level.ObstacleCount, Is.InRange(previous.ObstacleCount, Math.Min(17, previous.ObstacleCount + 1)));
                previous = level;
            }
            Assert.That(previous.TickInterval, Is.EqualTo(.25f).Within(.00001f));
            Assert.That(previous.LetterCount, Is.EqualTo(6));
            Assert.That(previous.ObstacleCount, Is.EqualTo(17));
        }

        [Test]
        public void EnglishCampaignHasPairedIdsSourcesAndCollectibleAsciiGoals()
        {
            var quotes = new HashSet<string>(StringComparer.Ordinal);
            var authors = new HashSet<string>(StringComparer.Ordinal);
            var database = UnityEngine.ScriptableObject.CreateInstance<WordDatabase>();
            database.SetEntries(new[] { new WordData("TREE", "Nature") }, GameLanguage.English);
            try
            {
                var words = new WordManager(database, new Random(17));
                for (int id = 1; id <= CampaignCatalog.TotalLevels; id++)
                {
                    var english = CampaignCatalog.Get(id, GameLanguage.English);
                    var russian = CampaignCatalog.Get(id, GameLanguage.Russian);
                    Assert.That(english.Id, Is.EqualTo(russian.Id));
                    Assert.That(english.Language, Is.EqualTo(GameLanguage.English));
                    Assert.That(russian.Language, Is.EqualTo(GameLanguage.Russian));
                    Assert.That(english.QuoteSourceUrl, Is.EqualTo(russian.QuoteSourceUrl));
                    Assert.That(quotes.Add(english.QuoteText), Is.True, "Repeated English quote at " + id);
                    Assert.That(english.QuoteAuthor, Is.Not.Empty);
                    Assert.That(english.QuoteSource, Is.Not.Empty);
                    Assert.That(Regex.IsMatch(english.Title + english.QuoteSource + english.QuoteAuthor, "[А-Яа-яЁё]"), Is.False);
                    Assert.That(english.TickInterval, Is.EqualTo(russian.TickInterval));
                    Assert.That(english.ObstacleCount, Is.EqualTo(russian.ObstacleCount));
                    authors.Add(english.QuoteAuthor);
                    foreach (string token in english.QuoteWords)
                    {
                        Assert.That(Regex.IsMatch(token, "^[A-Z]+$"), Is.True, "Level " + id);
                        words.SetWord(token);
                        for (int letter = 0; letter < token.Length; letter++)
                        {
                            Assert.That(words.NextLetter, Is.EqualTo(token[letter]));
                            Assert.That(words.EatLetter(token[letter]), Is.EqualTo(letter == token.Length - 1
                                ? LetterResult.WordCompleted : LetterResult.Correct));
                        }
                    }
                }
                Assert.That(authors.Count, Is.GreaterThanOrEqualTo(34));
            }
            finally { UnityEngine.Object.DestroyImmediate(database); }
        }

        [Test]
        public void ContractionsStayOneCollectibleWordWithoutApostrophes()
        {
            CollectionAssert.AreEqual(new[] { "DONT", "LET", "COMPLEXITY", "STOP", "YOU" },
                CampaignCatalog.Get(48, GameLanguage.English).QuoteWords);
            CollectionAssert.AreEqual(new[] { "ITS", "ALL", "PART", "OF", "THE", "JOURNEY" },
                CampaignCatalog.Get(54, GameLanguage.English).QuoteWords);
        }

        [Test]
        public void NewChaptersRemainShortAndDoNotAcceleratePastTheOldFinale()
        {
            foreach (GameLanguage language in new[] { GameLanguage.Russian, GameLanguage.English })
            {
                var previous = CampaignCatalog.Get(30, language);
                var newAuthors = new HashSet<string>(StringComparer.Ordinal);
                for (int id = 31; id <= CampaignCatalog.TotalLevels; id++)
                {
                    var level = CampaignCatalog.Get(id, language);
                    Assert.That(level.TickInterval, Is.EqualTo(.25f).Within(.00001f));
                    Assert.That(level.LetterCount, Is.EqualTo(6));
                    Assert.That(level.ObstacleCount, Is.InRange(previous.ObstacleCount, Math.Min(24, previous.ObstacleCount + 1)));
                    Assert.That(level.RequiredWords, Is.InRange(3, 12), "Level " + id);
                    int letters = 0;
                    foreach (string word in level.QuoteWords) letters += word.Length;
                    Assert.That(letters, Is.LessThanOrEqualTo(58), "Level " + id);
                    newAuthors.Add(level.QuoteAuthor);
                    previous = level;
                }
                Assert.That(previous.ObstacleCount, Is.EqualTo(24));
                Assert.That(newAuthors.Count, Is.GreaterThanOrEqualTo(24));
            }
        }
    }
}
