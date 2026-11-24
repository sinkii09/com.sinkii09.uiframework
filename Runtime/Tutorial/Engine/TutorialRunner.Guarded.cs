using System;

namespace Sinkii09.UIFramework
{
    // Calls that reach game objects or game code. Each is guarded so a throw is logged with the ids and the
    // runner carries on (target reads as missing, text falls back to the raw field, a draw is skipped).
    // catch (Exception) on purpose throughout: the callee is game-side and can throw anything.
    internal sealed partial class TutorialRunner
    {
        private bool ProbeGuarded(string targetId, string dataKey)
        {
            try
            {
                return _probe.IsValid(targetId, dataKey);
            }
            catch (Exception ex)
            {
                // Probed every frame: report once per step, not per frame.
                if (!_probeErrorReported)
                {
                    _probeErrorReported = true;
                    _logError($"[Tutorial] Target probe threw for '{targetId}' ('{_session?.Id}', step '{CurrentStep?.Id}'); reads as missing: {ex}");
                }
                return false;
            }
        }

        private string ResolveGuarded(string textOrKey)
        {
            try
            {
                return _text.Resolve(textOrKey) ?? textOrKey;
            }
            catch (Exception ex)
            {
                _logError($"[Tutorial] Text resolver threw for '{textOrKey}' ('{_session?.Id}', step '{CurrentStep?.Id}'): {ex}");
                return textOrKey;
            }
        }

        private void ShowGuarded(in TutorialPresentation presentation)
        {
            try
            {
                _presenter.Show(presentation);
            }
            catch (Exception ex)
            {
                _logError($"[Tutorial] Presenter Show threw ('{presentation.SessionId}', step '{presentation.Step?.Id}'): {ex}");
            }
        }

        private void HideGuarded()
        {
            try
            {
                _presenter.Hide();
            }
            catch (Exception ex)
            {
                _logError($"[Tutorial] Presenter Hide threw ('{_session?.Id}'): {ex}");
            }
        }

        private void SetSkip(bool visible)
        {
            if (_skipVisible == visible) return;
            try
            {
                _presenter.SetSkipVisible(visible);
                // Only after the call succeeded, so a throw is retried on the next change.
                _skipVisible = visible;
            }
            catch (Exception ex)
            {
                _logError($"[Tutorial] Presenter SetSkipVisible threw ('{_session?.Id}'): {ex}");
            }
        }
    }
}
