using ShuffleCats.Shopping;
using ShuffleCats.UI.UIHandlers;

namespace ShuffleCats.Wallets
{
    public interface ILevelWallet : IWalletSpender
    {
        void Initialize(int levelWinBonus, int levelCarBonus, WalletUI walletUI);

        void ReceiveCarBonus();

        void ReceiveWinBonus();
    }
}
