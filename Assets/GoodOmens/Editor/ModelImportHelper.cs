using UnityEditor;
using UnityEngine;

namespace GoodOmens.EditorTools
{
    /// <summary>One-click import settings for Mixamo (or other) character and animation FBX files.</summary>
    public static class ModelImportHelper
    {
        [MenuItem("Good Omens/Make Selected FBX Humanoid + Looping", priority = 21)]
        static void MakeHumanoid()
        {
            int n = 0;
            foreach (var o in Selection.objects)
            {
                var path = AssetDatabase.GetAssetPath(o);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter imp)) continue;
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
                var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.loopTime = true;
                    c.loopPose = true;
                    c.lockRootRotation = true;
                    c.lockRootHeightY = true;
                    c.lockRootPositionXZ = true;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = true;
                    c.keepOriginalPositionXZ = true;
                }
                imp.clipAnimations = clips;
                imp.SaveAndReimport();
                n++;
            }
            Debug.Log(n > 0 ? $"Good Omens: set {n} model(s) to Humanoid with looping, in-place clips."
                            : "Good Omens: select one or more .fbx files in the Project window first.");
        }

        [MenuItem("Good Omens/Make Selected FBX Humanoid + Looping", true)]
        static bool Validate()
        {
            foreach (var o in Selection.objects)
                if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(o)) is ModelImporter) return true;
            return false;
        }
    }
}
