using UnityEngine;

namespace SnakeWords
{
    [CreateAssetMenu(menuName = "Snake Words/Purchases Config")]
    public sealed class PurchaseConfig : ScriptableObject
    {
        [SerializeField] bool productionEnablePurchases;
        [SerializeField] bool editorTestMode = true;
        [SerializeField, TextArea(3, 6)] string googlePlayPublicKey = "";

        public bool EditorTestMode => editorTestMode;
        public bool ProductionEnablePurchases => productionEnablePurchases;
        public string GooglePlayPublicKey => googlePlayPublicKey == null ? "" : googlePlayPublicKey.Trim();
        public bool IsConfigured => productionEnablePurchases && GooglePlayPublicKey.Length > 0;
    }
}
