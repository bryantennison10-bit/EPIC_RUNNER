using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Watermelon
{
    public class UIGameSpeedButton : MonoBehaviour
    {
        [SerializeField] Button speedButton;
        [SerializeField] TMP_Text speedText;
        
        [Header("Speed Settings")]
        [SerializeField] float[] speedValues = { 1f, 2f, 4f, 5f };
        
        private int currentSpeedIndex = 0;
        
        public void Init()
        {
            if (speedButton != null)
            {
                speedButton.onClick.AddListener(OnSpeedButtonClicked);
            }
            
            UpdateSpeedDisplay();
            ApplySpeed();
        }
        
        private void OnSpeedButtonClicked()
        {
            // Cycle to next speed
            currentSpeedIndex = (currentSpeedIndex + 1) % speedValues.Length;
            
            UpdateSpeedDisplay();
            ApplySpeed();
            
            AudioController.PlaySound(AudioController.AudioClips.buttonSound);
        }
        
        private void UpdateSpeedDisplay()
        {
            if (speedText != null)
            {
                float currentSpeed = speedValues[currentSpeedIndex];
                speedText.text = currentSpeed + "x";
            }
        }
        
        private void ApplySpeed()
        {
            Time.timeScale = speedValues[currentSpeedIndex];
        }
        
        public void ResetSpeed()
        {
            currentSpeedIndex = 0;
            Time.timeScale = speedValues[0];
            UpdateSpeedDisplay();
        }
        
        private void OnDestroy()
        {
            // Reset speed when destroyed
            Time.timeScale = 1f;
        }
    }
}
