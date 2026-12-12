using System.Collections.Generic;
using System.Text;
using Bubbling.Simulation.Levels;
using UnityEditor;
using UnityEngine;

namespace Bubbling.Editor.Levels
{
    /// <summary>The Bubbling > Validate Levels menu: runs the Level validator and lists each failure in the Console and a dialog.</summary>
    public static class LevelValidatorMenu
    {
        private const int DialogLines = 10;

        [MenuItem("Bubbling/Validate Levels")]
        private static void ValidateLevels()
        {
            List<LevelValidationFailure> failures = LevelProjectScan.Validate();
            if (failures.Count == 0)
            {
                Debug.Log("Level validator: every Level passes.");
                EditorUtility.DisplayDialog("Level validator", "Every Level passes.", "OK");
                return;
            }

            var dialog = new StringBuilder();
            for (int i = 0; i < failures.Count; i++)
            {
                // The asset as context: clicking the Console line selects it.
                Debug.LogError("Level validator: " + failures[i], AssetDatabase.LoadMainAssetAtPath(failures[i].Path));
                if (i < DialogLines)
                {
                    dialog.AppendLine(failures[i].ToString());
                }
            }

            if (failures.Count > DialogLines)
            {
                dialog.AppendLine("...and " + (failures.Count - DialogLines) + " more in the Console.");
            }

            EditorUtility.DisplayDialog("Level validator: " + failures.Count + " failures", dialog.ToString(), "OK");
        }
    }
}
