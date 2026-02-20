using EMF;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Rimsouled
{
    public class CompProperties_Soul : CompProperties
    {
        public CompProperties_Soul()
        {
            compClass = typeof(CompSoul);
        }
    }

    public class CompSoul : ThingComp, IAbilityResourceContainer
    {
        private SoulCore MainCore;
        private SoulCore SecondaryCore;
        private SoulCore _ActiveCore;

        public SoulCore ActiveCore => _ActiveCore;
        public bool HasSecondaryCore => SecondaryCore != null;
        public bool CanHaveSecondaryCore => MainCore != null && MainCore.CoreType == RimsouledDefOf.Rimsouled_PureMadra;

        public AbilityResourceDef ResourceDef => ActiveCore?.CoreType;
        public float CurrentValue => ActiveCore?.Current ?? 0f;
        public float MaxValue => ActiveCore?.Maximum ?? 0f;

        protected bool _ResourceLocked = false;
        public bool ResourceLocked => _ResourceLocked;

        public AdvancementStageDef CurrentStage;
        public Dictionary<string, int> StageChoices = new Dictionary<string, int>();

        private bool canAdvance = false;
        private bool isAdvancementPending = false;

        public bool HasResource(float amount) => ActiveCore != null && ActiveCore.Has(amount);
        public void ConsumeResource(float amount) => ActiveCore?.Consume(amount);
        public void RestoreResource(float amount) => ActiveCore?.Restore(amount);

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            if (!respawningAfterLoad)
            {
                if (MainCore == null)
                {
                    AddCoreOfType(RimsouledDefOf.Rimsouled_PureMadra, false);
                }

                if (parent is Pawn p && ActiveCore != null)
                {
                    ActiveCore.SetMaximum(p.GetStatValue(RimsouledDefOf.Stat_Madra));
                    ActiveCore.SetCurrent(ActiveCore.Maximum);
                }

                if (CurrentStage == null)
                {
                    SetStage(RimsouledDefOf.Rimsouled_Foundation);
                }
            }
        }

        public override void CompTick()
        {
            base.CompTick();

            if (parent == null || !parent.Spawned)
                return;

            if (parent.IsHashIntervalTick(60) && parent is Pawn p && ActiveCore != null)
            {
                float regenPerHour = p.GetStatValue(RimsouledDefOf.Stat_MadraRegen);
                float amount = regenPerHour * 0.024f;
                if (amount > 0)
                {
                    ActiveCore.Restore(amount);
                }
            }
        }

        public override void CompTickRare()
        {
            base.CompTickRare();
            UpdateAdvancementState();
        }

        private void UpdateAdvancementState()
        {
            if (CurrentStage == null)
            {
                canAdvance = false;
                return;
            }

            if (CurrentStage.triggers.NullOrEmpty())
            {
                canAdvance = false;
                return;
            }

            if (!(parent is Pawn p) || !p.IsColonistPlayerControlled)
            {
                canAdvance = false;
                return;
            }

            foreach (var entry in CurrentStage.triggers)
            {
                if (!entry.IsMet(p))
                {
                    canAdvance = false;
                    return;
                }
            }

            canAdvance = true;
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Faction == Faction.OfPlayer && ActiveCore != null)
            {
                yield return new Gizmo_AbilityResource(
                    this,
                    CurrentStage != null ? parent.LabelCap + " (" + CurrentStage.label + ")" : parent.LabelCap,
                    draggableGetter: null,
                    targetGetter: null,
                    targetSetter: null
                );
            }

            if (canAdvance && !isAdvancementPending && parent.Faction == Faction.OfPlayer)
            {
                yield return new Command_Action
                {
                    defaultLabel = "Advance",
                    defaultDesc = "The core is stable and the conditions are met. Attempt to break through to the next realm.",
                    icon = ContentFinder<Texture2D>.Get("UI/Commands/AdvanceIcon", true),
                    action = () => TryStartAdvancement()
                };
            }
        }

        private void TryStartAdvancement()
        {
            if (CurrentStage.NextStageChoices.NullOrEmpty())
            {
                Messages.Message("You have reached the peak of this path.", parent, MessageTypeDefOf.RejectInput, false);
                return;
            }

            isAdvancementPending = true;

            if (CurrentStage.NextStageChoices.Count > 1)
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (var nextStage in CurrentStage.NextStageChoices)
                {
                    options.Add(new FloatMenuOption($"Advance to {nextStage.label}", () =>
                    {
                        InitiateStageTransition(nextStage);
                    }));
                }

                FloatMenu menu = new FloatMenu(options);
                menu.onCloseCallback = () =>
                {
                    if (Find.WindowStack.WindowOfType<EMF.Window_GridSelection<AdvancementChoice>>() == null)
                    {
                        // If menu closed without picking or opening next window, reset pending
                        // Note: Weak check, but prevents hard lock if user clicks away
                        isAdvancementPending = false;
                    }
                };
                Find.WindowStack.Add(menu);
            }
            else
            {
                InitiateStageTransition(CurrentStage.NextStageChoices[0]);
            }
        }

        private void InitiateStageTransition(AdvancementStageDef targetStage)
        {
            Pawn p = parent as Pawn;

            if (!targetStage.choices.NullOrEmpty())
            {
                var window = DebugTools_Soul.CreateIronBodySelection(p, targetStage);

                var originalCancel = window.OnCancel;
                window.OnCancel = () =>
                {
                    originalCancel?.Invoke();
                    CancelAdvancement();
                };

                Find.WindowStack.Add(window);
            }
            else
            {
                AdvanceToStage(targetStage);
            }
        }

        public void CancelAdvancement()
        {
            isAdvancementPending = false;
        }

        public void AdvanceToStage(AdvancementStageDef nextStage)
        {
            SetStage(nextStage);

            Messages.Message($"{parent.LabelShort} has advanced to {nextStage.label}!", parent, MessageTypeDefOf.PositiveEvent);

            isAdvancementPending = false;
            UpdateAdvancementState();
        }

        public void SetStage(AdvancementStageDef newStage)
        {
            this.CurrentStage = newStage;
            if (newStage.enterActions != null)
            {
                foreach (var entry in newStage.enterActions)
                {
                    entry.Apply(parent as Pawn);
                }
            }
        }

        public void CommitStageChoice(AdvancementStageDef stage, int choiceIndex)
        {
            if (StageChoices.ContainsKey(stage.defName))
            {
                StageChoices[stage.defName] = choiceIndex;
            }
            else
            {
                StageChoices.Add(stage.defName, choiceIndex);
            }
        }

        public void ReapplyAllEffects()
        {
            if (!(parent is Pawn p)) return;

            var passedStages = DefDatabase<AdvancementStageDef>.AllDefsListForReading
                                .Where(s => s.StageOrder <= CurrentStage.StageOrder)
                                .OrderBy(s => s.StageOrder);

            foreach (var stage in passedStages)
            {
                if (stage.enterActions != null)
                {
                    foreach (var entry in stage.enterActions)
                    {
                        entry.Apply(p);
                    }
                }

                if (StageChoices.TryGetValue(stage.defName, out int choiceIndex))
                {
                    if (stage.choices != null && choiceIndex < stage.choices.Count)
                    {
                        foreach (var entry in stage.choices[choiceIndex].actions)
                        {
                            entry.Apply(p);
                        }
                    }
                }
            }
        }

        public void SetActiveCore(SoulCore Core)
        {
            _ActiveCore = Core;
        }

        public IEnumerable<SoulCore> GetCores()
        {
            if (MainCore != null)
                yield return MainCore;

            if (SecondaryCore != null)
                yield return SecondaryCore;
        }

        public SoulCore GetCoreOfType(AbilityResourceDef resourceDef)
        {
            return GetCores().FirstOrDefault(x => x.CoreType == resourceDef);
        }

        public void AddCoreOfType(AbilityResourceDef resourceDef, bool IsSecondaryCore = false)
        {
            if (!IsSecondaryCore)
            {
                MainCore = new SoulCore(resourceDef);
                if (ActiveCore == null)
                {
                    SetActiveCore(MainCore);
                }
            }
            else
            {
                SecondaryCore = new SoulCore(resourceDef);
                if (ActiveCore == null)
                {
                    SetActiveCore(SecondaryCore);
                }
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Deep.Look(ref MainCore, "mainCore");
            Scribe_Deep.Look(ref SecondaryCore, "secondaryCore");

            bool isActiveSecondary = (_ActiveCore == SecondaryCore && SecondaryCore != null);
            Scribe_Values.Look(ref isActiveSecondary, "isActiveSecondary", false);

            Scribe_Defs.Look(ref CurrentStage, "CurrentStage");
            Scribe_Collections.Look(ref StageChoices, "StageChoices", LookMode.Value, LookMode.Value);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                _ActiveCore = isActiveSecondary ? SecondaryCore : MainCore;
                if (_ActiveCore == null && MainCore != null) _ActiveCore = MainCore;
                ReapplyAllEffects();
            }
        }
    }
}