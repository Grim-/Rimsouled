using EMF;
using LudeonTK;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Rimsouled
{
    public static class DebugTools_Soul
    {
        // Category name for the Debug Menu
        private const string Category = "Rimsouled";

        // =============================================================
        // TOOL: Advance Stage
        // Allows you to click a pawn and force them to the next stage.
        // Handles branching paths via a floating menu.
        // =============================================================
        [DebugAction(Category, "Advance Stage", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void AdvanceStage(Pawn p)
        {
            var soul = p.GetComp<CompSoul>();
            if (soul == null)
            {
                Messages.Message("No Soul Component found on this pawn.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            if (soul.CurrentStage == null)
            {
                Messages.Message("Pawn has no current stage.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            var choices = soul.CurrentStage.NextStageChoices;
            if (choices.NullOrEmpty())
            {
                Messages.Message($"Pawn is at max stage ({soul.CurrentStage.label}).", MessageTypeDefOf.RejectInput, false);
                return;
            }

            // If there's only one path, take it.
            if (choices.Count == 1)
            {
                soul.SetStage(choices[0]);
                Messages.Message($"Force advanced {p.LabelShort} to {choices[0].label}.", MessageTypeDefOf.TaskCompletion, false);
            }
            // If branching (e.g. Sage vs Herald), show a menu.
            else
            {
                List<FloatMenuOption> options = new List<FloatMenuOption>();
                foreach (var stage in choices)
                {
                    options.Add(new FloatMenuOption(stage.label, () =>
                    {
                        soul.SetStage(stage);
                        Messages.Message($"Force advanced {p.LabelShort} to {stage.label}.", MessageTypeDefOf.TaskCompletion, false);
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(options));
            }
        }

        // =============================================================
        // TOOL: Reset to Foundation
        // Resets the pawn to the beginning. 
        // Note: Does NOT remove hediffs/body changes automatically unless you add logic for it.
        // =============================================================
        [DebugAction(Category, "Reset to Foundation", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void ResetSoul(Pawn p)
        {
            var soul = p.GetComp<CompSoul>();
            if (soul == null) return;

            // Assuming "Rimsouled_Foundation" is your start
            // You might want to use DefDatabase to find the one with StageOrder == 0
            var foundation = DefDatabase<AdvancementStageDef>.AllDefs.FirstOrDefault(x => x.StageOrder == 0);

            if (foundation != null)
            {
                soul.CurrentStage = foundation;
                soul.StageChoices.Clear();
                Messages.Message($"{p.LabelShort} soul reset to Foundation.", MessageTypeDefOf.NeutralEvent, false);

                // Optional: Attempt to remove advancement hediffs?
                // You'd need a list of all possible advancement hediffs to do this cleanly.
            }
        }

        // =============================================================
        // TOOL: Fill Madra
        // Instantly fills the Active Core to maximum.
        // =============================================================
        [DebugAction(Category, "Fill Madra (100%)", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void FillMadra(Pawn p)
        {
            var soul = p.GetComp<CompSoul>();
            if (soul != null && soul.ActiveCore != null)
            {
                soul.ActiveCore.SetCurrent(soul.ActiveCore.Maximum);
                MoteMaker.ThrowText(p.DrawPos, p.Map, "Madra Filled");
            }
        }

        // =============================================================
        // TOOL: Empty Madra
        // Instantly drains the Active Core to 0.
        // =============================================================
        [DebugAction(Category, "Drain Madra (0%)", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void DrainMadra(Pawn p)
        {
            var soul = p.GetComp<CompSoul>();
            if (soul != null && soul.ActiveCore != null)
            {
                soul.ActiveCore.SetCurrent(0);
                MoteMaker.ThrowText(p.DrawPos, p.Map, "Madra Drained");
            }
        }

        // =============================================================
        // TOOL: Set Core Type
        // Opens a menu to swap the active core's definition.
        // =============================================================
        [DebugAction(Category, "Set Core Type", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void SetCoreType(Pawn p)
        {
            var soul = p.GetComp<CompSoul>();
            if (soul == null) return;

            List<FloatMenuOption> options = new List<FloatMenuOption>();

            // Get all AbilityResourceDefs (Assuming you have a way to fetch them, or use DefDatabase)
            // If EMF doesn't expose a specific list, we can fetch all subclasses of AbilityResourceDef
            foreach (var def in DefDatabase<AbilityResourceDef>.AllDefsListForReading)
            {
                options.Add(new FloatMenuOption(def.label, () =>
                {
                    // This replaces the Active Core with a new one of the selected type
                    soul.AddCoreOfType(def, false); // Assuming false means Main Core
                    Messages.Message($"{p.LabelShort} core changed to {def.label}.", MessageTypeDefOf.TaskCompletion, false);
                }));
            }

            if (options.Count > 0)
                Find.WindowStack.Add(new FloatMenu(options));
            else
                Messages.Message("No AbilityResourceDefs found.", MessageTypeDefOf.RejectInput, false);
        }

        // =============================================================
        // TOOL: Reapply Effects
        // Manually runs the ReapplyAllEffects() logic. Good for testing if body types stick.
        // =============================================================
        [DebugAction(Category, "Reapply Stage Effects", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void ReapplyEffects(Pawn p)
        {
            var soul = p.GetComp<CompSoul>();
            if (soul != null)
            {
                soul.ReapplyAllEffects();
                MoteMaker.ThrowText(p.DrawPos, p.Map, "Effects Reapplied");
            }
        }

        // =========================================================
        // 1. IRON BODY SELECTION WINDOW
        // T is AdvancementChoice (the wrapper for actions/labels)
        // =========================================================
        public static Window_GridSelection<AdvancementChoice> CreateIronBodySelection(Pawn pawn, AdvancementStageDef stage)
        {
            var window = new Window_GridSelection<AdvancementChoice>(
                title: $"Advancement: {stage.label}",
                items: stage.choices
            );

            // -- Visual Configuration --
            window.GetLabel = (choice) => choice.label;

            window.GetTooltip = (choice) => choice.description;

            window.GetIcon = (choice) => choice.Icon; // Assumes AdvancementChoice has 'public Texture2D Icon => ...'

            window.GetCategory = (choice) => "Available Paths";

            window.CanSelect = (choice) => true; // Add specific requirements logic here if needed

            window.GetHeaderInfo = () =>
            {
                var soul = pawn.GetComp<CompSoul>();
                if (soul != null && soul.ActiveCore != null)
                {
                    return $"Madra Density: {soul.ActiveCore.Current:F0} / {soul.ActiveCore.Maximum:F0}";
                }
                return "";
            };

            // -- Cancel / Delay Logic --
            window.ShowCancelButton = true;
            window.CancelButtonLabel = "Delay Advancement";

            window.OnCancel = () =>
            {
                Messages.Message($"{pawn.LabelShort} decides to delay their advancement for now.", pawn, MessageTypeDefOf.NeutralEvent);
                // No further action needed; triggers will re-check later.
            };

            // -- Selection Logic --
            window.OnSelect = (choice) =>
            {
                var soul = pawn.GetComp<CompSoul>();
                if (soul == null) return;

                // 1. Apply the immediate effects of the choice (Actions)
                if (choice.actions != null)
                {
                    foreach (var action in choice.actions)
                    {
                        action.Apply(pawn);
                    }
                }

                // 2. Save the choice index so we can re-apply it on save load
                int index = stage.choices.IndexOf(choice);
                if (soul.StageChoices.ContainsKey(stage.defName))
                {
                    soul.StageChoices[stage.defName] = index;
                }
                else
                {
                    soul.StageChoices.Add(stage.defName, index);
                }

                // 4. Close the window
                window.Close();
            };

            return window;
        }


        // =========================================================
        // 2. CORE TYPE SELECTION WINDOW
        // T is AbilityResourceDef (The definition of the core type)
        // =========================================================
        public static Window_GridSelection<AbilityResourceDef> CreateCoreTypeSelection(Pawn pawn)
        {
            // Fetch all valid definitions that are relevant to Rimsouled
            var allCores = DefDatabase<AbilityResourceDef>.AllDefsListForReading
                                .Where(x => x.defName.StartsWith("Rimsouled"));

            var window = new Window_GridSelection<AbilityResourceDef>(
                title: "Select Foundation Core",
                items: allCores
            );

            // -- Visual Configuration --
            window.GetLabel = (def) => def.LabelCap;

            window.GetTooltip = (def) => def.description;

            window.GetIcon = (def) => null;

            window.GetCategory = (def) => "Core Types";

            window.CanSelect = (def) => true;

            // -- Cancel / Delay Logic --
            window.ShowCancelButton = true;
            window.CancelButtonLabel = "Wait";

            window.OnCancel = () =>
            {
                Messages.Message($"{pawn.LabelShort} is hesitating to form a core.", pawn, MessageTypeDefOf.NeutralEvent);
            };

            // -- Selection Logic --
            window.OnSelect = (def) =>
            {
                var soul = pawn.GetComp<CompSoul>();
                if (soul == null) return;

                // 1. Add the chosen core type as the Main Core
                soul.AddCoreOfType(def, IsSecondaryCore: false);

                // 2. Notify Player
                Messages.Message($"{pawn.LabelShort} has successfully formed a {def.label} core.", pawn, MessageTypeDefOf.PositiveEvent);

                // 3. Close
                window.Close();
            };

            return window;
        }
    }
}

