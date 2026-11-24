namespace Sinkii09.UIFramework
{
    // Draws a step. Show is called once per appearance, Hide when it leaves the screen.
    internal interface ITutorialPresenter
    {
        void Show(in TutorialPresentation presentation);
        void Hide();
        void SetSkipVisible(bool visible);
    }
}
