using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public class CharacterCountGateBehavior : NumericalGateBehavior
    {
        public override void Init(AbstractLevelData data)
        {
            // Store initial value as integer
            base.Init(data);
            Value = Mathf.RoundToInt(Value);
        }

        public override string GetValueText()
        {
            // Return only integer values without decimals
            return BoosterHelper.GetSymbol(OperationType) + Mathf.RoundToInt(Value).ToString();
        }

        public override void GetHit(float damage, Vector3 hitPoint, float gunModifier)
        {
            if (!UpdateOnHit) return;
            
            // Round the step to make sure we always work with integers
            int intStep = Mathf.RoundToInt(Step * gunModifier);
            if (intStep == 0) intStep = 1; // Minimum step of 1
            
            UpdateValue(intStep);
        }

        protected override void UpdateText()
        {
            // Make sure value is always an integer
            Value = Mathf.RoundToInt(Value);
            base.UpdateText();
        }
    }
}
