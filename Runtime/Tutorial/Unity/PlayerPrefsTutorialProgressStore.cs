using UnityEngine;

namespace Sinkii09.UIFramework
{
    // Tutorial progress per device, in PlayerPrefs. Not in ISaveService: its keys are per save slot, and a
    // new save slot must not re-teach the player (same reasoning as AudioPreferences).
    internal sealed class PlayerPrefsTutorialProgressStore : ITutorialProgressStore
    {
        internal const string DefaultKey = "uifw.tutorial.progress";

        private readonly string _key;
        // Set when the saved value came from a newer build: tutorials replay this session, but the newer
        // progress is kept for when the player updates again.
        private bool _keepNewerSave;

        public PlayerPrefsTutorialProgressStore() : this(DefaultKey) { }

        internal PlayerPrefsTutorialProgressStore(string key)
        {
            _key = key;
        }

        public TutorialProgress Load()
        {
            string json = PlayerPrefs.GetString(_key, string.Empty);
            if (string.IsNullOrEmpty(json)) return new TutorialProgress();

            if (TutorialProgressCodec.TryDecode(json, out var progress, out string error, out bool isNewer)) return progress;

            if (isNewer)
            {
                _keepNewerSave = true;
                Debug.LogWarning($"[Tutorial] Saved progress '{_key}' is from a newer build ({error}); it is kept, not overwritten.");
                return new TutorialProgress();
            }

            // Unreadable progress is not worth a recovery prompt: tutorials replay, nothing else is lost.
            Debug.LogError($"[Tutorial] Saved progress '{_key}' is unreadable ({error}); starting fresh.");
            return new TutorialProgress();
        }

        public void Save(TutorialProgress progress)
        {
            if (_keepNewerSave) return;
            try
            {
                PlayerPrefs.SetString(_key, TutorialProgressCodec.Encode(progress));
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException ex)
            {
                // WebGL caps PlayerPrefs storage; progress still applies for this session.
                Debug.LogWarning($"[Tutorial] Could not save '{_key}': {ex.Message}");
            }
        }

        internal void DeleteForTests() => PlayerPrefs.DeleteKey(_key);
    }
}
