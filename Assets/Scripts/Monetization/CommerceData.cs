using System;
using System.Collections.Generic;

namespace SnakeWords
{
    [Serializable]
    public sealed class CommerceData
    {
        public bool removeAds;
        public List<string> ownedProductIds = new List<string>();
        public string selectedCosmeticId = "classic";
        public List<string> processedTransactionIds = new List<string>();
    }
}
