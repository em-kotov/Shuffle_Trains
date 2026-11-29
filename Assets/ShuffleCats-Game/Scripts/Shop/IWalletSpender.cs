namespace ShuffleCats.Shopping
{
    public interface IWalletSpender
    {
        bool TrySpend(int amount);
    }
}
