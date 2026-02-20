using EMF;
using System;
using UnityEngine;
using Verse;

namespace Rimsouled
{


    public class SoulCore : IExposable
    {
        public float Current = 0;
        public float Maximum = 100;
        public float AsNormalizedPercent => Current / Maximum;

        public AbilityResourceDef CoreType;

        public AdvancementStageDef AdvancementStage = RimsouledDefOf.Rimsouled_Foundation;

        public bool IsLocked = false;

        public event Action<SoulCore> OnValueChanged;
        public event Action<SoulCore> OnEmpty;
        public event Action<SoulCore> OnFull;

        public SoulCore(AbilityResourceDef coreType, bool isLocked = false)
        {
            CoreType = coreType;
            IsLocked = isLocked;
        }

        public void Restore(float amount)
        {
            Current += amount;

            if (Current >= Maximum)
            {
                ClampCurrentValue();
                OnFull?.Invoke(this);
            }       
        }

        public void Consume(float amount)
        {
            Current -= amount;
            if (Current <= 0)
            {
                ClampCurrentValue();
                OnEmpty?.Invoke(this);
            }
        }


        public bool Has(float amount)
        {
            return Current >= amount;
        }

        public void SetCurrent(float amount)
        {
            Current = amount;
        }


        public void SetMaximum(float maximum)
        {
            Maximum = maximum;
        }

        private void ClampCurrentValue()
        {
            Current = Mathf.Clamp(Current, 0, Maximum);
        }


        public bool CanUseCore()
        {
            return !IsLocked;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Current, "currentValue", 0);
            Scribe_Values.Look(ref Maximum, "currentMaximum", 100);
        }
    }
}
