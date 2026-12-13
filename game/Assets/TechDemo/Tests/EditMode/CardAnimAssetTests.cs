using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using PatrickGamedev.Core.Animation;
using TechDemo.Editor;
using UnityEditor;
using UnityEngine;

namespace TechDemo.Tests
{
    public class CardAnimAssetTests
    {
        private const string ResourcesRoot = "Assets/TechDemo/Resources/";

        [Test]
        public void AnimImport_AtlasPaths_TakeOnlyPngsDirectlyInTheAnimFolder()
        {
            Assert.IsTrue(CardAnimImport.Handles(CardAnimImport.Folder + "templar_walk.png"));
            Assert.IsTrue(CardAnimImport.Handles(CardAnimImport.Folder + "templar_walk.PNG"));
            Assert.IsFalse(CardAnimImport.Handles(CardAnimImport.Folder + "old/templar_walk.png"));
            Assert.IsFalse(CardAnimImport.Handles(CardAnimImport.Folder + "templar_walk.json"));
            Assert.IsFalse(CardAnimImport.Handles(ResourcesRoot + DemoPaths.Characters + "templar.png"));
            Assert.IsFalse(CardAnimImport.Handles(null));
        }

        [Test]
        public void AnimImport_EveryAtlas_ImportsAsAClampedCutoutWithoutMips()
        {
            foreach (var path in AtlasPaths())
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsNotNull(importer, path);
                Assert.IsNotNull(atlas, path);
                Assert.IsFalse(importer.mipmapEnabled, path + " mipmaps");
                Assert.AreEqual(1, atlas.mipmapCount, path + " has mips, so far cards read the cells beside theirs");
                Assert.IsTrue(importer.sRGBTexture, path + " sRGB");
                Assert.IsTrue(importer.alphaIsTransparency, path + " alpha is transparency");
                Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode, path);
                Assert.AreEqual(FilterMode.Bilinear, importer.filterMode, path);
                Assert.AreEqual(CardAnimImport.MaxSize, importer.maxTextureSize, path);
                Assert.AreEqual(TextureImporterCompression.Compressed, importer.textureCompression, path);
            }
        }

        [Test]
        public void AnimClips_EveryAtlas_IsNamedForAKindAndAClip()
        {
            foreach (var path in AtlasPaths())
            {
                Assert.IsTrue(KnownClip(Path.GetFileNameWithoutExtension(path)), path + " matches no <kind>_<idle|walk|attack|bound> name, so no card loads it");
            }
        }

        [Test]
        public void AnimClips_EveryAtlas_HasAJsonFramedLikeItsCard()
        {
            foreach (var path in AtlasPaths())
            {
                var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(Path.ChangeExtension(path, ".json"));
                Assert.IsNotNull(atlas, path);
                Assert.IsNotNull(json, path + " has no json beside it");
                Assert.IsTrue(AtlasClip.TryParse(json.text, out var clip, out var error), path + " has a json the cards cannot read: " + error);
                var card = AssetDatabase.LoadAssetAtPath<Texture2D>(CardPath(Path.GetFileNameWithoutExtension(path)));
                Assert.IsNotNull(card, path + " has no card art");
                float framedAspect = AtlasFrames.FramedAspect(atlas.width, atlas.height, clip.Cols, clip.Rows, clip.CardRect);
                float cardAspect = (float)card.width / card.height;
                Assert.AreEqual(cardAspect, framedAspect, cardAspect * 0.05f, path + " frames the card at another aspect than the card art");
            }
        }

        [Test]
        public void AnimClips_DemoKinds_HaveTheirAtlases()
        {
            var stems = new HashSet<string>();
            foreach (var path in AtlasPaths())
            {
                stems.Add(DemoPaths.Anim + Path.GetFileNameWithoutExtension(path));
            }
            Assert.IsNotEmpty(stems, "the Anim folder has no atlases, so every card would stand still");
            foreach (UnitKind kind in Enum.GetValues(typeof(UnitKind)))
            {
                Assert.IsTrue(stems.Contains(DemoPaths.AnimClip(kind, CardClipLibrary.IdleName)), kind + " has no idle atlas");
                Assert.IsTrue(stems.Contains(DemoPaths.AnimClip(kind, CardClipLibrary.WalkName)), kind + " has no walk atlas");
            }
            foreach (UnitKind kind in Enum.GetValues(typeof(UnitKind)))
            {
                if (kind == UnitKind.Aldea)
                {
                    continue;
                }
                Assert.IsTrue(stems.Contains(DemoPaths.AnimClip(kind, CardClipLibrary.AttackName)), kind + " has no attack atlas, so it strikes on its idle cell");
            }
        }

        [Test]
        public void AnimClips_AttackAtlases_ReadAsStrikeClips()
        {
            foreach (UnitKind kind in Enum.GetValues(typeof(UnitKind)))
            {
                if (kind == UnitKind.Aldea)
                {
                    continue;
                }
                var path = ResourcesRoot + DemoPaths.AnimClip(kind, CardClipLibrary.AttackName);
                var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path + ".png");
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(path + ".json");
                Assert.IsNotNull(atlas, path + ".png is missing or an unpulled LFS pointer");
                Assert.IsNotNull(json, path + ".json is missing");
                Assert.Greater(atlas.width, 64, path + " is too small to be an atlas");
                Assert.IsTrue(AtlasClip.TryParse(json.text, out var clip, out var error), path + " has a json the cards cannot read: " + error);
                Assert.AreEqual(AtlasClipMode.OneShot, clip.Mode, path + " is not marked as a one-shot");
                Assert.Greater(clip.Frames, 2, path + " has too few frames to strike");
                Assert.Greater(clip.PeakFrame, 0, path + " lands its blow on the first frame");
            }
        }

        [Test]
        public void CommanderAttack_PeakCell_ShowsHisFrontAndAWideBlade()
        {
            var attackStem = ResourcesRoot + DemoPaths.AnimClip(UnitKind.Commander, CardClipLibrary.AttackName);
            var idleStem = ResourcesRoot + DemoPaths.AnimClip(UnitKind.Commander, CardClipLibrary.IdleName);
            Assert.IsTrue(AtlasClip.TryParse(File.ReadAllText(attackStem + ".json"), out var attack, out var error), error);
            Assert.IsTrue(AtlasClip.TryParse(File.ReadAllText(idleStem + ".json"), out var idle, out error), error);
            var attackAtlas = LoadSource(attackStem + ".png");
            var idleAtlas = LoadSource(idleStem + ".png");
            try
            {
                var peak = attack.PeakFrame;
                var idleWidth = SilhouetteWidth(idleAtlas, idle, 0);
                var peakWidth = SilhouetteWidth(attackAtlas, attack, peak);
                Assert.Greater(idleWidth, 0.2f, "the idle cell is empty");
                Assert.GreaterOrEqual(peakWidth, idleWidth * 1.2f, "the strike's peak cell " + peak + " is no wider than his idle, so the blade does not clear the body");
                var front = TabardShare(attackAtlas, attack, 0);
                Assert.Greater(front, 0.02f, "the first strike cell shows no tabard to compare with");
                Assert.GreaterOrEqual(TabardShare(attackAtlas, attack, peak), front * 0.85f, "the strike's peak cell " + peak + " turns his back and cape to the camera");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(attackAtlas);
                UnityEngine.Object.DestroyImmediate(idleAtlas);
            }
        }

        private static Texture2D LoadSource(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), path + " is not a readable png");
            return texture;
        }

        private static Color32[] Cell(Texture2D atlas, AtlasClip clip, int frame, out int width, out int height)
        {
            width = atlas.width / clip.Cols;
            height = atlas.height / clip.Rows;
            var x = (frame % clip.Cols) * width;
            var y = atlas.height - (frame / clip.Cols + 1) * height;
            var pixels = atlas.GetPixels32();
            var cell = new Color32[width * height];
            for (var row = 0; row < height; row++)
            {
                Array.Copy(pixels, (y + row) * atlas.width + x, cell, row * width, width);
            }
            return cell;
        }

        private static float SilhouetteWidth(Texture2D atlas, AtlasClip clip, int frame)
        {
            var cell = Cell(atlas, clip, frame, out var width, out var height);
            var min = width;
            var max = -1;
            for (var row = 0; row < height; row++)
            {
                for (var column = 0; column < width; column++)
                {
                    if (cell[row * width + column].a > 128)
                    {
                        min = Mathf.Min(min, column);
                        max = Mathf.Max(max, column);
                    }
                }
            }
            return max < min ? 0f : (max - min + 1) / (float)width / Mathf.Max(0.01f, clip.CardRect.z);
        }

        private static float TabardShare(Texture2D atlas, AtlasClip clip, int frame)
        {
            var cell = Cell(atlas, clip, frame, out _, out _);
            var opaque = 0;
            var bright = 0;
            for (var i = 0; i < cell.Length; i++)
            {
                var pixel = cell[i];
                if (pixel.a < 128)
                {
                    continue;
                }
                opaque++;
                var luma = 0.299f * pixel.r + 0.587f * pixel.g + 0.114f * pixel.b;
                var spread = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b)) - Mathf.Min(pixel.r, Mathf.Min(pixel.g, pixel.b));
                if (luma > 150f && spread < 60)
                {
                    bright++;
                }
            }
            return bright / (float)Mathf.Max(1, opaque);
        }

        private static List<string> AtlasPaths()
        {
            var paths = new List<string>();
            var folder = CardAnimImport.Folder.TrimEnd('/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                return paths;
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (CardAnimImport.Handles(path))
                {
                    paths.Add(path);
                }
            }
            return paths;
        }

        private static bool KnownClip(string stem)
        {
            var names = new[] { CardClipLibrary.IdleName, CardClipLibrary.WalkName, CardClipLibrary.AttackName, CardClipLibrary.BoundName };
            foreach (UnitKind kind in Enum.GetValues(typeof(UnitKind)))
            {
                foreach (var name in names)
                {
                    if (DemoPaths.AnimClip(kind, name) == DemoPaths.Anim + stem)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static string CardPath(string stem)
        {
            int cut = stem.LastIndexOf('_');
            return ResourcesRoot + DemoPaths.Characters + (cut > 0 ? stem.Substring(0, cut) : stem) + ".png";
        }
    }
}
