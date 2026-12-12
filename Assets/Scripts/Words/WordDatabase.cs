using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    [CreateAssetMenu(fileName = "WordDatabase", menuName = "Snake Words/Word Database")]
    public sealed class WordDatabase : ScriptableObject
    {
        [SerializeField] private List<WordData> entries = new List<WordData>();
        [SerializeField] private GameLanguage language;
        public IReadOnlyList<WordData> Entries => entries;
        public GameLanguage Language => language;

        public void SetEntries(IEnumerable<WordData> values, GameLanguage language = GameLanguage.Russian)
        {
            this.language = language;
            var replacement = new List<WordData>();
            if (values == null)
            {
                entries = replacement;
                return;
            }
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (WordData entry in values)
            {
                if (entry == null) continue;
                string trimmed = entry.word?.Trim();
                if (!WordData.IsValid(trimmed, 3, 8, language)) continue;
                string normalized = WordData.Normalize(trimmed);
                if (!unique.Add(normalized)) continue;
                replacement.Add(new WordData(normalized,
                    string.IsNullOrWhiteSpace(entry.category)
                        ? (language == GameLanguage.English ? "Objects" : "Предметы") : entry.category.Trim()));
            }
            entries = replacement;
        }

        public List<WordData> GetCandidates(int minLength, int maxLength)
        {
            var candidates = new List<WordData>();
            for (int i = 0; i < entries.Count; i++)
            {
                WordData entry = entries[i];
                if (entry != null && WordData.IsValid(entry.word, minLength, maxLength, language))
                    candidates.Add(entry);
            }
            return candidates;
        }
    }
}
