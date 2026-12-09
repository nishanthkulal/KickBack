using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Presets;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Kickback.Editor
{
    /// <summary>Configures GDD import presets, 3x3 tileset slicing, 9-slicing, audio import, and 7 Sprite Atlases.</summary>
    public static class KickbackAssetImporter
    {
        public static void ApplyAllImportSettingsAndAtlases()
        {
            ConfigureSpritesInFolder("Assets/_Kickback/Art/Sprites/Pip", 128, 512);
            ConfigureSpritesInFolder("Assets/_Kickback/Art/Sprites/Shared", 128, 512);
            ConfigureSpritesInFolder("Assets/_Kickback/Art/Sprites/VFX", 128, 512);
            ConfigureSpritesInFolder("Assets/_Kickback/Art/Sprites/W1", 128, 512);
            ConfigureSpritesInFolder("Assets/_Kickback/Art/Sprites/W2", 128, 512);
            ConfigureSpritesInFolder("Assets/_Kickback/Art/Sprites/W3", 128, 512);
            ConfigureUiSprites();
            ConfigureBackgrounds();
            ConfigureAudio();

            AssetDatabase.Refresh();
            SavePresets();
            BuildSpriteAtlases();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureSpritesInFolder(string folder, int ppu, int maxSize)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string file in Directory.GetFiles(folder, "*.png"))
            {
                string path = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                string name = Path.GetFileNameWithoutExtension(path);
                bool isTileset3x3 = name.StartsWith("tiles_w");
                bool isFullRect = isTileset3x3 || name.StartsWith("spr_lava_");
                bool isWreck = name == "spr_pip_wreck_parts";

                imp.textureType = TextureImporterType.Sprite;
                imp.spritePixelsPerUnit = ppu;
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.maxTextureSize = maxSize;
                imp.crunchedCompression = false;

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = isFullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
                settings.spriteExtrude = isTileset3x3 ? 0u : 2u;

                if (isTileset3x3)
                {
                    imp.spriteImportMode = SpriteImportMode.Multiple;
                    var rects = new List<SpriteMetaData>();
                    for (int row = 0; row < 3; row++)
                    {
                        for (int col = 0; col < 3; col++)
                        {
                            // Unity y=0 is bottom
                            int y = (2 - row) * 128;
                            int x = col * 128;
                            rects.Add(new SpriteMetaData
                            {
                                name = $"{name}_{row}_{col}",
                                rect = new Rect(x, y, 128, 128),
                                alignment = (int)SpriteAlignment.Center,
                                pivot = new Vector2(0.5f, 0.5f)
                            });
                        }
                    }
                    imp.spritesheet = rects.ToArray();
                }
                else if (isWreck)
                {
                    imp.spriteImportMode = SpriteImportMode.Multiple;
                    var rects = new List<SpriteMetaData>();
                    for (int i = 0; i < 5; i++)
                    {
                        rects.Add(new SpriteMetaData
                        {
                            name = $"{name}_{i}",
                            rect = new Rect(i * 128, 0, 128, 128),
                            alignment = (int)SpriteAlignment.Center,
                            pivot = new Vector2(0.5f, 0.5f)
                        });
                    }
                    imp.spritesheet = rects.ToArray();
                }
                else
                {
                    imp.spriteImportMode = SpriteImportMode.Single;
                    if (name == "spr_cannon" || name == "spr_cannon_gold")
                    {
                        settings.spriteAlignment = (int)SpriteAlignment.Custom;
                        settings.spritePivot = new Vector2(0.30f, 0.50f);
                    }
                    else if (name.StartsWith("spr_pip_idle") || name.StartsWith("spr_pip_walk") || name == "spr_pip_land")
                    {
                        settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                        settings.spritePivot = new Vector2(0.5f, 0f);
                    }
                    else
                    {
                        settings.spriteAlignment = (int)SpriteAlignment.Center;
                        settings.spritePivot = new Vector2(0.5f, 0.5f);
                    }
                }

                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureUiSprites()
        {
            string folder = "Assets/_Kickback/Art/Sprites/UI";
            if (!Directory.Exists(folder)) return;
            foreach (string file in Directory.GetFiles(folder, "*.png"))
            {
                string path = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                string name = Path.GetFileNameWithoutExtension(path);
                bool isLargeUi = name == "ui_title_bg" || name.StartsWith("ui_world_banner");

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = isLargeUi ? 100f : 128f;
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = name != "ui_title_bg";
                imp.maxTextureSize = isLargeUi ? 2048 : 512;
                imp.textureCompression = isLargeUi ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteExtrude = isLargeUi ? 0u : 2u;
                imp.SetTextureSettings(settings);

                if (name == "ui_panel") imp.spriteBorder = new Vector4(48, 48, 48, 48);
                else if (name == "ui_button_primary" || name == "ui_button_secondary") imp.spriteBorder = new Vector4(32, 24, 32, 24);
                else if (name == "ui_level_tile" || name == "ui_stamp_frame") imp.spriteBorder = new Vector4(40, 40, 40, 40);

                imp.SaveAndReimport();
            }
        }

        private static void ConfigureBackgrounds()
        {
            string folder = "Assets/_Kickback/Art/Backgrounds";
            if (!Directory.Exists(folder)) return;
            foreach (string file in Directory.GetFiles(folder, "*.png"))
            {
                string path = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;

                string name = Path.GetFileNameWithoutExtension(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 128f;
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = name.EndsWith("_mid");
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.crunchedCompression = true;
                imp.compressionQuality = 75;

                var settings = new TextureImporterSettings();
                imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteExtrude = 0u;
                imp.SetTextureSettings(settings);
                imp.SaveAndReimport();
            }
        }

        private static void ConfigureAudio()
        {
            ConfigureAudioFolder("Assets/_Kickback/Audio/SFX", AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.PCM, 1.0f);
            ConfigureAudioFolder("Assets/_Kickback/Audio/Music", AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.7f);
        }

        private static void ConfigureAudioFolder(string folder, AudioClipLoadType loadType, AudioCompressionFormat format, float quality)
        {
            if (!Directory.Exists(folder)) return;
            foreach (string file in Directory.GetFiles(folder, "*.wav"))
            {
                string path = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                var s = imp.defaultSampleSettings;
                s.loadType = loadType;
                s.compressionFormat = format;
                s.quality = quality;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
            }
        }

        private static void SavePresets()
        {
            CreatePresetFromAsset("Assets/_Kickback/Art/Sprites/Pip/spr_pip_idle_01.png", "Assets/_Kickback/Settings/Presets/Sprites.preset");
            CreatePresetFromAsset("Assets/_Kickback/Art/Sprites/W1/tiles_w1_ground.png", "Assets/_Kickback/Settings/Presets/Tilesets.preset");
            CreatePresetFromAsset("Assets/_Kickback/Art/Backgrounds/bg_w1_far.png", "Assets/_Kickback/Settings/Presets/Backgrounds.preset");
            CreatePresetFromAsset("Assets/_Kickback/Art/Sprites/UI/ui_title_bg.png", "Assets/_Kickback/Settings/Presets/TitleAndBanners.preset");
        }

        private static void CreatePresetFromAsset(string assetPath, string presetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null) return;
            var preset = new Preset(importer);
            if (File.Exists(presetPath)) AssetDatabase.DeleteAsset(presetPath);
            AssetDatabase.CreateAsset(preset, presetPath);
        }

        private static void BuildSpriteAtlases()
        {
            CreateAtlas("Atlas_Pip", "Assets/_Kickback/Art/Sprites/Pip", 1024);
            CreateAtlas("Atlas_Shared", "Assets/_Kickback/Art/Sprites/Shared", 1024);
            CreateAtlas("Atlas_W1", "Assets/_Kickback/Art/Sprites/W1", 1024);
            CreateAtlas("Atlas_W2", "Assets/_Kickback/Art/Sprites/W2", 1024);
            CreateAtlas("Atlas_W3", "Assets/_Kickback/Art/Sprites/W3", 1024);
            CreateAtlas("Atlas_VFX", "Assets/_Kickback/Art/Sprites/VFX", 1024);
            CreateAtlas("Atlas_UI", "Assets/_Kickback/Art/Sprites/UI", 2048, excludeLargeUi: true);
        }

        private static void CreateAtlas(string atlasName, string folderPath, int maxSize, bool excludeLargeUi = false)
        {
            string atlasPath = $"Assets/_Kickback/Art/Atlases/{atlasName}.spriteatlasv2";
            var atlas = new SpriteAtlasAsset();
            atlas.SetIncludeInBuild(true);

            var packing = new SpriteAtlasPackingSettings
            {
                enableRotation = false,
                enableTightPacking = false,
                padding = 4
            };
            atlas.SetPackingSettings(packing);

            var tex = new SpriteAtlasTextureSettings
            {
                filterMode = FilterMode.Bilinear,
                generateMipMaps = false,
                sRGB = true
            };
            atlas.SetTextureSettings(tex);

            var win = new TextureImporterPlatformSettings
            {
                name = "Standalone",
                overridden = true,
                maxTextureSize = maxSize,
                format = TextureImporterFormat.BC7
            };
            atlas.SetPlatformSettings(win);

            var webgl = new TextureImporterPlatformSettings
            {
                name = "WebGL",
                overridden = true,
                maxTextureSize = maxSize,
                format = TextureImporterFormat.DXT5
            };
            atlas.SetPlatformSettings(webgl);

            var packables = new List<Object>();
            if (!excludeLargeUi)
            {
                var folderObj = AssetDatabase.LoadAssetAtPath<Object>(folderPath);
                if (folderObj != null) packables.Add(folderObj);
            }
            else if (Directory.Exists(folderPath))
            {
                foreach (string file in Directory.GetFiles(folderPath, "*.png"))
                {
                    string n = Path.GetFileNameWithoutExtension(file);
                    if (n == "ui_title_bg" || n.StartsWith("ui_world_banner")) continue;
                    var spr = AssetDatabase.LoadAssetAtPath<Sprite>(file.Replace("\\", "/"));
                    if (spr != null) packables.Add(spr);
                }
            }

            atlas.Add(packables.ToArray());
            SpriteAtlasAsset.Save(atlas, atlasPath);
        }
    }
}
