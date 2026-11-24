using System;
using UnityEngine;

namespace Sinkii09.UIFramework
{
    // TutorialProgress <-> JSON with JsonUtility (no reflection-heavy serializer, nothing for IL2CPP to strip).
    internal static class TutorialProgressCodec
    {
        public static string Encode(TutorialProgress progress) => JsonUtility.ToJson(progress);

        // False (with a reason) for empty, malformed or unknown-schema text; the caller starts fresh.
        public static bool TryDecode(string json, out TutorialProgress progress, out string error) =>
            TryDecode(json, out progress, out error, out _);

        // isNewerSchema: written by a newer build (the app was downgraded); the caller must not overwrite it.
        public static bool TryDecode(string json, out TutorialProgress progress, out string error, out bool isNewerSchema)
        {
            progress = null;
            isNewerSchema = false;
            if (string.IsNullOrEmpty(json))
            {
                error = "empty";
                return false;
            }

            try
            {
                progress = JsonUtility.FromJson<TutorialProgress>(json);
            }
            catch (ArgumentException ex)
            {
                // JsonUtility reports malformed JSON as an ArgumentException.
                error = $"malformed JSON: {ex.Message}";
                return false;
            }

            if (progress == null)
            {
                error = "decoded to null";
                return false;
            }

            if (progress.SchemaVersion != TutorialProgress.CurrentSchemaVersion)
            {
                isNewerSchema = progress.SchemaVersion > TutorialProgress.CurrentSchemaVersion;
                error = $"unknown schema {progress.SchemaVersion}";
                progress = null;
                return false;
            }

            error = null;
            return true;
        }
    }
}
