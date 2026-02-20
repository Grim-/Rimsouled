using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Rimsouled
{
    public class AdvancementStageDef : Def
    {
        public int StageOrder = 0;
        public List<AdvancementTriggerEntry> triggers;
        public List<AdvancementActionEntry> enterActions;
        public List<AdvancementChoice> choices;
        public List<AdvancementStageDef> NextStageChoices;
    }

    // ==========================================
    // 2. The Choice Wrapper
    // ==========================================
    public class AdvancementChoice
    {
        public string label;
        public string description;
        public string iconPath;

        // Changed: Now a list of inline entries
        public List<AdvancementActionEntry> actions;

        public UnityEngine.Texture2D Icon => !string.IsNullOrEmpty(iconPath)
            ? ContentFinder<UnityEngine.Texture2D>.Get(iconPath, true)
            : null;
    }

    // ==========================================
    // 3. The Inline Action Entry (NOT A DEF)
    // ==========================================
    public class AdvancementActionEntry
    {
        public Type workerClass;
        public AdvancementProps props; // The parameters (hediff, body, etc.)

        public void Apply(Pawn p)
        {
            if (workerClass == null)
            {
                Log.Error("AdvancementActionEntry has no workerClass defined.");
                return;
            }

            // Create worker instance (transient) and run it
            var worker = (AdvancementActionWorker)Activator.CreateInstance(workerClass);
            worker.Apply(p, props ?? new AdvancementProps());
        }
    }

    // ==========================================
    // 4. The Action Worker Base
    // ==========================================
    public abstract class AdvancementActionWorker
    {
        // Now accepts props directly as an argument
        public abstract void Apply(Pawn pawn, AdvancementProps props);
    }

    // ==========================================
    // 5. The Properties (Data Container)
    // ==========================================
    public class AdvancementProps
    {
        public HediffDef hediff;
        public float amount;
        public TraitDef trait;
        public ThingDef thingToSpawn;
        public BodyTypeDef bodyType;
        public SoundDef sound;
        public string message;
    }

    public class Action_AddHediff : AdvancementActionWorker
    {
        public override void Apply(Pawn pawn, AdvancementProps props)
        {
            if (pawn.health.hediffSet.HasHediff(props.hediff)) 
                return;
            pawn.health.AddHediff(props.hediff);
        }
    }

    public class Action_SetBodyType : AdvancementActionWorker
    {
        public override void Apply(Pawn pawn, AdvancementProps props)
        {
            if (props.bodyType != null)
            {
                pawn.story.bodyType = props.bodyType;
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
        }
    }

    public class Action_PlayEffect : AdvancementActionWorker
    {
        public override void Apply(Pawn pawn, AdvancementProps props)
        {
            MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, "Advancement!");
        }
    }
    public class AdvancementTriggerEntry
    {
        public Type workerClass;
        public AdvancementTriggerProps props;

        public bool IsMet(Pawn p)
        {
            if (workerClass == null) return true;

            var worker = (AdvancementTriggerWorker)Activator.CreateInstance(workerClass);
            return worker.IsMet(p, props ?? new AdvancementTriggerProps());
        }
    }

    public abstract class AdvancementTriggerWorker
    {
        public abstract bool IsMet(Pawn pawn, AdvancementTriggerProps props);
    }

    public class AdvancementTriggerProps
    {
        public float threshold;
        public string targetDefName;
    }

    public class Trigger_MaxedMadra : AdvancementTriggerWorker
    {
        public override bool IsMet(Pawn pawn, AdvancementTriggerProps props)
        {
            var soul = pawn.GetComp<CompSoul>();
            if (soul == null || soul.ActiveCore == null) return false;

            if (props.threshold <= 0)
                return soul.ActiveCore.Current >= soul.ActiveCore.Maximum;

            return soul.ActiveCore.Current >= props.threshold;
        }
    }

    public class AdvancementAction_ShowIronBodySelectionUI : AdvancementActionWorker
    {
        public override void Apply(Pawn pawn, AdvancementProps props)
        {
            if (!pawn.Dead)
            {
                DebugTools_Soul.CreateIronBodySelection(pawn, RimsouledDefOf.Rimsouled_Iron);
            }
        }
    }


    public class Action_AddTrait : AdvancementActionWorker
    {
        public override void Apply(Pawn pawn, AdvancementProps props)
        {
            if (props.trait == null) 
                return;
            Trait newTrait = new Trait(props.trait, 0, true);
            pawn.story.traits.GainTrait(newTrait, suppressConflicts: false);
        }
    }

}
