using TMPro;
using UnityEngine;

namespace ShuffleCats.UI.UIHandlers
{
    public class WalletUI : UIPanel
    {
        [SerializeField] private TextMeshProUGUI _currentMoneyText;
        [SerializeField] private TextMeshProUGUI _levelBalanceText;

        public override bool BlocksGameplay => false;

        public void ShowAmount(int current)
        {
            _currentMoneyText.text = $"{current}";
        }

        public void ShowLevelBalance(int balance)
        {
            _levelBalanceText.text = $"+{balance}";
        }
    }
}
