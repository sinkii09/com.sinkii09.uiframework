using System.Collections.Generic;

namespace Sinkii09.UIFramework.Editor
{
    // Catalog-level rules: ids, steps, prerequisites (and their cycles), hints.
    internal static class TutorialCatalogChecks
    {
        // Tutorials with a usable, unique id; the rest are reported here and skipped by the later checks.
        public static Dictionary<string, TutorialDefinition> CollectTutorials(TutorialCatalog catalog,
                                                                              TutorialValidationReport report)
        {
            var byId = new Dictionary<string, TutorialDefinition>();
            var tutorials = catalog.Tutorials;
            if (tutorials == null) return byId;

            for (int i = 0; i < tutorials.Count; i++)
            {
                var definition = tutorials[i];
                string where = $"TutorialCatalog '{catalog.name}' > Tutorials[{i}]";
                if (definition == null) report.Error(where, "Empty entry.");
                else if (string.IsNullOrEmpty(definition.Id)) report.Error(where, $"'{definition.name}' has no Id.");
                else if (byId.ContainsKey(definition.Id)) report.Error(where, $"Duplicate tutorial id '{definition.Id}'.");
                else byId.Add(definition.Id, definition);
            }
            return byId;
        }

        public static void CheckTutorial(TutorialDefinition definition, Dictionary<string, TutorialDefinition> byId,
                                         ICollection<string> knownTargetIds, TutorialValidationReport report)
        {
            string where = $"Tutorial '{definition.Id}'";
            if (string.IsNullOrEmpty(definition.TriggerSignal))
                report.Warning(where, "No TriggerSignal: it can never start (only a saved run resumes).");

            var prerequisites = definition.Prerequisites;
            if (prerequisites != null)
                for (int i = 0; i < prerequisites.Count; i++)
                    if (!byId.ContainsKey(prerequisites[i] ?? string.Empty))
                        report.Error(where, $"Prerequisite '{prerequisites[i]}' is not in the catalog.");

            var steps = definition.Steps;
            if (steps == null || steps.Count == 0)
            {
                report.Error(where, "No steps.");
                return;
            }

            if (steps[0] != null && !steps[0].IsSafeResume)
                report.Error(where, "The first step must be IsSafeResume (a resume falls back to it).");

            var stepIds = new HashSet<string>();
            for (int i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                string stepWhere = $"{where} > Steps[{i}]";
                if (step == null)
                {
                    report.Error(stepWhere, "Empty step.");
                    continue;
                }

                if (!string.IsNullOrEmpty(step.Id) && !stepIds.Add(step.Id))
                    report.Error(stepWhere, $"Duplicate step id '{step.Id}' (resume points are found by id).");
                TutorialStepChecks.Run(step, $"{stepWhere} '{step.Id}'", knownTargetIds, report);
            }
        }

        // A cycle means none of its tutorials can ever start. Reported once per cycle, at the tutorial it closes on.
        public static void CheckPrerequisiteCycles(Dictionary<string, TutorialDefinition> byId,
                                                   TutorialValidationReport report)
        {
            var done = new HashSet<string>();
            var path = new List<string>();
            foreach (var id in byId.Keys) Visit(id, byId, done, path, report);
        }

        public static void CheckHints(TutorialCatalog catalog, ICollection<string> knownTargetIds,
                                      TutorialValidationReport report)
        {
            var hints = catalog.Hints;
            if (hints == null) return;
            var lessons = new HashSet<string>();
            for (int i = 0; i < hints.Count; i++)
            {
                var hint = hints[i];
                string where = $"TutorialCatalog '{catalog.name}' > Hints[{i}]";
                if (hint == null)
                {
                    report.Error(where, "Empty entry.");
                    continue;
                }

                if (string.IsNullOrEmpty(hint.LessonId)) report.Error(where, $"'{hint.name}' has no LessonId.");
                else if (!lessons.Add(hint.LessonId)) report.Error(where, $"Duplicate lesson id '{hint.LessonId}'.");

                if (hint.Rungs == null || hint.Rungs.Count == 0)
                {
                    report.Error(where, "No rungs.");
                    continue;
                }

                for (int r = 0; r < hint.Rungs.Count; r++)
                {
                    if (hint.Rungs[r] == null) report.Error($"{where} > Rungs[{r}]", "Empty rung.");
                    else TutorialStepChecks.Run(hint.Rungs[r], $"{where} > Rungs[{r}]", knownTargetIds, report, isHintRung: true);
                }
            }
        }

        private static void Visit(string id, Dictionary<string, TutorialDefinition> byId, HashSet<string> done,
                                  List<string> path, TutorialValidationReport report)
        {
            if (done.Contains(id)) return;
            int onPath = path.IndexOf(id);
            if (onPath >= 0)
            {
                var cycle = path.GetRange(onPath, path.Count - onPath);
                cycle.Add(id);
                report.Error($"Tutorial '{id}'", "Prerequisite cycle: " + string.Join(" -> ", cycle) + ".");
                return;
            }

            if (!byId.TryGetValue(id, out var definition)) return;
            path.Add(id);
            var prerequisites = definition.Prerequisites;
            if (prerequisites != null)
                for (int i = 0; i < prerequisites.Count; i++)
                    if (!string.IsNullOrEmpty(prerequisites[i]))
                        Visit(prerequisites[i], byId, done, path, report);
            path.RemoveAt(path.Count - 1);
            done.Add(id);
        }
    }
}
