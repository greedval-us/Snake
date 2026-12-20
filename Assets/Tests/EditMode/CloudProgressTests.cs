using System;
using NUnit.Framework;
using UnityEngine;
namespace SnakeWords.Tests
{
    public class CloudProgressTests
    {
        [Test] public void OfflineForkAndReplay()
        {
            string[] keys={"SnakeWords.Save.v1","SnakeWords.Save.v1.backup"};
            string[] old=Array.ConvertAll(keys,k=>PlayerPrefs.HasKey(k)?PlayerPrefs.GetString(k):null);
            try
            {
                foreach(var k in keys) PlayerPrefs.DeleteKey(k);
                var a=new SaveManager(); var b=new SaveManager();
                new ProgressionService(a); new ProgressionService(b);
                string x=Guid.NewGuid().ToString("N"),y=Guid.NewGuid().ToString("N");
                a.Data.wordsCompleted=10;
                a.Data.progression.levels.Add(new LevelProgressData{level=1,bestStars=3});
                a.Data.commerce.ownedProductIds.Add("local-secret");
                string first=a.MergeCloud("","",x);
                Assert.IsFalse(first.Contains("local-secret"));
                b.MergeCloud(first,"",y);
                b.Data.wordsCompleted+=2; a.Data.wordsCompleted+=4;
                b.Data.progression.levels[0].bestStars=2;
                b.Data.progression.levels.Add(new LevelProgressData{level=2,bestStars=1});
                string second=b.MergeCloud("","",y);
                string merged=a.MergeCloud(first,second,x);
                Assert.AreEqual(16,a.Data.wordsCompleted);
                Assert.AreEqual(merged,b.MergeCloud(merged,second,y));
                Assert.AreEqual(16,new SaveManager().Data.wordsCompleted);
                Assert.AreEqual(4,new ProgressionService(b).TotalStars);
                Assert.Throws<ArgumentException>(()=>a.MergeCloud(first,"{\"version\":99}",x));
                Assert.AreEqual(16,a.Data.wordsCompleted);
            }
            finally
            {
                for(int i=0;i<keys.Length;i++) if(old[i]==null) PlayerPrefs.DeleteKey(keys[i]); else PlayerPrefs.SetString(keys[i],old[i]);
                PlayerPrefs.Save();
            }
        }
    }
}
