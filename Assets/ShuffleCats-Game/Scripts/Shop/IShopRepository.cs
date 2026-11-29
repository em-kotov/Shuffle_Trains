

using System.Collections.Generic;

namespace ShuffleCats.Shopping
{
    public readonly struct ShopInventory
    {
        private readonly HashSet<string> Owned;
        private readonly string Equipped;

        public ShopInventory(HashSet<string> owned, string equipped)
        {
            Owned = owned;
            Equipped = equipped;
        }

        public bool IsOwned(string id) => Owned != null && Owned.Contains(id);

        public SlotStatus GetStatus(string id)
        {
            if (Owned != null && Equipped == id)
                return SlotStatus.Equipped;

            return IsOwned(id) ? SlotStatus.Owned : SlotStatus.Locked;
        }
    }

    public interface IShopRepository
    {
        ShopInventory ReadInventory();

        void MarkOwned(string id);

        string GetEquipped();

        void SetEquipped(string id);
    }
}
