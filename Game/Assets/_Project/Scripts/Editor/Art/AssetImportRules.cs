using System.IO;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Art
{
    /// <summary>Import settings by naming convention (docs/standards/ART.md): _Normal, _Mask, HDR_, HDRCube_, foliage alpha, models.</summary>
    public sealed class AssetImportRules : AssetPostprocessor
    {
        const float CrispLeaves = -0.7f; // leaves stay leaves a little further off, and do not run into one even green

        const string Root = "Assets/_Project/";

        /// <summary>Raise this with every change to a rule. Unity keeps earlier import results, here and on the build server, until it changes.</summary>
        public override uint GetVersion() => 13;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal))
            {
                return;
            }

            Apply((TextureImporter)assetImporter, assetPath);
        }

        static bool Apply(TextureImporter ti, string path)
        {
            string n = Path.GetFileNameWithoutExtension(path);
            bool changed = false;
            if (n.EndsWith("_Normal", StringComparison.Ordinal) && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                changed = true;
            }
            if (n.EndsWith("_Mask", StringComparison.Ordinal) && ti.sRGBTexture)
            {
                ti.sRGBTexture = false;
                changed = true;
            }
            if (n.StartsWith("HDRCube_", StringComparison.Ordinal) && ti.textureShape != TextureImporterShape.TextureCube)
            {
                ti.textureShape = TextureImporterShape.TextureCube;
                ti.maxTextureSize = 512;
                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                s.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
                s.cubemapConvolution = TextureImporterCubemapConvolution.Specular;
                ti.SetTextureSettings(s);
                changed = true;
            }
            changed = PicturesOfTheirOwn(ti, n, changed); // which way each leaf faces, and how deep it lies
            bool foliage =
                (path.Contains("/Vegetation/") && n.EndsWith("_Albedo", StringComparison.Ordinal))
                || n.EndsWith("_Far_Colour", StringComparison.Ordinal);
            if (foliage && (!ti.mipMapsPreserveCoverage || !Mathf.Approximately(ti.mipMapBias, CrispLeaves)))
            {
                ti.alphaIsTransparency = true;
                ti.mipMapsPreserveCoverage = true;
                ti.mipMapBias = CrispLeaves;
                ti.alphaTestReferenceValue = 0.35f;
                ti.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }
            // Only as much of a picture is kept in memory as is seen of it: the finest step only of what is near.
            if (path.Contains("/Art/") && !ti.streamingMipmaps && ti.textureShape == TextureImporterShape.Texture2D && ti.mipmapEnabled)
            {
                ti.streamingMipmaps = true;
                changed = true;
            }
            return changed;
        }

        static bool PicturesOfTheirOwn(TextureImporter ti, string n, bool changed)
        {
            if (n.StartsWith("T_FX_", StringComparison.Ordinal) && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp))
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }
            if (n == "T_Leaves_Idukki_Albedo" && ti.maxTextureSize != 4096)
            {
                ti.maxTextureSize = 4096;
                ti.anisoLevel = 2;
                changed = true;
            } // the leaves of every tree are on this one picture
            if (n == "T_Shop_Things_Albedo" && ti.maxTextureSize != 4096)
            {
                ti.maxTextureSize = 4096;
                ti.anisoLevel = 4;
                changed = true;
            } // everything in every shop is on this one picture
            if (n.StartsWith("T_Sign_", StringComparison.Ordinal) && ti.anisoLevel != 8)
            {
                ti.anisoLevel = 8;
                ti.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            } // read from the road, at a slant
            if (n.StartsWith("HDR_", StringComparison.Ordinal) && ti.maxTextureSize != 4096)
            {
                ti.maxTextureSize = 4096;
                ti.wrapModeU = TextureWrapMode.Repeat;
                ti.wrapModeV = TextureWrapMode.Clamp;
                changed = true;
            }
            if (n.EndsWith("_Far_Facing", StringComparison.Ordinal) && (ti.sRGBTexture || ti.wrapMode != TextureWrapMode.Clamp))
            {
                ti.sRGBTexture = false;
                ti.alphaIsTransparency = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                changed = true;
            }

            return changed;
        }

        // Vehicle recordings are mixed sample by sample in code (Vehicles/VehicleSoundSampler), so they have to be readable in memory;
        // nature recordings are many, long and played one or two at a time, so they stay compressed.
        void OnPreprocessAudio()
        {
            bool vehicle = assetPath.StartsWith(Root + "Audio/Vehicles/", StringComparison.Ordinal);
            bool nature = assetPath.StartsWith(Root + "Audio/Nature/", StringComparison.Ordinal);
            bool effect = assetPath.StartsWith(Root + "Audio/Effects/", StringComparison.Ordinal);
            if (!vehicle && !nature && !effect)
            {
                return;
            }

            var ai = (AudioImporter)assetImporter;
            ai.forceToMono = true;
            ai.loadInBackground = false;
            ai.ambisonic = false;
            var normalise = new SerializedObject(ai);
            normalise.FindProperty("m_Normalize").boolValue = false;
            normalise.ApplyModifiedPropertiesWithoutUndo(); // the levels in the files are deliberate
            AudioImporterSampleSettings s = ai.defaultSampleSettings;
            s.loadType = vehicle || effect ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.75f;
            s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            s.preloadAudioData = true;
            ai.defaultSampleSettings = s;
        }

        // Each simpler shape has half the triangles of the last. Beyond the third a bus loses its roof and a jeep its sides: parts of it came and went as one
        // rode towards it (P-0107).
        public const int LastWholeShape = 3;
        public const int LastWheel = 5; // round and of one piece: it bears more

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal))
            {
                return;
            }

            var mi = (ModelImporter)assetImporter;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importBlendShapes = assetPath.Contains("/Characters/") && !assetPath.Contains("/Animations/"); // faces that blink and speak (People/Face)
            mi.importNormals = ModelImporterNormals.Import;
            // vehicles are dented at run time (VehicleDamage)
            mi.isReadable = assetPath.Contains("/Vehicles/") || (assetPath.Contains("/Characters/") && !assetPath.Contains("/Animations/"));
            // Simpler shapes of itself for further off (Unity's Mesh LOD): a hundred people in the town were 650,000 triangles. Everything new has them without
            // being named here; not the plants, which have such shapes from Blender, nor a movement, whose body is not used.
            mi.generateMeshLods = !assetPath.Contains("/Animations/") && !assetPath.Contains("/Vegetation/");
            if (!assetPath.Contains("/Characters/"))
            {
                mi.maximumMeshLod = assetPath.Contains("Wheel") ? LastWheel : LastWholeShape;
            }

            if (assetPath.Contains("/Animals/Mugger/"))
            {
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                mi.optimizeGameObjects = false;
                return;
            } // moved bone by bone in code (Animals/Crocodile)
            if (!assetPath.Contains("/Characters/"))
            {
                mi.animationType = ModelImporterAnimationType.None;
                return;
            }
            // People: Unity's Humanoid, so a clip made for one character plays on any other. The captured movement is put on the
            // character's own skeleton in Blender (Tools/blender/make_human_anims.py); Unity is not asked to carry it across skeletons.
            AsAPerson(mi);
            MeasuredAgainstTheMan(mi);
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importAnimation = assetPath.Contains("/Animations/");
        }

        void MeasuredAgainstTheMan(ModelImporter mi)
        {
            if (assetPath.Contains("/Animations/"))
            {
                // A clip is measured against the character's own avatar. Left to itself Unity guesses a neutral pose for every file, and guesses
                // differently each time: one clip had the right foot turned on its side, and all had the feet in the air.
                string folder = assetPath.Substring(0, assetPath.IndexOf("/Animations/", StringComparison.Ordinal)),
                    name = Path.GetFileName(folder),
                    character = folder + "/SM_Character_" + name + ".fbx";
                mi.preserveHierarchy = true; // a file holding one skeleton would otherwise lose its top node and no longer match the character's
                context.DependsOnArtifact(character);
                Avatar avatar = null;
                foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(character))
                {
                    if (part is Avatar a)
                    {
                        avatar = a;
                    }
                }

                if (avatar)
                {
                    mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                    mi.sourceAvatar = avatar;
                }
            }
        }

        static void AsAPerson(ModelImporter mi)
        {
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.optimizeGameObjects = false;
            // The character and its clips are exported from Blender with the same settings and hold the same skeleton, and are
            // imported the same way here.
            mi.bakeAxisConversion = false;
            // Work the bone mapping out afresh on every import. A mapping kept from an earlier skeleton names bones the file no
            // longer has, and the avatar then fails to build ("Transform 'Hips' for human bone 'Hips' not found").
            mi.autoGenerateAvatarMappingIfUnspecified = true;
            HumanDescription none = mi.humanDescription;
            none.human = System.Array.Empty<HumanBone>();
            none.skeleton = System.Array.Empty<SkeletonBone>();
            mi.humanDescription = none;
        }

        // Of a licensed movement, the pictures (30 a second) that are used: not the waiting before a blow, nor the standing about after it. Seen in
        // CharacterPreview.Clips.
        static readonly System.Collections.Generic.Dictionary<string, (int from, int to)> Kept = new System.Collections.Generic.Dictionary<
            string,
            (int from, int to)
        >
        {
            ["HitHead"] = (2, 38),
            ["HitHeadLeft"] = (3, 42),
            ["HitHeadRight"] = (3, 44),
            ["HitRight"] = (2, 44),
            ["HitBelly"] = (3, 38),
            ["HitBellyHard"] = (4, 78),
            ["Jump"] = (25, 43),
            ["Leap"] = (2, 21),
            ["JumpLand"] = (43, 68),
            ["FallLeg"] = (18, 62),
            ["FallBack"] = (24, 86),
            ["FallForward"] = (30, 108),
            ["Thrown"] = (2, 80),
            ["ThrownForward"] = (50, 86),
            ["DieThrown"] = (2, 80),
            ["DieBack"] = (4, 62),
            ["DieForward"] = (8, 66),
            ["RiseBack"] = (72, 186),
            ["RiseFront"] = (62, 194),
        };
        static readonly string[] searchInFolders = new[] { "Assets/_Project" };

        // A clip is named after its file (ANIM_Human_Walk -> Walk). Everything loops and has its heading and height baked into the pose;
        // forward travel is left as root motion, which the game ignores, so walking and running play on the spot and the game moves the body.
        /// <summary>Things done once play through and stop. A climb's rise belongs to the game, which knows how high the wall is.</summary>
        static bool PlaysOnce(string name) =>
            name
                is "Jump"
                    or "Leap"
                    or "JumpLand"
                    or "JumpStart"
                    or "Land"
                    or "Roll"
                    or "Climb"
                    or "FlipStart"
                    or "FlipLand"
                    or "SlashA"
                    or "SlashB"
                    or "SlashC"
                    or "Death"
                    or "Struck"
                    or "Punch"
                    or "Jab"
                    or "Reel"
                    or "Drink"
                    or "Hand"
                    or "Pick"
                    or "Rise"
                    or "SwimOut"
                    or "Dive"
            || name.StartsWith("Thrown", StringComparison.Ordinal)
            || name.StartsWith("Hit", StringComparison.Ordinal)
            || name.StartsWith("Die", StringComparison.Ordinal)
            || name.StartsWith("Rise", StringComparison.Ordinal)
            || (name.StartsWith("Fall", StringComparison.Ordinal) && name != "Fall");

        void OnPreprocessAnimation()
        {
            if (
                !assetPath.StartsWith(Root, StringComparison.Ordinal)
                || !assetPath.Contains("/Characters/")
                || !assetPath.Contains("/Animations/")
            )
            {
                return;
            }

            var mi = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = mi.defaultClipAnimations;
            if (clips.Length == 0)
            {
                return;
            }

            string name = Path.GetFileNameWithoutExtension(assetPath);
            name = name.Substring(name.LastIndexOf('_') + 1);
            ModelImporterClipAnimation clip = clips[0];
            clip.name = name;
            RootAndLoop(name, clip, PlaysOnce(name)); // who sweeps steps about on his place
            // A licensed movement (docs/CHARACTERS.md) was made for another game's water line: lifted until his head lies where ours does
            // (measured with CharacterPreview.Clips, which prints the head's height beside the water's). Mixamo's swim is a swim under water,
            // a quarter of a metre deeper than a man swims at the surface; its treading man crouches a little.
            // (Unity's "level" counts downward: a negative number lifts him.)
            CutLicensed(name, clip);
            mi.clipAnimations = new[] { clip };
        }

        static void RootAndLoop(string name, ModelImporterClipAnimation clip, bool once)
        {
            clip.loopTime = !once;
            clip.loopPose = !once;
            clip.lockRootRotation = true;
            clip.keepOriginalOrientation = false;
            // a dive's rise and fall are the game's too: he is thrown by the jump, not by the clip clip.keepOriginalPositionY = true; clip.heightFromFeet =
            // false;
            clip.lockRootHeightY = name is not ("Climb" or "Dive" or "Jump" or "Leap");
            bool steps = name == "Sweep";
            clip.lockRootPositionXZ = steps;
            clip.keepOriginalPositionXZ = steps;
        }

        void CutLicensed(string name, ModelImporterClipAnimation clip)
        {
            if (assetPath.Contains("/Licensed/"))
            {
                clip.heightOffset =
                    name == "SwimUnder" ? -0.22f
                    : name == "Tread" ? -0.08f
                    : name == "Swim" ? -0.28f
                    : 0f;
            }
            // The breast stroke of the man under water, at the surface: both his legs do the same. "Swimming To Edge" was taken first, and in its one stroke he
            // already lifts his left foot 40 cm over his hips to climb out (P-0137). One stroke is 62 pictures.
            if (assetPath.Contains("/Licensed/") && name == "Swim")
            {
                clip.firstFrame = 1f;
                clip.lastFrame = 63f;
            }
            // The rest of that clip: he comes upright at the edge. And of "Run To Dive" the leap alone: the run before it is the game's own.
            if (assetPath.Contains("/Licensed/") && name == "SwimOut")
            {
                clip.firstFrame = 42f;
                clip.lastFrame = 96f;
                clip.heightOffset = 0.33f;
            }
            // Only the moment he is stretched out level: the game turns him as he flies (OpenWorld.Rules.Water.HeadFirst), so the clip must not.
            // With its rise left to the game the pose lies about his middle; lifted so that middle is where the game turns him (0.95 m over his feet).
            if (assetPath.Contains("/Licensed/") && name == "Dive")
            {
                clip.firstFrame = 17f;
                clip.lastFrame = 20f;
                clip.heightOffset = -0.95f;
            }
            if (assetPath.Contains("/Licensed/") && Kept.TryGetValue(name, out (int from, int to) part))
            {
                clip.firstFrame = part.from;
                clip.lastFrame = part.to;
            }
        }

        /// <summary>Re-imports any texture whose settings do not match the rules (covers assets imported before this class compiled).</summary>
        public static void EnsureAll()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture", searchInFolders))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is TextureImporter ti && Apply(ti, path))
                {
                    ti.SaveAndReimport();
                }
            }
        }
    }
}
