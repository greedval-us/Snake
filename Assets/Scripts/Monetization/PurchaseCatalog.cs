using System;
using System.Collections.Generic;

namespace SnakeWords
{
    public sealed class PurchaseProduct
    {
        public string Id { get; }
        readonly Func<string> title;
        readonly Func<string> description;
        public string Title => title();
        public string Description => description();

        public PurchaseProduct(string id, string title, string description)
            : this(id, () => title, () => description) { }

        public PurchaseProduct(string id, Func<string> title, Func<string> description)
        {
            Id = id;
            this.title = title;
            this.description = description;
        }
    }

    public static class PurchaseCatalog
    {
        public const string RemoveAdsProductId = "com.alexgreed.snakewords.remove_ads";
        public const string NeonSkinProductId = "com.alexgreed.snakewords.skin_neon";
        static readonly IReadOnlyList<PurchaseProduct> products = Array.AsReadOnly(new[]
        {
            new PurchaseProduct(RemoveAdsProductId, () => L10n.Tr("Без рекламы", "Remove ads"), () => L10n.Tr("Убирает обязательную рекламу навсегда. Видео за награду остаются добровольными.", "Removes mandatory ads permanently. Rewarded videos remain optional.")),
            new PurchaseProduct(NeonSkinProductId, () => L10n.Tr("Неон", "Neon"), () => L10n.Tr("Неоновая змейка и ночное поле. Оформление без преимуществ в игре.", "A neon snake and a night board. Cosmetic only, with no gameplay advantage."))
        });

        public static IReadOnlyList<PurchaseProduct> Products => products;
        public static bool IsKnown(string id) => Find(id) != null;
        public static PurchaseProduct Find(string id)
        {
            for (int i = 0; i < products.Count; i++)
                if (string.Equals(products[i].Id, id, StringComparison.Ordinal)) return products[i];
            return null;
        }
    }
}
