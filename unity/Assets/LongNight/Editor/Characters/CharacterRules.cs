#nullable enable
using System;
using UnityEditor;

namespace LongNight.Editor.Characters
{
    /// <summary>
    /// Import settings for characters and their clips. The motion system moves the bones itself, so the models come
    /// in without an avatar and with every bone exposed. World/FORMAT.md describes the files.
    /// </summary>
    public sealed class CharacterRules : AssetPostprocessor
    {
        public override uint GetVersion() => 3;

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(CharacterPaths.Models, StringComparison.Ordinal)) return;
            var m = (ModelImporter)assetImporter; bool clip = assetPath.StartsWith(CharacterPaths.Clips, StringComparison.Ordinal);
            m.globalScale = 1; m.useFileScale = true; m.useFileUnits = true; m.bakeAxisConversion = false;
            m.importCameras = false; m.importLights = false; m.importVisibility = false; m.importBlendShapes = false; m.preserveHierarchy = true; m.sortHierarchyByName = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.Generic; m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.optimizeGameObjects = false;
            m.importAnimation = clip;
            if (clip) { m.animationCompression = ModelImporterAnimationCompression.Off; m.resampleCurves = false; return; }
            m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.meshCompression = ModelImporterMeshCompression.Off; m.isReadable = false; m.weldVertices = true; m.indexFormat = ModelImporterIndexFormat.Auto;
            m.skinWeights = ModelImporterSkinWeights.Standard; m.addCollider = false; m.generateSecondaryUV = false;
        }
    }
}
