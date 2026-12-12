using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SnakeWords.Tests
{
    public sealed class PurchaseServiceTests
    {
        const string SaveKey = "SnakeWords.Save.v1";
        const string BackupKey = "SnakeWords.Save.v1.backup";
        bool hadSave, hadBackup;
        string oldSave, oldBackup;
        SaveManager save;
        TestProvider provider;
        PurchaseService service;

        [SetUp]
        public void SetUp()
        {
            hadSave = PlayerPrefs.HasKey(SaveKey);
            hadBackup = PlayerPrefs.HasKey(BackupKey);
            oldSave = PlayerPrefs.GetString(SaveKey);
            oldBackup = PlayerPrefs.GetString(BackupKey);
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.DeleteKey(BackupKey);
            save = new SaveManager();
            provider = new TestProvider();
            service = new PurchaseService(save, provider);
            service.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            service.Dispose();
            if (hadSave) PlayerPrefs.SetString(SaveKey, oldSave); else PlayerPrefs.DeleteKey(SaveKey);
            if (hadBackup) PlayerPrefs.SetString(BackupKey, oldBackup); else PlayerPrefs.DeleteKey(BackupKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void ValidatedPurchaseIsSavedBeforeConfirmation()
        {
            provider.BeforeConfirm = () => Assert.That(new SaveManager().Data.commerce.removeAds, Is.True);
            Assert.That(service.Buy(PurchaseCatalog.RemoveAdsProductId), Is.True);
            provider.Deliver(PurchaseCatalog.RemoveAdsProductId, "receipt-1", true);
            Assert.That(service.IsOwned(PurchaseCatalog.RemoveAdsProductId), Is.True);
            Assert.That(provider.Confirmations, Is.EqualTo(1));
        }

        [Test]
        public void DuplicatePendingOrderDoesNotDuplicateLedgerButIsConfirmedAgain()
        {
            provider.Deliver(PurchaseCatalog.NeonSkinProductId, "receipt-2", true);
            provider.Deliver(PurchaseCatalog.NeonSkinProductId, "receipt-2", true);
            Assert.That(save.Data.commerce.ownedProductIds, Has.Count.EqualTo(1));
            Assert.That(save.Data.commerce.processedTransactionIds, Has.Count.EqualTo(1));
            Assert.That(provider.Confirmations, Is.EqualTo(2));
        }

        [Test]
        public void InvalidReceiptNeverGrantsOrConfirms()
        {
            provider.Deliver(PurchaseCatalog.RemoveAdsProductId, "invalid", false);
            Assert.That(save.Data.commerce.removeAds, Is.False);
            Assert.That(save.Data.commerce.ownedProductIds, Is.Empty);
            Assert.That(provider.Confirmations, Is.Zero);
            Assert.That(service.State, Is.EqualTo(PurchaseState.Failed));
            provider.Report(PurchaseState.Completed);
            Assert.That(service.State, Is.EqualTo(PurchaseState.Failed), "Store restore completion must not hide a validation failure.");
        }

        [Test]
        public void UnknownProductOrEmptyTransactionCannotGrant()
        {
            provider.Deliver("unknown.product", "receipt-3", true);
            provider.Deliver(PurchaseCatalog.RemoveAdsProductId, "", true);
            Assert.That(save.Data.commerce.removeAds, Is.False);
            Assert.That(save.Data.commerce.ownedProductIds, Is.Empty);
            Assert.That(provider.Confirmations, Is.Zero);
            Assert.That(service.Buy("unknown.product"), Is.False);
        }

        [Test]
        public void SaveFailureRollsBackOwnershipAndKeepsPurchaseUnconfirmed()
        {
            service.Dispose();
            provider = new TestProvider();
            service = new PurchaseService(save, provider, () => { throw new InvalidOperationException("disk full"); });
            service.Initialize();
            provider.Deliver(PurchaseCatalog.RemoveAdsProductId, "receipt-4", true);
            Assert.That(save.Data.commerce.removeAds, Is.False);
            Assert.That(save.Data.commerce.ownedProductIds, Is.Empty);
            Assert.That(save.Data.commerce.processedTransactionIds, Is.Empty);
            Assert.That(provider.Confirmations, Is.Zero);
            Assert.That(service.State, Is.EqualTo(PurchaseState.Failed));
        }

        [Test]
        public void RestoredConfirmedPurchaseRebuildsOwnershipWithoutAcknowledgingAgain()
        {
            provider.RestoreDelivery(PurchaseCatalog.NeonSkinProductId, "old-receipt", true);
            var reloaded = new SaveManager();
            Assert.That(reloaded.Data.commerce.ownedProductIds, Contains.Item(PurchaseCatalog.NeonSkinProductId));
            Assert.That(provider.Confirmations, Is.Zero);
        }

        [TestCase(PurchaseState.Cancelled)]
        [TestCase(PurchaseState.Deferred)]
        [TestCase(PurchaseState.Failed)]
        public void NonSuccessfulStoreResultDoesNotGrant(PurchaseState state)
        {
            Assert.That(service.Buy(PurchaseCatalog.RemoveAdsProductId), Is.True);
            provider.Report(state);
            Assert.That(save.Data.commerce.removeAds, Is.False);
            Assert.That(save.Data.commerce.ownedProductIds, Is.Empty);
            Assert.That(provider.Confirmations, Is.Zero);
            Assert.That(service.State, Is.EqualTo(state));
        }

        [Test]
        public void MissingStorePriceDisablesPurchaseWithoutInventingPrice()
        {
            provider.Price = "";
            Assert.That(service.CanBuy(PurchaseCatalog.RemoveAdsProductId), Is.False);
            Assert.That(service.GetPriceLabel(PurchaseCatalog.RemoveAdsProductId), Is.EqualTo("Недоступно"));
            Assert.That(service.Buy(PurchaseCatalog.RemoveAdsProductId), Is.False);
        }

        [Test]
        public void StorePriceIsDisplayedExactlyAsLocalizedByProvider()
        {
            provider.Price = "3,49 €";
            Assert.That(service.GetPriceLabel(PurchaseCatalog.NeonSkinProductId), Is.EqualTo("3,49 €"));
            Assert.That(service.CanBuy(PurchaseCatalog.NeonSkinProductId), Is.True);
        }

        [Test]
        public void DisposeIgnoresLateCallbacksAndInitializationIsIdempotent()
        {
            service.Initialize();
            Assert.That(provider.Initializations, Is.EqualTo(1));
            service.Dispose();
            provider.Deliver(PurchaseCatalog.RemoveAdsProductId, "late", true);
            Assert.That(save.Data.commerce.removeAds, Is.False);
            Assert.That(provider.Confirmations, Is.Zero);
        }

        [Test]
        public void ConfirmFailureRetainsSavedOwnershipForStoreRedelivery()
        {
            provider.BeforeConfirm = () => { throw new InvalidOperationException("offline"); };
            provider.Deliver(PurchaseCatalog.RemoveAdsProductId, "receipt-5", true);
            Assert.That(new SaveManager().Data.commerce.removeAds, Is.True);
            Assert.That(service.IsOwned(PurchaseCatalog.RemoveAdsProductId), Is.True);
        }

        [Test]
        public void ReopeningShopRetriesFailedStoreAndAcceptsRecoveredPrices()
        {
            provider.Ready = false;
            provider.Report(PurchaseState.Unavailable);
            provider.OnRefresh = () => { provider.Ready = true; provider.NotifyChanged(); };
            service.Refresh();
            Assert.That(provider.Refreshes, Is.EqualTo(1));
            Assert.That(service.CanBuy(PurchaseCatalog.RemoveAdsProductId), Is.True);
            Assert.That(service.IsBusy, Is.False);
        }

        [Test]
        public void RepeatedReopenDoesNotStartAnotherAttemptWhileRecoveryIsInFlight()
        {
            provider.Ready = false;
            provider.Report(PurchaseState.Unavailable);
            service.Refresh();
            service.Refresh();
            Assert.That(provider.Refreshes, Is.EqualTo(1));
            Assert.That(service.IsBusy, Is.True);
        }

        [Test]
        public void ShopRefreshNeverRetriesWhilePurchaseIsInProgress()
        {
            Assert.That(service.Buy(PurchaseCatalog.RemoveAdsProductId), Is.True);
            service.Refresh();
            Assert.That(provider.Refreshes, Is.Zero);
            Assert.That(service.State, Is.EqualTo(PurchaseState.Purchasing));
        }

        [Test]
        public void OwnershipQueryKeepsBuyDisabledEvenBeforeProviderChangedNotification()
        {
            Assert.That(service.State, Is.EqualTo(PurchaseState.Ready));
            provider.BeginBackgroundQuery();
            Assert.That(service.IsBusy, Is.True);
            Assert.That(service.CanBuy(PurchaseCatalog.RemoveAdsProductId), Is.False);
            service.Refresh();
            Assert.That(provider.Refreshes, Is.Zero);
            provider.NotifyChanged();
            Assert.That(service.IsBusy, Is.False);
            Assert.That(service.CanBuy(PurchaseCatalog.RemoveAdsProductId), Is.True);
        }

        sealed class TestProvider : IPurchaseProvider, IPurchaseRefreshProvider
        {
            bool valid;
            public int Confirmations, Initializations, Refreshes;
            public Action BeforeConfirm;
            public Action OnRefresh;
            public bool Ready = true;
            public bool IsRefreshing { get; private set; }
            public string Price = "2,99 €";
            public bool IsReady => Ready;
            public bool IsEditorTest => false;
            public string StatusMessage => "Готово";
            public event Action Changed;
            public event Action<PurchaseTransaction> Pending;
            public event Action<PurchaseTransaction> Restored;
            public event Action<PurchaseResult> Finished;
            public void Initialize() { Initializations++; }
            public string GetLocalizedPrice(string id) => Price;
            public bool Buy(string id) => true;
            public bool Restore() => true;
            public bool TryRefresh() { Refreshes++; IsRefreshing = true; OnRefresh?.Invoke(); return true; }
            public void BeginBackgroundQuery() { IsRefreshing = true; }
            public void NotifyChanged() { IsRefreshing = false; Changed?.Invoke(); }
            public bool Validate(PurchaseTransaction transaction) => valid;
            public void Confirm(string id) { BeforeConfirm?.Invoke(); Confirmations++; }
            public void Dispose() { }
            public void Deliver(string product, string id, bool receiptValid)
            {
                valid = receiptValid;
                Pending?.Invoke(new PurchaseTransaction(product, id, "test-receipt"));
            }
            public void RestoreDelivery(string product, string id, bool receiptValid)
            {
                valid = receiptValid;
                Restored?.Invoke(new PurchaseTransaction(product, id, "test-receipt"));
            }
            public void Report(PurchaseState state) => Finished?.Invoke(new PurchaseResult(PurchaseCatalog.RemoveAdsProductId, state, "test"));
        }
    }
}
