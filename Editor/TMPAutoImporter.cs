using System.IO;
using UnityEngine;
using UnityEditor;

namespace BluUtilities
{
    public class TMPAutoImporter : AssetPostprocessor
    {
        private const string folderToCheck = "Assets/TextMesh Pro";

        private const string essentialsName = "TMP Essential Resources";

        // Unity 6 (2023.2+) moved TextMesh Pro into com.unity.ugui and left com.unity.textmeshpro as an
        // empty shim, so the old hardcoded path no longer exists. Importing a missing .unitypackage raises
        // a fatal "Opening file failed" dialog that force-quits the Editor, so only import a file that exists.
        private static readonly string[] packagesToSearch = { "com.unity.ugui", "com.unity.textmeshpro" };

        private const string warnedKey = "BluWizardLABS.TMPAutoImporter.WarnedMissing";

        [InitializeOnLoadMethod]
        private static void OnProjectLoadedInEditor()
        {
            if (!Directory.Exists(folderToCheck))
            {
                // Defer until the Editor has finished loading. On first install this runs mid domain reload,
                // while the AssetDatabase may still be importing this package.
                EditorApplication.delayCall += ImportPackage;
            }
            else
            {
                Debug.Log("Found TMP Essential Resources in this Unity Project.");
            }
        }

        private static void ImportPackage()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ImportPackage;
                return;
            }

            if (Directory.Exists(folderToCheck) || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            string packagePath = FindEssentialsPackage();
            if (packagePath == null)
            {
                if (!SessionState.GetBool(warnedKey, false))
                {
                    SessionState.SetBool(warnedKey, true);
                    Debug.LogWarning("BluWizard LABS could not find " + essentialsName + " in this Unity version, so it was not auto-imported. Import it manually from Window > TextMeshPro > Import TMP Essential Resources.");
                }
                return;
            }

            Debug.Log("TMP Essential Resources does not exist in project. BluWizard LABS will now auto-import TMP Resources...");
            AssetDatabase.importPackageCompleted += OnImportCompleted;
            AssetDatabase.importPackageFailed += OnImportFailed;
            AssetDatabase.ImportPackage(packagePath, false);
        }

        private static string FindEssentialsPackage()
        {
            foreach (string packageName in packagesToSearch)
            {
                // Unity resolves the virtual Packages/ path to the real folder (e.g. Library/PackageCache/...).
                string packageRoot = Path.GetFullPath("Packages/" + packageName);
                string packagePath = Path.Combine(packageRoot, "Package Resources", essentialsName + ".unitypackage");
                if (File.Exists(packagePath))
                {
                    return packagePath;
                }
            }
            return null;
        }

        private static void OnImportCompleted(string packageName)
        {
            if (packageName != essentialsName) return;
            StopListening();
            Debug.Log("TMP Essential Resources was imported successfully.");
        }

        private static void OnImportFailed(string packageName, string errorMessage)
        {
            if (packageName != essentialsName) return;
            StopListening();
            Debug.LogWarning("BluWizard LABS failed to auto-import " + essentialsName + ": " + errorMessage + "\nImport it manually from Window > TextMeshPro > Import TMP Essential Resources.");
        }

        private static void StopListening()
        {
            AssetDatabase.importPackageCompleted -= OnImportCompleted;
            AssetDatabase.importPackageFailed -= OnImportFailed;
        }
    }
}
