using System.Collections.Generic;

namespace Sinkii09.UIFramework
{
    // One run of the runner: a tutorial from a start step, or a single hint rung.
    internal sealed class TutorialSession
    {
        public readonly TutorialDefinition Definition;
        public readonly IReadOnlyList<TutorialStep> Steps;
        public readonly int StartIndex;
        public readonly string Id;
        public readonly bool IsHint;
        // The progress generation the run started in; a ResetProgress after that makes the run's writes stale.
        public readonly int Generation;

        private TutorialSession(TutorialDefinition definition, IReadOnlyList<TutorialStep> steps, int startIndex,
                                string id, bool isHint, int generation)
        {
            Definition = definition;
            Steps = steps;
            StartIndex = startIndex;
            Id = id;
            IsHint = isHint;
            Generation = generation;
        }

        public static TutorialSession ForTutorial(TutorialDefinition definition, int startIndex, int generation) =>
            new(definition, definition.Steps, startIndex, definition.Id, false, generation);

        public static TutorialSession ForHint(string lessonId, TutorialStep rung, int generation) =>
            new(null, new[] { rung }, 0, lessonId, true, generation);
    }
}
