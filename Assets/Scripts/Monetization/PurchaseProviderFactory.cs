namespace SnakeWords
{
    public static class PurchaseProviderFactory
    {
        public static IPurchaseProvider Create(PurchaseConfig config = null)
        {
#if UNITY_EDITOR
            if (config == null || config.EditorTestMode) return new EditorSimulatedPurchaseProvider();
            return new UnavailablePurchaseProvider(L10n.Tr("Тест магазина в редакторе выключен.", "Editor store test is disabled."));
#else
            return new UnavailablePurchaseProvider();
#endif
        }
    }
}
