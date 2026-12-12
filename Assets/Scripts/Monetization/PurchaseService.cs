using System;
using System.Collections.Generic;

namespace SnakeWords
{
    // Store callbacks are treated as proposals; ownership is only granted after validation and durable save.
    public sealed class PurchaseService : IDisposable
    {
        readonly SaveManager save;
        readonly IPurchaseProvider provider;
        readonly Action persist;
        bool initialized, disposed, processingFailed;
        PurchaseState state = PurchaseState.Unavailable;
        string message;

        public PurchaseState State => state;
        public bool IsReady => !disposed && provider.IsReady;
        public bool IsBusy => !disposed && (state == PurchaseState.Connecting || state == PurchaseState.Purchasing
            || state == PurchaseState.Restoring || IsEditorChoice || ProviderIsRefreshing);
        bool ProviderIsRefreshing
        {
            get
            {
                var refresh = provider as IPurchaseRefreshProvider;
                return refresh != null && refresh.IsRefreshing;
            }
        }
        public bool IsEditorTest => provider.IsEditorTest;
        public bool IsEditorChoice
        {
            get
            {
#if UNITY_EDITOR
                var simulation = provider as EditorSimulatedPurchaseProvider;
                return !disposed && simulation != null && simulation.HasPendingChoice;
#else
                return false;
#endif
            }
        }
        public string StatusMessage => message ?? provider.StatusMessage;
        public event Action Changed;

        public PurchaseService(SaveManager save, IPurchaseProvider provider, Action persist = null)
        {
            this.save = save ?? throw new ArgumentNullException(nameof(save));
            this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
            this.persist = persist ?? save.Save;
            if (save.Data.commerce == null) save.Data.commerce = new CommerceData();
            if (save.Data.commerce.ownedProductIds == null) save.Data.commerce.ownedProductIds = new List<string>();
            if (save.Data.commerce.processedTransactionIds == null) save.Data.commerce.processedTransactionIds = new List<string>();
            provider.Changed += OnProviderChanged;
            provider.Pending += OnPending;
            provider.Restored += OnRestored;
            provider.Finished += OnFinished;
        }

        public void Initialize()
        {
            if (disposed || initialized) return;
            initialized = true;
            state = provider.IsReady ? PurchaseState.Ready : PurchaseState.Connecting;
            try { provider.Initialize(); }
            catch (Exception) { SetState(PurchaseState.Failed, L10n.Tr("Не удалось подключиться к магазину. Попробуйте позже.", "Could not connect to the store. Please try again later.")); }
            if (!provider.IsReady && provider is UnavailablePurchaseProvider) state = PurchaseState.Unavailable;
            Changed?.Invoke();
        }

        public void Refresh()
        {
            if (disposed) return;
            if (!initialized) { Initialize(); return; }
            if (IsBusy) return;
            var refresh = provider as IPurchaseRefreshProvider;
            if (refresh == null) { Changed?.Invoke(); return; }
            PurchaseState previousState = state;
            string previousMessage = message;
            state = PurchaseState.Connecting;
            message = null;
            processingFailed = false;
            try
            {
                if (!refresh.TryRefresh())
                {
                    state = previousState;
                    message = previousMessage;
                }
            }
            catch (Exception) { SetState(PurchaseState.Failed, L10n.Tr("Не удалось обновить магазин. Попробуйте позже.", "Could not refresh the store. Please try again later.")); }
            Changed?.Invoke();
        }

        public bool IsOwned(string productId)
        {
            if (!PurchaseCatalog.IsKnown(productId)) return false;
            if (productId == PurchaseCatalog.RemoveAdsProductId) return save.Data.commerce.removeAds;
            return save.Data.commerce.ownedProductIds.Contains(productId);
        }

        public bool CanBuy(string productId) => PurchaseCatalog.IsKnown(productId) && IsReady && !IsBusy && !IsOwned(productId)
            && !string.IsNullOrWhiteSpace(provider.GetLocalizedPrice(productId));

        public string GetPriceLabel(string productId)
        {
            if (IsOwned(productId)) return L10n.Tr("Куплено", "Owned");
            if (!PurchaseCatalog.IsKnown(productId) || !IsReady) return L10n.Tr("Недоступно", "Unavailable");
            string price = provider.GetLocalizedPrice(productId);
            return string.IsNullOrWhiteSpace(price) ? L10n.Tr("Недоступно", "Unavailable") : price;
        }

        public bool Buy(string productId)
        {
            if (!CanBuy(productId)) return false;
            processingFailed = false;
            SetState(PurchaseState.Purchasing, IsEditorTest ? L10n.Tr("Тест покупки: выберите результат.", "Purchase test: choose an outcome.") : L10n.Tr("Ожидаем ответ Google Play…", "Waiting for Google Play…"));
            try
            {
                if (provider.Buy(productId)) return true;
            }
            catch (Exception) { }
            SetState(PurchaseState.Failed, L10n.Tr("Не удалось открыть покупку. Попробуйте позже.", "Could not open the purchase. Please try again later."));
            return false;
        }

        public bool RestorePurchases()
        {
            if (!IsReady || IsBusy) return false;
            processingFailed = false;
            SetState(PurchaseState.Restoring, L10n.Tr("Проверяем покупки…", "Checking purchases…"));
            try
            {
                if (provider.Restore()) return true;
            }
            catch (Exception) { }
            SetState(PurchaseState.Failed, L10n.Tr("Не удалось восстановить покупки. Попробуйте позже.", "Could not restore purchases. Please try again later."));
            return false;
        }

        public bool ResolveEditorTest(PurchaseTestOutcome outcome)
        {
#if UNITY_EDITOR
            var simulation = provider as EditorSimulatedPurchaseProvider;
            return !disposed && simulation != null && simulation.Resolve(outcome);
#else
            return false;
#endif
        }

        void OnPending(PurchaseTransaction transaction) => Process(transaction, true);
        void OnRestored(PurchaseTransaction transaction) => Process(transaction, false);

        void Process(PurchaseTransaction transaction, bool confirm)
        {
            if (disposed) return;
            if (transaction == null || !PurchaseCatalog.IsKnown(transaction.ProductId)
                || string.IsNullOrWhiteSpace(transaction.TransactionId) || string.IsNullOrWhiteSpace(transaction.Receipt))
            {
                processingFailed = true;
                SetState(PurchaseState.Failed, L10n.Tr("Не удалось проверить покупку. Она не была подтверждена.", "Could not verify the purchase. It was not confirmed."));
                return;
            }
            bool valid;
            try { valid = provider.Validate(transaction); }
            catch (Exception) { valid = false; }
            if (!valid)
            {
                processingFailed = true;
                SetState(PurchaseState.Failed, L10n.Tr("Не удалось проверить покупку. Она не была подтверждена.", "Could not verify the purchase. It was not confirmed."));
                return;
            }

            CommerceData commerce = save.Data.commerce;
            bool previousRemoveAds = commerce.removeAds;
            var previousOwned = new List<string>(commerce.ownedProductIds);
            var previousProcessed = new List<string>(commerce.processedTransactionIds);
            string ledgerId = transaction.ProductId + "|" + transaction.TransactionId;
            if (!commerce.ownedProductIds.Contains(transaction.ProductId)) commerce.ownedProductIds.Add(transaction.ProductId);
            if (transaction.ProductId == PurchaseCatalog.RemoveAdsProductId) commerce.removeAds = true;
            if (!commerce.processedTransactionIds.Contains(ledgerId)) commerce.processedTransactionIds.Add(ledgerId);
            try { persist(); }
            catch (Exception)
            {
                processingFailed = true;
                commerce.removeAds = previousRemoveAds;
                commerce.ownedProductIds = previousOwned;
                commerce.processedTransactionIds = previousProcessed;
                SetState(PurchaseState.Failed, L10n.Tr("Не удалось сохранить покупку. Магазин повторит её при следующем подключении.", "Could not save the purchase. The store will retry when it reconnects."));
                return;
            }

            SetState(PurchaseState.Completed, confirm ? L10n.Tr("Покупка сохранена. Спасибо!", "Purchase saved. Thank you!") : L10n.Tr("Покупка восстановлена.", "Purchase restored."));
            if (confirm)
            {
                try { provider.Confirm(transaction.TransactionId); }
                catch (Exception)
                {
                    SetState(PurchaseState.Completed, L10n.Tr("Покупка сохранена. Магазин повторит подтверждение при следующем подключении.", "Purchase saved. The store will retry confirmation when it reconnects."));
                }
            }
        }

        void OnProviderChanged()
        {
            if (disposed) return;
            if (state == PurchaseState.Connecting || state == PurchaseState.Unavailable || state == PurchaseState.Ready)
            {
                var refresh = provider as IPurchaseRefreshProvider;
                state = refresh != null && refresh.IsRefreshing ? PurchaseState.Connecting
                    : provider.IsReady ? PurchaseState.Ready : PurchaseState.Unavailable;
                message = null;
            }
            Changed?.Invoke();
        }

        void OnFinished(PurchaseResult result)
        {
            if (disposed || result == null) return;
            if (processingFailed && result.State == PurchaseState.Completed)
                SetState(PurchaseState.Failed, L10n.Tr("Не все покупки удалось сохранить или проверить. Попробуйте восстановление позже.", "Some purchases could not be saved or verified. Try restoring later."));
            else SetState(result.State, result.Message);
        }

        void SetState(PurchaseState next, string status)
        {
            state = next;
            message = status;
            Changed?.Invoke();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            provider.Changed -= OnProviderChanged;
            provider.Pending -= OnPending;
            provider.Restored -= OnRestored;
            provider.Finished -= OnFinished;
            provider.Dispose();
            Changed = null;
        }
    }
}
