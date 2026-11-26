using UnityEngine;

namespace Sinkii09.UIFramework
{
    // The player's tutorial settings, per device (PlayerPrefs, like AudioPreferences: ISaveService keys are per slot).
    internal sealed class TutorialPreferences
    {
        internal const string DefaultKey = "uifw.tutorial.reducedMotion";

        private readonly string _key;
        private bool _reducedMotion;

        internal TutorialPreferences(string key = DefaultKey)
        {
            _key = key;
            _reducedMotion = PlayerPrefs.GetInt(key, 0) != 0;
        }

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set
            {
                if (_reducedMotion == value) return;
                _reducedMotion = value;
                try
                {
                    PlayerPrefs.SetInt(_key, value ? 1 : 0);
                    PlayerPrefs.Save();
                }
                catch (PlayerPrefsException ex)
                {
                    // WebGL caps PlayerPrefs storage; the setting still applies for this session.
                    Debug.LogWarning($"[Tutorial] Could not save '{_key}': {ex.Message}");
                }
            }
        }
    }
}
