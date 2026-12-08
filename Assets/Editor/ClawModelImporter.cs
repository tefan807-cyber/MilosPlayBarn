using System;
using UnityEditor;

namespace PlayBarn
{
    internal sealed class ClawModelImporter : AssetPostprocessor
    {
        internal const string Path = "Assets/Resources/BarnArcade/Mascots/Claw/Claw.fbx";

        private void OnPreprocessModel()
        {
            if (assetPath != Path)
                return;

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                int delimiter = clip.takeName.LastIndexOf('|');
                clip.name = clip.takeName.Substring(delimiter + 1);
                clip.loopTime = !clip.name.Equals(ArcadeActorRig.ClawScare, StringComparison.Ordinal);
                clip.loopPose = clip.loopTime;
            }
            if (clips.Length > 0)
                importer.clipAnimations = clips;
        }
    }
}
