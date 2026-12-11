#if UNITY_EDITOR
using UnityEditor;

namespace Bubbling.Game.Boot
{
    /// <summary>Carries the scene open in the Editor across the domain reload when Play is pressed, so Boot can load it on top.</summary>
    public static class EditorStartScene
    {
        private const string SessionKey = "Bubbling.EditorStartScene";

        /// <summary>Records the scene Boot should load next; null or empty clears it.</summary>
        public static void Set(string scenePath)
        {
            SessionState.SetString(SessionKey, scenePath ?? string.Empty);
        }

        /// <summary>Returns the recorded scene path, or an empty string, and clears it.</summary>
        public static string Take()
        {
            string scenePath = SessionState.GetString(SessionKey, string.Empty);
            SessionState.EraseString(SessionKey);
            return scenePath;
        }
    }
}
#endif
