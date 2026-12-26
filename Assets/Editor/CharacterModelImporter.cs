using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FetterHBD.Editor
{
    public sealed class CharacterModelImporter : AssetPostprocessor
    {
        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/Characters/Resources/FBX/", StringComparison.Ordinal))
            {
                return;
            }

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
        }

        [MenuItem("Tools/Fetter/Validate character rigs")]
        public static void ValidateCharacterRigs()
        {
            var guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Characters/Resources/FBX" });
            var failures = 0;
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path)
                    .OfType<Avatar>()
                    .FirstOrDefault();

                if (model == null || avatar == null || !avatar.isValid || !avatar.isHuman)
                {
                    Debug.LogError($"Character rig is not a valid Humanoid Avatar: {path}");
                    failures++;
                }
                else
                {
                    Debug.Log($"Validated Humanoid Avatar: {path}");
                }
            }

            if (guids.Length != 5 || failures > 0)
            {
                throw new InvalidOperationException(
                    $"Expected five valid Humanoid Avatars; found {guids.Length} models and {failures} failures.");
            }
        }

        public static void ValidateCharacterRigsAndExit()
        {
            try
            {
                ValidateCharacterRigs();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
