using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public class UIGame : UIPage
    {
        [SerializeField] RectTransform safeAreaRectTransform;
        [SerializeField] CurrencyUIPanelSimple coinsPanel;

        [Space]
        [SerializeField] InputHandler inputHandler;

        [Space]
        [SerializeField] UIGameSpeedButton gameSpeedButton;

        public InputHandler InputHandler => inputHandler;

        public override void Init()
        {
            coinsPanel.Init();

            if (gameSpeedButton != null)
            {
                gameSpeedButton.Init();
            }

            NotchSaveArea.RegisterRectTransform(safeAreaRectTransform);
        }

        public override void PlayHideAnimation()
        {
            coinsPanel.Disable();

            UILevelNumberText.Hide();

            // Reset game speed when leaving gameplay
            if (gameSpeedButton != null)
            {
                gameSpeedButton.ResetSpeed();
            }

            UIController.OnPageClosed(this);
        }

        public override void PlayShowAnimation()
        {
            coinsPanel.Activate();

            UILevelNumberText.Show();

            UIController.OnPageOpened(this);
        }
    }
}
