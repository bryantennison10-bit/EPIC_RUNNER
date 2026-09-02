using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Watermelon
{
    public class UIUpgradeTutorial : MonoBehaviour
    {
        [Header("Tutorial UI")]
        [SerializeField] GameObject tutorialOverlay;
        [SerializeField] GameObject tutorialHand;
        [SerializeField] TMP_Text tutorialText;
        [SerializeField] Image highlightImage;
        
        [Header("Settings")]
        [SerializeField] string tutorialMessage = "Tap to upgrade your stats!";
        [SerializeField] Color highlightColor = new Color(1f, 1f, 1f, 0.3f);
        [SerializeField] float handAnimationDuration = 1f;
        
        private const string TUTORIAL_SAVE_KEY = "upgrade_tutorial_completed";
        private SimpleBoolSave tutorialSave;
        private RectTransform handRect;
        private TweenCase handTweenCase;
        private bool isTutorialActive;

        public void Init()
        {
            tutorialSave = SaveController.GetSaveObject<SimpleBoolSave>(TUTORIAL_SAVE_KEY);
            
            if (tutorialHand != null)
            {
                handRect = tutorialHand.GetComponent<RectTransform>();
            }
            
            HideTutorial(immediately: true);
        }

        public bool ShouldShowTutorial()
        {
            return !tutorialSave.Value;
        }

        public void ShowTutorial(UIUpgradeItem firstUpgradeItem)
        {
            if (tutorialSave.Value || isTutorialActive)
                return;

            isTutorialActive = true;

            // Show overlay
            tutorialOverlay.SetActive(true);
            
            // Set tutorial text
            if (tutorialText != null)
            {
                tutorialText.text = tutorialMessage;
            }

            // Position highlight on the first upgrade button
            if (highlightImage != null && firstUpgradeItem != null)
            {
                RectTransform upgradeRect = firstUpgradeItem.GetComponent<RectTransform>();
                highlightImage.rectTransform.position = upgradeRect.position;
                highlightImage.rectTransform.sizeDelta = upgradeRect.sizeDelta;
                highlightImage.color = highlightColor;
                highlightImage.gameObject.SetActive(true);
            }

            // Position and animate hand
            if (handRect != null && firstUpgradeItem != null)
            {
                RectTransform upgradeRect = firstUpgradeItem.GetComponent<RectTransform>();
                tutorialHand.SetActive(true);
                
                Vector3 handTargetPos = upgradeRect.position;
                handRect.position = handTargetPos + Vector3.up * 50f;
                
                AnimateHand(handTargetPos);
            }

            // Add click listener to the upgrade button to complete tutorial
            if (firstUpgradeItem != null && firstUpgradeItem.UpgradeButton != null)
            {
                firstUpgradeItem.UpgradeButton.onClick.AddListener(OnUpgradeClicked);
            }
        }

        private void AnimateHand(Vector3 targetPosition)
        {
            if (handTweenCase != null && handTweenCase.IsActive)
            {
                handTweenCase.Kill();
            }

            // Animate hand tapping
            handTweenCase = handRect.DOMove(targetPosition, handAnimationDuration)
                .SetEasing(Ease.Type.SineInOut)
                .OnComplete(() =>
                {
                    // Scale down slightly to simulate tap
                    handRect.DOScale(0.85f, 0.15f).OnComplete(() =>
                    {
                        handRect.DOScale(1f, 0.15f).OnComplete(() =>
                        {
                            // Move back up and repeat
                            handRect.DOMove(targetPosition + Vector3.up * 50f, handAnimationDuration * 0.5f)
                                .SetEasing(Ease.Type.SineInOut)
                                .OnComplete(() =>
                                {
                                    AnimateHand(targetPosition);
                                });
                        });
                    });
                });
        }

        private void OnUpgradeClicked()
        {
            CompleteTutorial();
        }

        public void CompleteTutorial()
        {
            if (!isTutorialActive)
                return;

            tutorialSave.Value = true;
            SaveController.MarkAsSaveIsRequired();

            HideTutorial();
        }

        private void HideTutorial(bool immediately = false)
        {
            isTutorialActive = false;

            if (handTweenCase != null && handTweenCase.IsActive)
            {
                handTweenCase.Kill();
            }

            if (immediately)
            {
                tutorialOverlay.SetActive(false);
                if (tutorialHand != null) tutorialHand.SetActive(false);
                if (highlightImage != null) highlightImage.gameObject.SetActive(false);
            }
            else
            {
                // Fade out tutorial elements
                if (tutorialHand != null)
                {
                    tutorialHand.transform.DOScale(0f, 0.3f).OnComplete(() =>
                    {
                        tutorialHand.SetActive(false);
                        tutorialHand.transform.localScale = Vector3.one;
                    });
                }

                if (highlightImage != null)
                {
                    Color transparent = highlightColor;
                    transparent.a = 0f;
                    highlightImage.DOColor(transparent, 0.3f).OnComplete(() =>
                    {
                        highlightImage.gameObject.SetActive(false);
                    });
                }

                Tween.DelayedCall(0.3f, () =>
                {
                    tutorialOverlay.SetActive(false);
                });
            }
        }

        private void OnDestroy()
        {
            if (handTweenCase != null && handTweenCase.IsActive)
            {
                handTweenCase.Kill();
            }
        }
    }
}
