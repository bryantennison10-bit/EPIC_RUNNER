using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Watermelon
{
    public class UIUpgradesPanel : MonoBehaviour
    {
        [SerializeField] List<UpgradeType> upgrades;

        [SerializeField] RectTransform upgradeItemsParent;
        [SerializeField] GameObject upgradeItemPrefab;

        [Space]
        [SerializeField] UIUpgradeTutorial upgradeTutorial;

        private List<UIUpgradeItem> upgradeItems;

        public void Init()
        {
            upgradeItems = new List<UIUpgradeItem>();

            for (int i = 0; i < upgrades.Count; i++)
            {
                UpgradeType upgradeType = upgrades[i];

                UIUpgradeItem upgradeItem = Instantiate(upgradeItemPrefab).GetComponent<UIUpgradeItem>();

                upgradeItem.transform.SetParent(upgradeItemsParent);
                upgradeItem.transform.ResetLocal();

                upgradeItem.Init(upgradeType);

                upgradeItems.Add(upgradeItem);
            }

            // Initialize tutorial
            if (upgradeTutorial != null)
            {
                upgradeTutorial.Init();
            }
        }

        public void ShowPanel()
        {
            // Show tutorial if this is the first time
            if (upgradeTutorial != null && upgradeTutorial.ShouldShowTutorial() && upgradeItems.Count > 0)
            {
                // Delay tutorial slightly to let the panel animation complete
                Tween.DelayedCall(0.5f, () =>
                {
                    upgradeTutorial.ShowTutorial(upgradeItems[0]);
                });
            }
        }
    }
}
