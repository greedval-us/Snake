using System;

namespace SnakeWords
{
    public sealed class WordManager
    {
        private readonly WordDatabase database;
        private readonly System.Random rng;

        public string TargetWord { get; private set; } = string.Empty;
        public int CurrentIndex { get; private set; }
        public char NextLetter => CurrentIndex < TargetWord.Length ? TargetWord[CurrentIndex] : '\0';
        public string LastCompletedWord { get; private set; } = string.Empty;
        public string Category { get; private set; } = string.Empty;
        public GameLanguage Language => database != null ? database.Language : GameLanguage.Russian;

        public WordManager(WordDatabase database, System.Random rng)
        {
            this.database = database;
            this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
        }

        public string SelectNext(int minLength = 3, int maxLength = 8)
        {
            int candidates = CountCandidates(minLength, maxLength, true);
            bool excludeCurrent = candidates > 0;
            if (candidates == 0) candidates = CountCandidates(minLength, maxLength, false);
            if (candidates == 0)
            {
                // A custom dictionary may omit a tier. Keep using its highest available length up to this tier.
                if (minLength == maxLength && minLength > 3 && maxLength <= 8)
                    return SelectNext(minLength - 1, maxLength - 1);
                SetWord(Language == GameLanguage.English ? "CAT" : Language == GameLanguage.Russian ? "КОТ" : "SOL");
                Category = Language == GameLanguage.English ? "Animals" : Language == GameLanguage.Russian ? "Животные" : "Sol";
                return TargetWord;
            }

            int selected = rng.Next(candidates);
            for (int i = 0; i < database.Entries.Count; i++)
            {
                WordData entry = database.Entries[i];
                if (!IsCandidate(entry, minLength, maxLength, excludeCurrent)) continue;
                if (selected-- != 0) continue;
                SetWord(entry.word);
                Category = entry.category;
                break;
            }
            return TargetWord;
        }

        public void SetWord(string word)
        {
            string trimmed = word?.Trim();
            if (!WordData.IsValid(trimmed, 1, int.MaxValue, Language))
                throw new ArgumentException("A word must contain letters from the selected language only.", nameof(word));
            string normalized = WordData.Normalize(trimmed);
            TargetWord = normalized;
            CurrentIndex = 0;
            Category = string.Empty;
        }

        public LetterResult EatLetter(char letter, bool resetOnMistake = true)
        {
            if (TargetWord.Length == 0)
                throw new InvalidOperationException("Select a word before collecting letters.");
            if (CurrentIndex >= TargetWord.Length)
                throw new InvalidOperationException("Select the next word after completing this one.");
            if (char.ToUpperInvariant(letter) != TargetWord[CurrentIndex])
            {
                if (resetOnMistake) CurrentIndex = 0;
                return LetterResult.Wrong;
            }
            CurrentIndex++;
            if (CurrentIndex < TargetWord.Length) return LetterResult.Correct;
            LastCompletedWord = TargetWord;
            return LetterResult.WordCompleted;
        }

        private int CountCandidates(int minLength, int maxLength, bool excludeCurrent)
        {
            if (database == null) return 0;
            int count = 0;
            for (int i = 0; i < database.Entries.Count; i++)
                if (IsCandidate(database.Entries[i], minLength, maxLength, excludeCurrent)) count++;
            return count;
        }

        private bool IsCandidate(WordData entry, int minLength, int maxLength, bool excludeCurrent)
        {
            return entry != null && WordData.IsValid(entry.word, minLength, maxLength, Language)
                && (!excludeCurrent || !string.Equals(entry.word, TargetWord, StringComparison.Ordinal));
        }
    }
}
