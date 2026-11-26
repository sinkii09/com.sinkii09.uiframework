using System;
using System.Collections.Generic;

namespace Sinkii09.UIFramework.Tests.Editor
{
    internal sealed class FakeTutorialPresenter : ITutorialPresenter
    {
        public int ShowCount;
        public int HideCount;
        public bool IsVisible;
        public bool SkipVisible;
        public bool ThrowOnShow;
        public TutorialPresentation Last;
        public readonly List<string> ShownSteps = new();
        // Game code reached from inside Show (re-entrancy tests).
        public Action OnShow;

        public void Show(in TutorialPresentation presentation)
        {
            if (ThrowOnShow) throw new InvalidOperationException("show boom");
            ShowCount++;
            IsVisible = true;
            Last = presentation;
            ShownSteps.Add(presentation.Step.Id);
            OnShow?.Invoke();
        }

        public void Hide()
        {
            HideCount++;
            IsVisible = false;
        }

        public void SetSkipVisible(bool visible) => SkipVisible = visible;
    }
}
