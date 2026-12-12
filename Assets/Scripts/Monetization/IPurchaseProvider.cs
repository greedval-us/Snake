using System;

namespace SnakeWords
{
    public enum PurchaseState { Unavailable, Connecting, Ready, Purchasing, Restoring, Completed, Deferred, Cancelled, Failed }
    public enum PurchaseTestOutcome { Success, Cancelled, Deferred, Failed }

    public sealed class PurchaseTransaction
    {
        public string ProductId { get; }
        public string TransactionId { get; }
        public string Receipt { get; }
        public PurchaseTransaction(string productId, string transactionId, string receipt)
        {
            ProductId = productId;
            TransactionId = transactionId;
            Receipt = receipt;
        }
    }

    public sealed class PurchaseResult
    {
        public string ProductId { get; }
        public PurchaseState State { get; }
        public string Message { get; }
        public PurchaseResult(string productId, PurchaseState state, string message)
        {
            ProductId = productId;
            State = state;
            Message = message;
        }
    }

    public interface IPurchaseProvider : IDisposable
    {
        bool IsReady { get; }
        bool IsEditorTest { get; }
        string StatusMessage { get; }
        event Action Changed;
        event Action<PurchaseTransaction> Pending;
        event Action<PurchaseTransaction> Restored;
        event Action<PurchaseResult> Finished;
        void Initialize();
        string GetLocalizedPrice(string productId);
        bool Buy(string productId);
        bool Restore();
        bool Validate(PurchaseTransaction transaction);
        void Confirm(string transactionId);
    }

    // Reopening a shop can retry a failed connection/catalog without recreating the provider or duplicating subscriptions.
    public interface IPurchaseRefreshProvider
    {
        bool IsRefreshing { get; }
        bool TryRefresh();
    }

    public sealed class UnavailablePurchaseProvider : IPurchaseProvider
    {
        public bool IsReady => false;
        public bool IsEditorTest => false;
        public string StatusMessage { get; }
        public event Action Changed { add { } remove { } }
        public event Action<PurchaseTransaction> Pending { add { } remove { } }
        public event Action<PurchaseTransaction> Restored { add { } remove { } }
        public event Action<PurchaseResult> Finished { add { } remove { } }
        public UnavailablePurchaseProvider(string reason = null) { StatusMessage = reason ?? L10n.Tr("Покупки пока недоступны. Попробуйте позже.", "Purchases are unavailable. Please try again later."); }
        public void Initialize() { }
        public string GetLocalizedPrice(string productId) => "";
        public bool Buy(string productId) => false;
        public bool Restore() => false;
        public bool Validate(PurchaseTransaction transaction) => false;
        public void Confirm(string transactionId) { }
        public void Dispose() { }
    }
}
