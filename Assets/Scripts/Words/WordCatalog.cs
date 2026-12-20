using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeWords
{
    /// <summary>Bundled dictionaries used by the editor setup and runtime fallback.</summary>
    public static class WordCatalog
    {
        [Serializable]
        private sealed class WordJson { public List<WordData> entries; }

        public static IReadOnlyList<WordData> Load(GameLanguage language)
        {
            string resource = language == GameLanguage.Spanish ? "Words/words.es" :
                language == GameLanguage.Portuguese ? "Words/words.pt" :
                language == GameLanguage.English ? "Words/words.en" : "Words/words.ru";
            TextAsset asset = Resources.Load<TextAsset>(resource);
            if (asset == null)
                throw new InvalidOperationException("Bundled word dictionary was not found: " + resource);
            WordJson source = JsonUtility.FromJson<WordJson>(asset.text);
            if (source == null || source.entries == null)
                throw new InvalidOperationException("Bundled word dictionary is invalid: " + resource);
            return source.entries;
        }

        public static WordDatabase CreateDatabase(GameLanguage language)
        {
            var database = ScriptableObject.CreateInstance<WordDatabase>();
            database.name = language.ToString()+"Words";
            database.SetEntries(Load(language), language);
            return database;
        }
    }
}
