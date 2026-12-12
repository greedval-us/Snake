using NUnit.Framework;
using TMPro;
using UnityEditor;

namespace SnakeWords.Tests
{
    public sealed class FontAtlasTests
    {
        [Test]
        public void SavedAtlasContainsRussianLettersAndAllControlGlyphs()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/WordSans SDF.asset");
            Assert.That(font, Is.Not.Null);
            Assert.That(font.atlasPopulationMode, Is.EqualTo(AtlasPopulationMode.Static));
            const string required = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzАБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789←↓↑→×•–—…‘’“”";
            foreach (char glyph in required)
                Assert.That(font.HasCharacter(glyph), Is.True, "Required UI glyph: " + glyph);
            Assert.That(font.atlasTextures.Length, Is.GreaterThan(0));
            Assert.That(font.atlasTextures[0].width, Is.EqualTo(2048));
        }
    }
}
