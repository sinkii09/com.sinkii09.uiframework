using System.Collections.Generic;

namespace Sinkii09.UIFramework.Editor
{
    // Rules for one step or hint rung, shared by tutorials and hints.
    internal static class TutorialStepChecks
    {
        // knownTargetIds null: target ids are not checked (the game did not pass its anchor ids).
        public static void Run(TutorialStep step, string where, ICollection<string> knownTargetIds,
                               TutorialValidationReport report, bool isHintRung = false)
        {
            if (string.IsNullOrEmpty(step.Id))
                report.Error(where, isHintRung ? "Rung has no Id (analytics and logs name it)."
                                               : "Step has no Id (it is saved as the resume point).");

            // The engine already refuses to block without a target or dim (a dead hole would trap the player);
            // data that asks for it is a mistake worth failing CI on.
            if (step.Blocking && !step.Dim) report.Error(where, "Blocking needs Dim: only the hole is clickable.");
            if (step.Blocking && !step.HasTarget) report.Error(where, "Blocking needs a TargetId.");

            // A blocking step passes only taps on its target through the dim: an action that needs more than that
            // can only be left by skip or Back.
            if (step.Blocking && step.Hand == TutorialHandMode.Drag)
                report.Warning(where, "Blocking with a Drag hand: a drop outside the hole hits the dim, so an " +
                                      "IDropHandler there never fires. Use a non-blocking step for drags.");
            if (step.Blocking && step.CompleteOn is TutorialCompleteOn.Signal or TutorialCompleteOn.Predicate)
                report.Warning(where, "Blocking lets only taps on the target through: the " +
                                      $"{step.CompleteOn.ToString().ToLowerInvariant()} must follow from that tap.");

            switch (step.CompleteOn)
            {
                case TutorialCompleteOn.Signal when string.IsNullOrEmpty(step.CompleteId):
                    report.Error(where, "CompleteOn Signal needs a CompleteId (the signal id).");
                    break;
                case TutorialCompleteOn.Predicate when string.IsNullOrEmpty(step.CompleteId):
                    report.Error(where, "CompleteOn Predicate needs a CompleteId (the predicate id).");
                    break;
                case TutorialCompleteOn.Timer when step.Seconds <= 0f:
                    report.Error(where, "CompleteOn Timer needs Seconds > 0.");
                    break;
            }

            if (step.Hand == TutorialHandMode.Drag && (step.HandPath == null || step.HandPath.Count == 0))
                report.Warning(where, "Hand Drag with an empty HandPath taps instead.");

            if (knownTargetIds == null) return;
            CheckTarget(step.TargetId, "TargetId", where, knownTargetIds, report);
            CheckTarget(step.FallbackTargetId, "FallbackTargetId", where, knownTargetIds, report);
            if (step.HandPath == null) return;
            for (int i = 0; i < step.HandPath.Count; i++)
                if (step.HandPath[i] != null)
                    CheckTarget(step.HandPath[i].TargetId, $"HandPath[{i}].TargetId", where, knownTargetIds, report);
        }

        private static void CheckTarget(string id, string field, string where, ICollection<string> known,
                                        TutorialValidationReport report)
        {
            if (!string.IsNullOrEmpty(id) && !known.Contains(id))
                report.Error(where, $"{field} '{id}' is not a known anchor id.");
        }
    }
}
