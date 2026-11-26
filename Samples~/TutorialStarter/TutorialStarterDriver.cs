using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Sinkii09.UIFramework.Samples
{
    /// <summary>
    /// Runs the sample tutorial from a scene: names the context, fires the trigger and wires a hint button.
    /// In a game, inject <see cref="ITutorialService"/> into a state or view model instead of looking it up here.
    /// </summary>
    public sealed class TutorialStarterDriver : MonoBehaviour
    {
        public const string BootSignal = "sample.boot";
        public const string PiecePlacedSignal = "sample.piece-placed";
        public const string HintLesson = "sample.level1";

        [SerializeField] private Button _hintButton;

        private ITutorialService _tutorials;

        private void Start()
        {
            var scope = FindAnyObjectByType<UIFrameworkLifetimeScope>();
            if (scope == null || scope.Container == null)
            {
                Debug.LogError("[TutorialStarter] No UIFrameworkLifetimeScope in the scene.", this);
                enabled = false;
                return;
            }

            _tutorials = scope.Container.Resolve<ITutorialService>();
            _tutorials.SetContext("level");
            // Queues "sample.first-round" once; after it is completed or skipped this does nothing on this device.
            _tutorials.Signal(BootSignal);
            if (_hintButton != null) _hintButton.onClick.AddListener(OnHintPressed);
        }

        private void OnDestroy()
        {
            if (_hintButton != null) _hintButton.onClick.RemoveListener(OnHintPressed);
        }

        /// <summary>Call from your drag code when the piece lands in the slot: it completes the drag step.</summary>
        public void OnPiecePlaced() => _tutorials?.Signal(PiecePlacedSignal);

        private void OnHintPressed() => _tutorials?.RequestHint(HintLesson);
    }
}
