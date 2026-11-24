using System.Collections.Generic;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    /// <summary>Every tutorial and hint of a game.</summary>
    [CreateAssetMenu(menuName = "UIFramework/Tutorial/Tutorial Catalog", fileName = "TutorialCatalog")]
    public sealed class TutorialCatalog : ScriptableObject
    {
        public List<TutorialDefinition> Tutorials = new();
        public List<HintDefinition> Hints = new();

        internal TutorialDefinition FindTutorial(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Tutorials.Count; i++)
                if (Tutorials[i] != null && Tutorials[i].Id == id) return Tutorials[i];
            return null;
        }

        internal HintDefinition FindHint(string lessonId)
        {
            if (string.IsNullOrEmpty(lessonId)) return null;
            for (int i = 0; i < Hints.Count; i++)
                if (Hints[i] != null && Hints[i].LessonId == lessonId) return Hints[i];
            return null;
        }
    }
}
