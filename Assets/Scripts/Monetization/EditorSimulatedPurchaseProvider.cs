#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace SnakeWords
{
    // No real money or Android fake store. An explicit editor-only choice drives each result.
    public sealed class EditorSimulatedPurchaseProvider : IPurchaseProvider
    {
        readonly Dictionary<string, PurchaseTransaction> transactions = new Dictionary<string, PurchaseTransaction>();
        readonly HashSet<string> owned = new HashSet<string>();
        string pendingProduct;
        bool disposed;
        public bool HasPendingChoice => !disposed && pendingProduct != null;
        public bool IsReady => !disposed;
        public bool IsEditorTest => true;
        public string StatusMessage => L10n.Tr("Тест магазина в редакторе. Реальные деньги не списываются.", "Editor store test. No real money is charged.");
        public event Action Changed;
        public event Action<PurchaseTransaction> Pending;
        public event Action<PurchaseTransaction> Restored;
        public event Action<PurchaseResult> Finished;
        public void Initialize() { if (!disposed) Changed?.Invoke(); }
        public string GetLocalizedPrice(string id) => !disposed && PurchaseCatalog.IsKnown(id) ? L10n.Tr("Тест в редакторе", "Editor test") : "";

        public bool Buy(string id)
        {
            if (disposed || pendingProduct != null || !PurchaseCatalog.IsKnown(id)) return false;
            pendingProduct = id;
            Changed?.Invoke();
            return true;
        }

        public bool Resolve(PurchaseTestOutcome outcome)
        {
            if (disposed || pendingProduct == null || !Enum.IsDefined(typeof(PurchaseTestOutcome), outcome)) return false;
            string product = pendingProduct;
            if (outcome == PurchaseTestOutcome.Deferred)
            {
                Finished?.Invoke(new PurchaseResult(product, PurchaseState.Deferred, L10n.Tr("Тест: покупка ждёт одобрения. Награда ещё не выдана.", "Test: purchase awaiting approval. No reward granted yet.")));
                return true;
            }
            pendingProduct = null;
            if (outcome == PurchaseTestOutcome.Success)
            {
                string id = "editor-" + Guid.NewGuid().ToString("N");
                var transaction = new PurchaseTransaction(product, id, "editor-test:" + id);
                transactions[id] = transaction;
                Pending?.Invoke(transaction);
            }
            else
            {
                PurchaseState state = outcome == PurchaseTestOutcome.Cancelled ? PurchaseState.Cancelled : PurchaseState.Failed;
                Finished?.Invoke(new PurchaseResult(product, state, outcome == PurchaseTestOutcome.Cancelled ? L10n.Tr("Тест: покупка отменена.", "Test: purchase cancelled.") : L10n.Tr("Тест: магазин вернул ошибку.", "Test: the store returned an error.")));
            }
            Changed?.Invoke();
            return true;
        }

        public bool Validate(PurchaseTransaction transaction)
        {
            PurchaseTransaction expected;
            return !disposed && transaction != null && transactions.TryGetValue(transaction.TransactionId, out expected)
                && expected.ProductId == transaction.ProductId && expected.Receipt == transaction.Receipt;
        }

        public void Confirm(string id)
        {
            PurchaseTransaction transaction;
            if (disposed || !transactions.TryGetValue(id, out transaction)) return;
            owned.Add(transaction.ProductId);
            Finished?.Invoke(new PurchaseResult(transaction.ProductId, PurchaseState.Completed, L10n.Tr("Тест: покупка подтверждена.", "Test: purchase confirmed.")));
        }

        public bool Restore()
        {
            if (disposed || pendingProduct != null) return false;
            foreach (var pair in transactions)
                if (owned.Contains(pair.Value.ProductId)) Restored?.Invoke(pair.Value);
            Finished?.Invoke(new PurchaseResult("", PurchaseState.Completed, L10n.Tr("Тест: покупки проверены.", "Test: purchases checked.")));
            return true;
        }

        public void Dispose()
        {
            disposed = true;
            pendingProduct = null;
            transactions.Clear();
            owned.Clear();
            Changed = null;
            Pending = null;
            Restored = null;
            Finished = null;
        }
    }
}
#endif
