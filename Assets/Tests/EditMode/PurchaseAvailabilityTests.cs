using NUnit.Framework;

namespace SnakeWords.Tests
{
    public sealed class PurchaseAvailabilityTests
    {
        [Test]
        public void ValidSubsetRemainsPurchasableAfterMissingSkuFailureCallback()
        {
            var catalog = new PurchaseProductAvailability();
            catalog.ReceiveProducts(new[] { new PurchasePrice(PurchaseCatalog.RemoveAdsProductId, "2,99 €") });
            catalog.ReceiveFailure(new[] { PurchaseCatalog.NeonSkinProductId });
            Assert.That(catalog.HasPurchasableProducts, Is.True);
            Assert.That(catalog.GetPrice(PurchaseCatalog.RemoveAdsProductId), Is.EqualTo("2,99 €"));
            Assert.That(catalog.GetPrice(PurchaseCatalog.NeonSkinProductId), Is.Empty);
            Assert.That(catalog.IsPartial, Is.True);
        }

        [Test]
        public void PartialFailureInvalidatesOnlyTheAffectedSku()
        {
            var catalog = new PurchaseProductAvailability();
            catalog.ReceiveProducts(new[]
            {
                new PurchasePrice(PurchaseCatalog.RemoveAdsProductId, "$2.99"),
                new PurchasePrice(PurchaseCatalog.NeonSkinProductId, "$1.99")
            });
            Assert.That(catalog.IsPartial, Is.False);
            catalog.ReceiveFailure(new[] { PurchaseCatalog.NeonSkinProductId });
            Assert.That(catalog.HasPurchasableProducts, Is.True);
            Assert.That(catalog.GetPrice(PurchaseCatalog.RemoveAdsProductId), Is.EqualTo("$2.99"));
            Assert.That(catalog.GetPrice(PurchaseCatalog.NeonSkinProductId), Is.Empty);
        }

        [Test]
        public void UnknownUnpricedOrUnavailableProductsDoNotMakeStoreReady()
        {
            var catalog = new PurchaseProductAvailability();
            catalog.ReceiveProducts(new[]
            {
                new PurchasePrice("unknown.product", "$1.00"),
                new PurchasePrice(PurchaseCatalog.RemoveAdsProductId, ""),
                new PurchasePrice(PurchaseCatalog.NeonSkinProductId, "$1.99", false)
            });
            catalog.ReceiveFailure(null);
            Assert.That(catalog.HasPurchasableProducts, Is.False);
            Assert.That(catalog.GetPrice("unknown.product"), Is.Empty);
        }

        [Test]
        public void AccountResetDropsPricesAndFreshCatalogCanRecover()
        {
            var catalog = new PurchaseProductAvailability();
            catalog.ReceiveProducts(new[] { new PurchasePrice(PurchaseCatalog.RemoveAdsProductId, "$2.99") });
            catalog.Clear();
            Assert.That(catalog.HasPurchasableProducts, Is.False);
            Assert.That(catalog.GetPrice(PurchaseCatalog.RemoveAdsProductId), Is.Empty);
            catalog.ReceiveProducts(new[] { new PurchasePrice(PurchaseCatalog.NeonSkinProductId, "1,99 €") });
            Assert.That(catalog.HasPurchasableProducts, Is.True);
            Assert.That(catalog.GetPrice(PurchaseCatalog.RemoveAdsProductId), Is.Empty);
            Assert.That(catalog.GetPrice(PurchaseCatalog.NeonSkinProductId), Is.EqualTo("1,99 €"));
        }
    }
}
