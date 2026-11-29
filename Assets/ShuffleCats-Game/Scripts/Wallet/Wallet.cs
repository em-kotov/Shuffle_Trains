using UnityEngine;
using ShuffleCats.Audio;
using ShuffleCats.GameManagers;
using ShuffleCats.UI.UIHandlers;

namespace ShuffleCats.Wallets
{
    public class Wallet : MonoBehaviour, ILevelWallet, IAudioConsumer
    {
        public IGameAudio GameAudio { private get; set; }

        private WalletUI _walletUI;
        private int _levelCarBonus;
        private int _levelWinBonus;
        private int _levelBalance;
        private int _defaultBalance = 0;

        public int Balance { get; private set; }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            Balance = PlayerPrefs.GetInt(SaveKeys.Money, _defaultBalance);
        }

        private void OnEnable() => LocalSave.Restored += OnSaveRestored;

        private void OnDisable() => LocalSave.Restored -= OnSaveRestored;

        private void OnSaveRestored()
        {
            Balance = PlayerPrefs.GetInt(SaveKeys.Money, _defaultBalance);
            ShowCurrent();
        }

        public bool TrySpend(int amount)
        {
            const int zeroAmount = 0;

            if (amount <= zeroAmount || Balance < amount)
            {
                return false;
            }

            Balance -= amount;
            SaveMoney();
            ShowCurrent();
            return true;
        }

        public void Initialize(int levelWinBonus, int levelCarBonus, WalletUI walletUI)
        {
            _levelCarBonus = levelCarBonus;
            _levelWinBonus = levelWinBonus;
            _walletUI = walletUI;

            Balance = PlayerPrefs.GetInt(SaveKeys.Money, _defaultBalance);
            _levelBalance = _defaultBalance;

            ShowCurrent();
            ShowLevelBalance();
        }

        public void ReceiveCarBonus()
        {
            AddToLevelBalance(_levelCarBonus);

            GameAudio?.PlayCoinBonus();
        }

        public void ReceiveWinBonus()
        {
            AddToLevelBalance(_levelWinBonus);
            AddToCurrent();
            ShowCurrent();
        }

        private void AddToLevelBalance(int amount)
        {
            _levelBalance += amount;
            ShowLevelBalance();
        }

        private void ShowLevelBalance()
        {
            if (_walletUI != null)
            {
                _walletUI.ShowLevelBalance(_levelBalance);
            }
        }

        private void ShowCurrent()
        {
            if (_walletUI != null)
            {
                _walletUI.ShowAmount(Balance);
            }
        }

        private void AddToCurrent()
        {
            if (_levelBalance > _defaultBalance)
            {
                Balance += _levelBalance;
                SaveMoney();
                _levelBalance = _defaultBalance;
            }
        }

        private void SaveMoney()
        {
            PlayerPrefs.SetInt(SaveKeys.Money, Balance);
            LocalSave.Save();
        }
    }
}
