using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Sinkii09.UIFramework.Editor
{
    /// <summary>Checks a game's tutorial data. Call from the game's EditMode test:</summary>
    /// <example><code>
    /// var report = TutorialCatalogValidator.ValidateConfig(config, MyAnchorIds.All);
    /// Assert.That(report.Errors, Is.Empty, report.ToString());
    /// </code></example>
    /// <remarks>
    /// <c>knownTargetIds</c> are the game's TutorialAnchor ids; pass null to skip that check. Anchors sit on
    /// prefabs and world objects the validator cannot enumerate reliably, so the game supplies the list.
    /// </remarks>
    public static class TutorialCatalogValidator
    {
        public static TutorialValidationReport ValidateConfig(TutorialConfig config,
                                                              ICollection<string> knownTargetIds = null)
        {
            var report = new TutorialValidationReport();
            if (config == null)
            {
                report.Error("TutorialConfig", "Config is null.");
                return report;
            }

            string where = $"TutorialConfig '{config.name}'";
            if (config.CutoutMaterial == null)
                report.Error(where, "No CutoutMaterial: nothing is dimmed and no step can block input.");
            if (config.Style == null || config.Style.HandSprite == null)
                report.Warning(where, "No hand sprite: steps with a ghost hand show only the pulse ring.");
            if (config.Catalog == null)
            {
                report.Error(where, "No Catalog: the module stays off.");
                return report;
            }

            Validate(config.Catalog, knownTargetIds, report);
            return report;
        }

        public static TutorialValidationReport Validate(TutorialCatalog catalog, ICollection<string> knownTargetIds = null)
        {
            var report = new TutorialValidationReport();
            if (catalog == null) report.Error("TutorialCatalog", "Catalog is null.");
            else Validate(catalog, knownTargetIds, report);
            return report;
        }

        private static void Validate(TutorialCatalog catalog, ICollection<string> knownTargetIds,
                                     TutorialValidationReport report)
        {
            var byId = TutorialCatalogChecks.CollectTutorials(catalog, report);
            foreach (var definition in byId.Values)
                TutorialCatalogChecks.CheckTutorial(definition, byId, knownTargetIds, report);
            TutorialCatalogChecks.CheckPrerequisiteCycles(byId, report);
            TutorialCatalogChecks.CheckHints(catalog, knownTargetIds, report);
        }

        [MenuItem("Tools/UIFramework/Tutorial/Validate Selected Catalog or Config")]
        private static void ValidateSelection()
        {
            var selected = Selection.activeObject;
            TutorialValidationReport report = selected switch
            {
                TutorialConfig config => ValidateConfig(config),
                TutorialCatalog catalog => Validate(catalog),
                _ => null,
            };

            if (report == null)
            {
                Debug.LogWarning("[Tutorial] Select a TutorialConfig or TutorialCatalog asset first.");
                return;
            }

            if (report.Errors.Count > 0) Debug.LogError("[Tutorial] " + report, selected);
            else Debug.Log("[Tutorial] " + report, selected);
        }
    }
}
