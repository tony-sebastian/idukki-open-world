using System.IO;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Art
{
    /// <summary>Import settings by naming convention (docs/standards/ART.md): _Normal, _Mask, HDR_, HDRCube_, foliage alpha, models.</summary>
    public sealed class AssetImportRules : AssetPostprocessor
    {
        const string Root = "Assets/_Project/";

        /// <summary>Raise this with every change to a rule. Unity keeps earlier import results, here and on the build server, until it changes.</summary>
        public override uint GetVersion() => 9;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            Apply((TextureImporter)assetImporter, assetPath);
        }

        static bool Apply(TextureImporter ti, string path)
        {
            string n = Path.GetFileNameWithoutExtension(path); bool changed = false;
            if (n.EndsWith("_Normal") && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; changed = true; }
            if (n.EndsWith("_Mask") && ti.sRGBTexture) { ti.sRGBTexture = false; changed = true; }
            if (n.StartsWith("HDRCube_") && ti.textureShape != TextureImporterShape.TextureCube)
            {
                ti.textureShape = TextureImporterShape.TextureCube; ti.maxTextureSize = 512;
                var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
                s.generateCubemap = TextureImporterGenerateCubemap.Cylindrical; s.cubemapConvolution = TextureImporterCubemapConvolution.Specular; ti.SetTextureSettings(s); changed = true;
            }
            if (n.StartsWith("T_FX_") && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp)) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; changed = true; }
            if (n == "T_Leaves_Idukki_Albedo" && ti.maxTextureSize != 4096) { ti.maxTextureSize = 4096; ti.anisoLevel = 2; changed = true; }          // the leaves of every tree are on this one picture
            if (n == "T_Shop_Things_Albedo" && ti.maxTextureSize != 4096) { ti.maxTextureSize = 4096; ti.anisoLevel = 4; changed = true; }          // everything in every shop is on this one picture
            if (n.StartsWith("T_Sign_") && ti.anisoLevel != 8) { ti.anisoLevel = 8; ti.wrapMode = TextureWrapMode.Clamp; changed = true; }          // read from the road, at a slant
            if (n.StartsWith("HDR_") && ti.maxTextureSize != 4096) { ti.maxTextureSize = 4096; ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp; changed = true; }
            if (n.EndsWith("_Far_Facing") && (ti.sRGBTexture || ti.wrapMode != TextureWrapMode.Clamp)) { ti.sRGBTexture = false; ti.alphaIsTransparency = false; ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.CompressedHQ; changed = true; }          // which way each leaf faces, and how deep it lies
            bool foliage = (path.Contains("/Vegetation/") && n.EndsWith("_Albedo")) || n.EndsWith("_Far_Colour");
            if (foliage && !ti.mipMapsPreserveCoverage)
            {
                ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.35f; ti.wrapMode = TextureWrapMode.Clamp; changed = true;
            }
            // Only as much of a picture is kept in memory as is seen of it: the finest step only of what is near.
            if (path.Contains("/Art/") && !ti.streamingMipmaps && ti.textureShape == TextureImporterShape.Texture2D && ti.mipmapEnabled) { ti.streamingMipmaps = true; changed = true; }
            return changed;
        }

        // Vehicle recordings are mixed sample by sample in code (Audio/VehicleSoundSampler), so they have to be readable in memory;
        // nature recordings are many, long and played one or two at a time, so they stay compressed.
        void OnPreprocessAudio()
        {
            bool vehicle = assetPath.StartsWith(Root + "Audio/Vehicles/"), nature = assetPath.StartsWith(Root + "Audio/Nature/"), effect = assetPath.StartsWith(Root + "Audio/Effects/"); if (!vehicle && !nature && !effect) return;
            var ai = (AudioImporter)assetImporter; ai.forceToMono = true; ai.loadInBackground = false; ai.ambisonic = false;
            var normalise = new SerializedObject(ai); normalise.FindProperty("m_Normalize").boolValue = false; normalise.ApplyModifiedPropertiesWithoutUndo();        // the levels in the files are deliberate
            AudioImporterSampleSettings s = ai.defaultSampleSettings; s.loadType = vehicle || effect ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.75f; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = true; ai.defaultSampleSettings = s;
        }

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter; mi.importCameras = false; mi.importLights = false; mi.importBlendShapes = assetPath.Contains("/Characters/") && !assetPath.Contains("/Animations/");        // faces that blink and speak (People/Face)
            mi.importNormals = ModelImporterNormals.Import; mi.isReadable = assetPath.Contains("/Vehicles/") || (assetPath.Contains("/Characters/") && !assetPath.Contains("/Animations/"));        // vehicles are dented at run time (VehicleDamage)
            // People and vehicles each carry simpler shapes of themselves for further off (Unity's Mesh LOD): a hundred people in the town were 650,000 triangles.
            // Not the player, who is always near, nor what has such shapes from Blender: plants, houses, the jeep.
            mi.generateMeshLods = (assetPath.Contains("/Characters/") && !assetPath.Contains("SM_Character_Human_A") && !assetPath.Contains("/Animations/")) || assetPath.Contains("/Animals/") || (assetPath.Contains("/Vehicles/") && !assetPath.Contains("/Vehicles/Jeep/"));
            if (assetPath.Contains("/Animals/Mugger/")) { mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar; mi.optimizeGameObjects = false; return; }          // moved bone by bone in code (Animals/Crocodile)
            if (!assetPath.Contains("/Characters/")) { mi.animationType = ModelImporterAnimationType.None; return; }
            // People: Unity's Humanoid, so a clip made for one character plays on any other. The captured movement is put on the
            // character's own skeleton in Blender (Tools/blender/make_human_anims.py); Unity is not asked to carry it across skeletons.
            mi.animationType = ModelImporterAnimationType.Human; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; mi.optimizeGameObjects = false;
            // The character and its clips are exported from Blender with the same settings and hold the same skeleton, and are
            // imported the same way here.
            mi.bakeAxisConversion = false;
            // Work the bone mapping out afresh on every import. A mapping kept from an earlier skeleton names bones the file no
            // longer has, and the avatar then fails to build ("Transform 'Hips' for human bone 'Hips' not found").
            mi.autoGenerateAvatarMappingIfUnspecified = true;
            HumanDescription none = mi.humanDescription; none.human = new HumanBone[0]; none.skeleton = new SkeletonBone[0]; mi.humanDescription = none;
            if (assetPath.Contains("/Animations/"))
            {
                // A clip is measured against the character's own avatar. Left to itself Unity guesses a neutral pose for every file, and guesses
                // differently each time: one clip had the right foot turned on its side, and all had the feet in the air.
                string folder = assetPath.Substring(0, assetPath.IndexOf("/Animations/")), name = Path.GetFileName(folder), character = folder + "/SM_Character_" + name + ".fbx";
                mi.preserveHierarchy = true;        // a file holding one skeleton would otherwise lose its top node and no longer match the character's
                context.DependsOnArtifact(character); Avatar avatar = null;
                foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(character)) if (part is Avatar a) avatar = a;
                if (avatar) { mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther; mi.sourceAvatar = avatar; }
            }
            mi.materialImportMode = ModelImporterMaterialImportMode.None; mi.importAnimation = assetPath.Contains("/Animations/");
        }

        // A clip is named after its file (ANIM_Human_Walk -> Walk). Everything loops and has its heading and height baked into the pose;
        // forward travel is left as root motion, which the game ignores, so walking and running play on the spot and the game moves the body.
        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Root) || !assetPath.Contains("/Characters/") || !assetPath.Contains("/Animations/")) return;
            var mi = (ModelImporter)assetImporter; ModelImporterClipAnimation[] clips = mi.defaultClipAnimations; if (clips.Length == 0) return;
            string name = Path.GetFileNameWithoutExtension(assetPath); name = name.Substring(name.LastIndexOf('_') + 1);
            ModelImporterClipAnimation clip = clips[0]; clip.name = name;
            // Things done once play through and stop. A climb's rise belongs to the game, which knows how high the wall is.
            bool once = name is "JumpStart" or "Land" or "Roll" or "Climb" or "FlipStart" or "FlipLand" or "SlashA" or "SlashB" or "SlashC" or "Death" or "Struck" or "Punch" or "Jab" or "Reel" or "Drink" or "Hand" or "Pick" or "Rise" or "SwimOut" or "Dive"; clip.loopTime = !once; clip.loopPose = !once;
            clip.lockRootRotation = true; clip.keepOriginalOrientation = false; clip.lockRootHeightY = name != "Climb" && name != "Dive";          // a dive's rise and fall are the game's too: he is thrown by the jump, not by the clip clip.keepOriginalPositionY = true; clip.heightFromFeet = false;
            bool steps = name == "Sweep"; clip.lockRootPositionXZ = steps; clip.keepOriginalPositionXZ = steps;          // who sweeps steps about on his place
            // A licensed movement (docs/CHARACTERS.md) was made for another game's water line: lifted until his head lies where ours does
            // (measured with CharacterPreview.Clips, which prints the head's height beside the water's). Mixamo's swim is a swim under water,
            // a quarter of a metre deeper than a man swims at the surface; its treading man crouches a little.
            // (Unity's "level" counts downward: a negative number lifts him.)
            if (assetPath.Contains("/Licensed/")) clip.heightOffset = name == "SwimUnder" ? -0.22f : name == "Tread" ? -0.08f : name == "Swim" ? 0.33f : 0f;
            // Mixamo's "Swimming To Edge" is one breast stroke and then a man arriving at a pool's edge: the stroke alone is kept, 1.4 s of it.
            if (assetPath.Contains("/Licensed/") && name == "Swim") { clip.firstFrame = 0f; clip.lastFrame = 42f; }
            // The rest of that clip: he comes upright at the edge. And of "Run To Dive" the leap alone: the run before it is the game's own.
            if (assetPath.Contains("/Licensed/") && name == "SwimOut") { clip.firstFrame = 42f; clip.lastFrame = 96f; clip.heightOffset = 0.33f; }
            // Only the moment he is stretched out level: the game turns him as he flies (Rules.Water.HeadFirst), so the clip must not.
            // With its rise left to the game the pose lies about his middle; lifted so that middle is where the game turns him (0.95 m over his feet).
            if (assetPath.Contains("/Licensed/") && name == "Dive") { clip.firstFrame = 17f; clip.lastFrame = 20f; clip.heightOffset = -0.95f; }
            mi.clipAnimations = new[] { clip };
        }

        /// <summary>Re-imports any texture whose settings do not match the rules (covers assets imported before this class compiled).</summary>
        public static void EnsureAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && Apply(ti, path)) ti.SaveAndReimport();
            }
            // People: Unity makes the plainer levels of the body itself (Mesh LOD) and takes the one that fits how large he is on the screen.
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Characters" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid); if (!path.Contains("/Animations/") && AssetImporter.GetAtPath(path) is ModelImporter mi && !mi.generateMeshLods) { mi.generateMeshLods = true; mi.SaveAndReimport(); }
            }
        }
    }
}
