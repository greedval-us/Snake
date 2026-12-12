using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class CosmeticStyleTests
    {
        [Test]
        public void EightStylesKeepExistingEntitlementsAndHaveDistinctMaterialsAndEffects()
        {
            Assert.That(CosmeticCatalog.All.Count, Is.EqualTo(8));
            Assert.That(CosmeticCatalog.Get("classic").RequiredStars, Is.Zero);
            Assert.That(CosmeticCatalog.Get("mint").RequiredStars, Is.EqualTo(10));
            Assert.That(CosmeticCatalog.Get("sunset").RequiredStars, Is.EqualTo(30));
            Assert.That(CosmeticCatalog.Get("neon").ProductId, Is.EqualTo(PurchaseCatalog.NeonSkinProductId));
            var effects = new HashSet<CosmeticEffectStyle>();
            var shapes = new HashSet<Vector4>();
            int premiumCount = 0;
            foreach (CosmeticDefinition definition in CosmeticCatalog.All)
            {
                Assert.That(effects.Add(definition.EffectStyle), Is.True, definition.Id);
                Assert.That(shapes.Add(new Vector4(definition.BodyDiameter, definition.CornerRadius,
                    definition.TailLength, definition.TailTipOffset)), Is.True, definition.Id);
                Assert.That(definition.BodyDiameter, Is.InRange(0.4f, 0.75f), definition.Id);
                Assert.That(definition.CornerRadius, Is.InRange(0.05f, 0.49f), definition.Id);
                Assert.That(definition.TailLength, Is.GreaterThan(definition.TailTipOffset), definition.Id);
                Assert.That(definition.HeadSize, Is.GreaterThan(0), definition.Id);
                Assert.That(definition.Description, Is.Not.Empty, definition.Id);
                if (definition.IsPremium) premiumCount++;
            }
            Assert.That(premiumCount, Is.EqualTo(1));
        }

        [TestCase("origami", 18)]
        [TestCase("robot", 40)]
        [TestCase("crystal", 55)]
        [TestCase("cosmic", 75)]
        public void NewOriginalStylesAreEarnedByBestCampaignStars(string id, int stars)
        {
            CosmeticDefinition definition = CosmeticCatalog.Get(id);
            Assert.That(definition, Is.Not.Null);
            Assert.That(definition.IsPremium, Is.False);
            Assert.That(definition.RequiredStars, Is.EqualTo(stars));
        }

        [Test]
        public void OriginalArtHasAllSixSlicesAndValidConnectionsForEveryStyle()
        {
            var atlases = new HashSet<Texture2D>();
            foreach (CosmeticDefinition definition in CosmeticCatalog.All)
            {
                CosmeticArt art = CosmeticArt.Load(definition.Id);
                Assert.That(art, Is.Not.Null, definition.Id + " art was not imported");
                Assert.That(art.Atlas, Is.Not.Null, definition.Id);
                Assert.That(atlases.Add(art.Atlas), Is.True, definition.Id + " must have original art, not reuse a recoloured atlas");
                var sprites = new[] { art.Head, art.Body, art.Preview, art.Floor, art.Obstacle, art.Particle };
                foreach (Sprite sprite in sprites)
                {
                    Assert.That(sprite, Is.Not.Null, definition.Id);
                    Assert.That(sprite.texture, Is.SameAs(art.Atlas), definition.Id);
                    Assert.That(sprite.rect.width, Is.GreaterThan(0), definition.Id);
                    Assert.That(sprite.rect.height, Is.GreaterThan(0), definition.Id);
                }
                Rect uv = art.BodyTextureRect;
                Assert.That(uv.xMin, Is.InRange(0f, 1f), definition.Id);
                Assert.That(uv.yMin, Is.InRange(0f, 1f), definition.Id);
                Assert.That(uv.xMax, Is.InRange(0f, 1f), definition.Id);
                Assert.That(uv.yMax, Is.InRange(0f, 1f), definition.Id);
                Assert.That(uv.width, Is.GreaterThan(0), definition.Id);
                Assert.That(uv.height, Is.GreaterThan(0), definition.Id);
                Assert.That(art.HeadScale.x, Is.GreaterThan(0), definition.Id);
                Assert.That(art.HeadScale.y, Is.GreaterThan(0), definition.Id);
                Assert.That(float.IsNaN(art.HeadNeck.x) || float.IsNaN(art.HeadNeck.y), Is.False, definition.Id);
                Assert.That(uv.xMin * art.Atlas.width, Is.GreaterThan(art.Body.rect.xMin), definition.Id);
                Assert.That(uv.xMax * art.Atlas.width, Is.LessThan(art.Body.rect.xMax), definition.Id);
            }
        }
    }
}
