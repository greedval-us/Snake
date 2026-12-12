using System;

namespace SnakeWords
{
    public sealed class CosmeticService : IDisposable
    {
        readonly SaveManager save;
        readonly ProgressionService progression;
        CosmeticDefinition current;
        int unlockedMask;
        bool disposed;

        public CosmeticDefinition Current => current;
        public event Action Changed;

        public CosmeticService(SaveManager saveManager, ProgressionService progressionService)
        {
            save = saveManager ?? throw new ArgumentNullException(nameof(saveManager));
            progression = progressionService ?? throw new ArgumentNullException(nameof(progressionService));
            if (save.Data.commerce == null) save.Data.commerce = new CommerceData();
            current = CosmeticCatalog.Get(save.Data.commerce.selectedCosmeticId);
            if (current == null || !IsUnlocked(current.Id))
            {
                current = CosmeticCatalog.Classic;
                save.Data.commerce.selectedCosmeticId = current.Id;
                save.Save();
            }
            unlockedMask = UnlockMask();
            progression.Changed += Refresh;
        }

        public bool IsUnlocked(string id)
        {
            CosmeticDefinition definition = CosmeticCatalog.Get(id);
            if (definition == null) return false;
            if (!definition.IsPremium) return progression.TotalStars >= definition.RequiredStars;
            return save.Data.commerce.ownedProductIds != null &&
                save.Data.commerce.ownedProductIds.Contains(definition.ProductId);
        }

        public bool Select(string id)
        {
            if (disposed || !IsUnlocked(id)) return false;
            if (current.Id == id) return true;
            current = CosmeticCatalog.Get(id);
            save.Data.commerce.selectedCosmeticId = current.Id;
            save.Save();
            Changed?.Invoke();
            return true;
        }

        // Called after a store entitlement refresh as well as progression changes.
        public void Refresh()
        {
            if (disposed) return;
            bool changed = false;
            if (!IsUnlocked(current.Id))
            {
                current = CosmeticCatalog.Classic;
                save.Data.commerce.selectedCosmeticId = current.Id;
                save.Save();
                changed = true;
            }
            int mask = UnlockMask();
            if (mask != unlockedMask) { unlockedMask = mask; changed = true; }
            if (changed) Changed?.Invoke();
        }

        int UnlockMask()
        {
            int mask = 0;
            for (int i = 0; i < CosmeticCatalog.All.Count; i++)
                if (IsUnlocked(CosmeticCatalog.All[i].Id)) mask |= 1 << i;
            return mask;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            progression.Changed -= Refresh;
        }
    }
}
