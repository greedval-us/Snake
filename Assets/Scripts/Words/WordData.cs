using System;

namespace SnakeWords
{
    public enum LetterResult { Correct, Wrong, WordCompleted }

    [Serializable]
    public sealed class WordData
    {
        public string word;
        public string category;

        public WordData() { }

        public WordData(string word, string category)
        {
            this.word = word;
            this.category = category;
        }

        public static bool IsRussianLetter(char letter)
        {
            letter = char.ToUpperInvariant(letter);
            return (letter >= 'А' && letter <= 'Я') || letter == 'Ё';
        }

        public static bool IsEnglishLetter(char letter)
        {
            return (letter >= 'A' && letter <= 'Z') || (letter >= 'a' && letter <= 'z');
        }

        public static bool IsLetter(char letter, GameLanguage language)
        {
            switch (language)
            {
                case GameLanguage.Russian: return IsRussianLetter(letter);
                case GameLanguage.English: return IsEnglishLetter(letter);
                case GameLanguage.Spanish: return IsEnglishLetter(letter) || "ÁÉÍÓÚÜÑ".IndexOf(char.ToUpperInvariant(letter))>=0;
                case GameLanguage.Portuguese: return IsEnglishLetter(letter) || "ÁÀÂÃÉÊÍÓÔÕÚÇÜ".IndexOf(char.ToUpperInvariant(letter))>=0;
                default: return false;
            }
        }

        public static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            return value.Trim().ToUpperInvariant();
        }

        public static bool IsValid(string value, int minLength = 3, int maxLength = 8,
            GameLanguage language = GameLanguage.Russian)
        {
            if (string.IsNullOrEmpty(value) || value.Length < minLength || value.Length > maxLength)
                return false;
            for (int i = 0; i < value.Length; i++)
                if (!IsLetter(value[i], language)) return false;
            return true;
        }
    }
}
