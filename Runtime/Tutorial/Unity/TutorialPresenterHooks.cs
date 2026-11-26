using System;

namespace Sinkii09.UIFramework
{
    // Wraps the overlay so what a blocking step needs from the rest of the framework lives exactly as long as
    // the step is on screen: the Back handler and a toast suspension. The runner always hides a step it showed
    // (every run end goes through its reset), so Release cannot be skipped.
    internal sealed class TutorialPresenterHooks : ITutorialPresenter
    {
        internal const string SuspendReason = "tutorial-blocking-step";

        private readonly ITutorialPresenter _inner;
        private readonly Action<string> _setSkipText;
        private readonly INotificationSuspender _suspender;
        private readonly BackButtonRouter _router;
        private readonly ITutorialTextResolver _text;
        private readonly string _skipText;
        private readonly ITutorialClock _clock;
        private readonly double _suspendLimit;
        private readonly Action<string> _logError;
        private readonly TutorialBackHandler _backHandler;

        private IDisposable _token;
        private double _tokenSince;
        private bool _backRegistered;
        private bool _textErrorReported;

        // maxSuspendSeconds: UIFrameworkConfig.NotificationMaxSuspendSeconds. The token is let go a little before
        // it, so the service's expiry error never fires for an ordinary long step. The service's clock is shared
        // by every holder: another caller that suspended first can still reach the cap, and its name is logged.
        public TutorialPresenterHooks(ITutorialPresenter inner, Action<string> setSkipText, INotificationSuspender suspender,
                                      BackButtonRouter router, ITutorialTextResolver text, string skipText,
                                      ITutorialClock clock, double maxSuspendSeconds, Action skip, Action<string> logError)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _setSkipText = setSkipText;
            _suspender = suspender;
            _router = router;
            _text = text;
            _skipText = skipText;
            _suspendLimit = Math.Max(maxSuspendSeconds - 1.0, maxSuspendSeconds * 0.5);
            _logError = logError ?? (_ => { });
            _backHandler = new TutorialBackHandler(skip);
        }

        internal bool IsHoldingSuspension => _token != null;
        internal bool IsBackRegistered => _backRegistered;

        public void Show(in TutorialPresentation presentation)
        {
            bool blocking = presentation.Blocking;
            try
            {
                _inner.Show(presentation);
            }
            finally
            {
                // Even when Show throws: the runner still treats the step as blocking, so Back must reach skip.
                if (blocking) Hold();
                else Release();
            }
        }

        public void Hide()
        {
            try
            {
                _inner.Hide();
            }
            finally
            {
                Release();
            }
        }

        public void SetSkipVisible(bool visible)
        {
            if (visible) _setSkipText?.Invoke(ResolveSkipText());
            _inner.SetSkipVisible(visible);
        }

        // Once per frame from the module.
        public void Tick()
        {
            if (_token != null && _clock.Now - _tokenSince >= _suspendLimit) DisposeToken();
        }

        // Idempotent; also called by the module's Dispose.
        public void Release()
        {
            DisposeToken();
            if (!_backRegistered) return;
            _backRegistered = false;
            _router.Unregister(_backHandler);
        }

        private void Hold()
        {
            // After an early release the step goes on without one; the next blocking Show takes a fresh token.
            if (_token == null && _suspender != null)
            {
                _token = _suspender.Suspend(SuspendReason);
                _tokenSince = _clock.Now;
            }

            if (_backRegistered || _router == null) return;
            _router.Register(_backHandler);
            _backRegistered = true;
        }

        private void DisposeToken()
        {
            var token = _token;
            _token = null;
            token?.Dispose();
        }

        private string ResolveSkipText()
        {
            if (_text == null) return _skipText;
            try
            {
                var resolved = _text.Resolve(_skipText);
                return string.IsNullOrEmpty(resolved) ? _skipText : resolved;
            }
            // catch (Exception) on purpose: the resolver is game code; the raw label is the safe fallback.
            catch (Exception ex)
            {
                if (!_textErrorReported)
                {
                    _textErrorReported = true;
                    _logError($"[Tutorial] Text resolver threw for the skip label; showing it raw: {ex}");
                }
                return _skipText;
            }
        }
    }
}
