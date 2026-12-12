using System.Collections.Generic;

namespace SnakeWords
{
    public sealed class PurchasePrice
    {
        public string ProductId { get; }
        public string LocalizedPrice { get; }
        public bool IsPurchasable { get; }
        public PurchasePrice(string productId, string localizedPrice, bool isPurchasable = true)
        {
            ProductId = productId;
            LocalizedPrice = localizedPrice;
            IsPurchasable = isPurchasable;
        }
    }

    public sealed class PurchaseProductAvailability
    {
        readonly Dictionary<string, string> prices = new Dictionary<string, string>();
        public bool HasPurchasableProducts => prices.Count > 0;
        public bool IsPartial => prices.Count > 0 && prices.Count < PurchaseCatalog.Products.Count;
        public string GetPrice(string id)
        {
            string price;
            return id != null && prices.TryGetValue(id, out price) ? price : "";
        }
        public void ReceiveProducts(IEnumerable<PurchasePrice> products)
        {
            if (products == null) return;
            foreach (PurchasePrice product in products)
            {
                if (product == null || !PurchaseCatalog.IsKnown(product.ProductId)) continue;
                if (product.IsPurchasable && !string.IsNullOrWhiteSpace(product.LocalizedPrice)) prices[product.ProductId] = product.LocalizedPrice;
                else prices.Remove(product.ProductId);
            }
        }
        public void ReceiveFailure(IEnumerable<string> failedIds)
        {
            if (failedIds == null) return;
            // IAP can emit a valid subset and then report only the missing SKUs as failed.
            foreach (string id in failedIds)
                if (id != null) prices.Remove(id);
        }
        public void Clear() => prices.Clear();
    }
}
