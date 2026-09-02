using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Watermelon
{
    public class NumericalGateBehavior : GateBehavior
    {
        [Header("Text")]
        [SerializeField] protected TMP_Text valueText;

        [Header("Images")]
        [SerializeField] Image backImage;
        [SerializeField] Image titleBackImage;

        [Header("Visuals")]
        [SerializeField] protected GameObject positiveVisuals;
        [SerializeField] protected GameObject negativeVisuals;

        [Header("Colors")]
        [SerializeField] Color positiveBackColor;
        [SerializeField] Color negativeBackColor;
        [SerializeField] Color positiveTitleColor;
        [SerializeField] Color negativeTitleColor;

        public OperationType OperationType { get; protected set; }
        public float Value { get; protected set; }

        public bool UpdateOnHit { get; private set; }
        public float Step { get; private set; }

        public bool IsPositive => OperationType == OperationType.Plus || OperationType == OperationType.Multiply;

        public override void Init(AbstractLevelData data)
        {
            base.Init(data);

            //StatType = gateData.StatType;
            OperationType = Data.OperationType;
            Value = Data.NumericalValue;

            UpdateOnHit = Data.UpdateOnHit;
            Step = Data.Step;

            UpdateVisuals();
            UpdateText();
            UpdateValue(0);
        }

        protected override void PlayParticle()
        {
            if (IsPositive)
            {
                base.PlayParticle();
            }
        }

        protected override void Apply(PlayerBehavior player)
        {
            // Special handling for CharacterCount gates to prevent players getting stuck
            if (Data.GateType == GateType.CharacterCount)
            {
                CanBePickedUp = false;
                gameObject.SetActive(false);

                int value = Mathf.RoundToInt(Value);

                // Check OperationType to determine add or remove
                if (OperationType == OperationType.Plus || OperationType == OperationType.Multiply)
                {
                    player.AddCharacters(value);
                }
                else if (OperationType == OperationType.Minus || OperationType == OperationType.Divide)
                {
                    player.RemoveCharacters(value);
                }

                PlayGateSound(true);
                return;
            }

            base.Apply(player);

            StatModifier modifier = new StatModifier(OperationType, Value);

            switch (Data.GateType)
            {
                case GateType.FireRate:
                    player.RegisterFireRateModifier(modifier);
                    break;

                case GateType.Money:
                    CurrencyController.Add(CurrencyType.Money, Mathf.RoundToInt(Value));
                    break;

                case GateType.Range:
                    player.RegisterRangeModifier(modifier);
                    break;

                case GateType.Damage:
                    player.RegisterDamageModifier(modifier);
                    break;

                case GateType.Health:
                    player.AddHealth(modifier);
                    break;

                case GateType.power:
                    // Add duplicate players if positive gate, kill if negative gate
                    int powerValue = Mathf.Abs((int)Value);
                    
                    if (OperationType == OperationType.Plus || OperationType == OperationType.Multiply)
                    {
                        // PLUS gate: Add characters
                        player.AddCharacters(powerValue);
                    }
                    else if (OperationType == OperationType.Minus || OperationType == OperationType.Divide)
                    {
                        // MINUS gate: Kill characters
                        for (int i = 0; i < powerValue; i++)
                        {
                            CharacterBehavior character = player.GetFirstCharacter();
                            if (character != null)
                                character.Die();
                        }
                    }
                    break;

              /*  case GateType.CharacterCount:
                    {
                        int value = Mathf.RoundToInt(Value);

                        // Check OperationType to determine add or remove
                        if (OperationType == OperationType.Plus || OperationType == OperationType.Multiply)
                        {
                            // PLUS: Add characters
                            player.AddCharacters(value);
                        }
                        else if (OperationType == OperationType.Minus || OperationType == OperationType.Divide)
                        {
                            // MINUS: Remove characters
                            player.RemoveCharacters(value);
                        }

                        break;
                    }*/
            }

            PlayGateSound(Data.GateType == GateType.GiveWeapon || Data.GateType == GateType.GiveCharacter || Value >= 0);
        }


        protected void UpdateVisuals()
        {
            positiveVisuals.SetActive(IsPositive);
            negativeVisuals.SetActive(!IsPositive);

            backImage.color = IsPositive ? positiveBackColor : negativeBackColor;
            if (titleBackImage != null) titleBackImage.color = IsPositive ? positiveTitleColor : negativeTitleColor;
        }

        public virtual string GetValueText()
        {
            // Show only integers for CharacterCount and power gate types
            if (Data.GateType == GateType.CharacterCount || Data.GateType == GateType.power)
            {
                return BoosterHelper.GetSymbol(OperationType) + Mathf.RoundToInt(Value).ToString();
            }

            // For other gates, show with one decimal place
            return BoosterHelper.GetSymbol(OperationType) + (Mathf.RoundToInt(Value * 10f) / 10f).ToString();
        }

        protected virtual void UpdateText()
        {
            if (valueText != null) valueText.text = GetValueText();
        }

        public void UpdateValue(float step)
        {
            if (OperationType == OperationType.Divide || OperationType == OperationType.Minus)
            {
                Value -= step;
            }
            else
            {
                Value += step;
            }

            if (OperationType == OperationType.Minus && Value <= 0 || OperationType == OperationType.Divide && Value < 1)
            {
                Value = step;

                OperationType = BoosterHelper.RevertOperation(OperationType);
                UpdateVisuals();
            }

            if ((OperationType == OperationType.Divide || OperationType == OperationType.Multiply) && Value < 1)
            {
                Value = 1;
            }

            UpdateText();
        }

        public override void GetHit(float damage, Vector3 hitPoint, float gunModifier)
        {
            base.GetHit(damage, hitPoint, gunModifier);
            if (!UpdateOnHit) return;

            float stepAmount;
            
            // For power gate, always move towards positive
            if (Data.GateType == GateType.power)
            {
                Debug.Log($"[GatePower] Before Hit: Value={Value}, OperationType={OperationType}");
                stepAmount = 1;
                if (OperationType == OperationType.Minus || OperationType == OperationType.Divide)
                    Value -= stepAmount;
                else
                    Value += stepAmount;
                    
                // Cap plus gate value at maximum 25
                if ((OperationType == OperationType.Plus || OperationType == OperationType.Multiply) && Value > 25)
                {
                    Value = 25;
                }
                    
                Debug.Log($"[GatePower] After Hit: Value={Value}, OperationType={OperationType}");
                // When value reaches 0 or above, convert operation type to positive
                if (Value <= 0 && (OperationType == OperationType.Minus || OperationType == OperationType.Divide))
                {
                    Debug.Log($"[GatePower] Reverting OperationType at Value={Value}");
                    OperationType = BoosterHelper.RevertOperation(OperationType);
                    UpdateVisuals();
                }
            }
            else
            {
                // For other gates, use normal calculation
                stepAmount = Step * gunModifier;
                Value += stepAmount;
            }

            UpdateText();
        }
    }
}
