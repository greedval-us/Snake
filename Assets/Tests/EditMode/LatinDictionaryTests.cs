using NUnit.Framework;
using UnityEngine;
namespace SnakeWords.Tests
{
    public class LatinDictionaryTests
    {
        [TestCase(GameLanguage.Spanish)]
        [TestCase(GameLanguage.Portuguese)]
        public void CheckLatinProgression(GameLanguage lang)
        {
            var db=WordCatalog.CreateDatabase(lang);
            try {
                Assert.AreEqual(WordCatalog.Load(lang).Count,db.Entries.Count);
                for(int n=3;n<=8;n++)Assert.IsNotEmpty(db.GetCandidates(n,n));
                var manager=new WordManager(db,new System.Random(50));
                for(int level=1;level<=60;level++){
                    var campaign=CampaignCatalog.Get(level,lang);
                    Assert.AreEqual(lang,campaign.Language);
                    Assert.IsNotEmpty(campaign.QuoteWords);
                    foreach(var word in campaign.QuoteWords){
                        manager.SetWord(word);
                        foreach(char ch in word) manager.EatLetter(ch);
                    }
                }
            } finally { Object.DestroyImmediate(db); }
        }
    }
}
