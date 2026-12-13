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
        public void GlowMask_ForAClipAtlas_HasNoMipsSoCellsDoNotBleed()
        {
            var clipMask = CardArt.MaskTexture("Clip Mask Test", new float[64], 8, 8, 0f, 0f, false);
            var cardMask = CardArt.MaskTexture("Card Mask Test", new float[64], 8, 8, 0f, 0f);
            try
            {
                Assert.AreEqual(1, clipMask.mipmapCount);
                Assert.Greater(cardMask.mipmapCount, 1);
            }
            finally
            {
                CardArt.Release(clipMask);
                CardArt.Release(cardMask);
            }
        }

        [Test]
        public void AnimImport_EveryAtlas_ImportsAsAClampedCutoutWithBoxMips()
        {
            foreach (var path in AtlasPaths())
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.IsNotNull(importer, path);
                Assert.IsNotNull(atlas, path);
                Assert.IsTrue(importer.mipmapEnabled, path + " has no mips, so its edges crawl when the camera moves");
                Assert.Greater(atlas.mipmapCount, 1, path + " imported without mips");
                Assert.AreEqual(TextureImporterMipFilter.BoxFilter, importer.mipmapFilter, path);
                Assert.IsTrue(importer.mipMapsPreserveCoverage, path + " loses its cutout coverage in the small mips");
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
                Assert.IsTrue(KnownClip(Path.GetFileNameWithoutExtension(path)), path + " matches no <kind>_<idle|walk|attack|bound|release> name, so no card loads it");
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
                if (!Strikes(kind))
                {
                    continue;
                }
                Assert.IsTrue(stems.Contains(DemoPaths.AnimClip(kind, CardClipLibrary.AttackName)), kind + " has no attack atlas, so it strikes on its idle cell");
            }
        }

        [Test]
        public void HeldClips_OnlyTheSurvivor_HasBoundAndReleaseAtlases()
        {
            var stems = new HashSet<string>();
            foreach (var path in AtlasPaths())
            {
                stems.Add(DemoPaths.Anim + Path.GetFileNameWithoutExtension(path));
            }
            Assert.IsTrue(stems.Contains(DemoPaths.AnimClip(UnitKind.Sobrevivente, CardClipLibrary.BoundName)), "the survivor has no bound loop");
            Assert.IsTrue(stems.Contains(DemoPaths.AnimClip(UnitKind.Sobrevivente, CardClipLibrary.ReleaseName)), "the survivor has no release clip");
            Assert.IsFalse(stems.Contains(DemoPaths.AnimClip(UnitKind.Sobrevivente, CardClipLibrary.AttackName)), "the survivor got a strike clip");
            foreach (UnitKind kind in Enum.GetValues(typeof(UnitKind)))
            {
                if (kind == UnitKind.Sobrevivente)
                {
                    continue;
                }
                Assert.IsFalse(stems.Contains(DemoPaths.AnimClip(kind, CardClipLibrary.BoundName)), kind + " loads a bound loop only the held survivor plays");
                Assert.IsFalse(stems.Contains(DemoPaths.AnimClip(kind, CardClipLibrary.ReleaseName)), kind + " loads a release clip only the held survivor plays");
            }
            Assert.AreNotEqual(DemoPaths.CharacterTexture(UnitKind.Aldeao), DemoPaths.CharacterTexture(UnitKind.Sobrevivente), "the survivor wears the recruits' villager card");
        }

        [Test]
        public void AnimClips_AttackAtlases_ReadAsStrikeClips()
        {
            foreach (UnitKind kind in Enum.GetValues(typeof(UnitKind)))
            {
                if (!Strikes(kind))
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

        [Test]
        public void SurvivorBound_Loop_HeadNeverJumpsBetweenCells()
        {
            var stem = ResourcesRoot + DemoPaths.AnimClip(UnitKind.Sobrevivente, CardClipLibrary.BoundName);
            Assert.IsTrue(AtlasClip.TryParse(File.ReadAllText(stem + ".json"), out var clip, out var error), error);
            Assert.AreEqual(AtlasClipMode.Loop, clip.Mode, "the bound clip does not loop");
            var atlas = LoadSource(stem + ".png");
            try
            {
                var pixels = atlas.GetPixels32();
                var worst = 0f;
                var at = -1;
                var previous = HeadPoint(pixels, atlas, clip, clip.Frames - 1);
                for (var i = 0; i < clip.Frames; i++)
                {
                    var head = HeadPoint(pixels, atlas, clip, i);
                    var step = Vector2.Distance(head, previous);
                    if (step > worst)
                    {
                        worst = step;
                        at = i;
                    }
                    previous = head;
                }
                Assert.Less(worst, 0.06f, "his head jumps " + worst + " of a cell into cell " + at + ", a snap");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(atlas);
            }
        }

        [Test]
        public void SurvivorRelease_Clip_FallsToHandsAndKneesThenTakesTheHoeFromTheGround()
        {
            var releaseStem = ResourcesRoot + DemoPaths.AnimClip(UnitKind.Sobrevivente, CardClipLibrary.ReleaseName);
            var boundStem = ResourcesRoot + DemoPaths.AnimClip(UnitKind.Sobrevivente, CardClipLibrary.BoundName);
            Assert.IsTrue(AtlasClip.TryParse(File.ReadAllText(releaseStem + ".json"), out var release, out var error), error);
            Assert.IsTrue(AtlasClip.TryParse(File.ReadAllText(boundStem + ".json"), out var bound, out error), error);
            var whole = new AtlasClip(1, 1, 1, 1f, AtlasClipMode.Loop, 0f, 0f, float.NaN, AtlasClip.FullCell);
            Assert.AreEqual(AtlasClipMode.OneShot, release.Mode, "the release is not a one-shot");
            Assert.GreaterOrEqual(release.Frames, 16, "the release has too few cells to read as a kneel and a rise");
            Assert.AreEqual(bound.CardRect, release.CardRect, "the release frames his card unlike the bound loop");
            var releaseAtlas = LoadSource(releaseStem + ".png");
            var boundAtlas = LoadSource(boundStem + ".png");
            var cardArt = LoadSource(CardPath(Path.GetFileName(releaseStem)));
            try
            {
                var releasePixels = releaseAtlas.GetPixels32();
                var boundPixels = boundAtlas.GetPixels32();
                var first = Extent(releasePixels, releaseAtlas, release, 0);
                var last = Extent(releasePixels, releaseAtlas, release, release.Frames - 1);
                var card = Extent(cardArt.GetPixels32(), cardArt, whole, 0);
                var held = Extent(boundPixels, boundAtlas, bound, 0);
                for (var i = 1; i < bound.Frames; i++)
                {
                    var cell = Extent(boundPixels, boundAtlas, bound, i);
                    if (Mathf.Abs(cell.w - first.w) < Mathf.Abs(held.w - first.w))
                    {
                        held = cell;
                    }
                }
                Assert.AreEqual(held.z, first.z, 0.04f, "the release does not open on a bound pose, his right edge moves");
                Assert.AreEqual(held.w, first.w, 0.04f, "the release does not open on a bound pose, his head height moves");
                Assert.Greater(first.z, card.z + 0.2f, "the hoe does not lie on the ground beside him when the growth lets go");
                Assert.AreEqual(card.y, last.y, 0.03f, "the release ends with his feet off the card's ground line");
                Assert.AreEqual(card.w, last.w, 0.05f, "the release ends at another height than his card");
                Assert.AreEqual(card.x, last.x, 0.06f, "the release does not end with the hoe low in his hand where his card holds it");
                Assert.AreEqual(card.z, last.z, 0.06f, "the release ends with the hoe still on the ground");
                var lowest = 1f;
                var down = 0;
                for (var i = 0; i < release.Frames; i++)
                {
                    var extent = Extent(releasePixels, releaseAtlas, release, i);
                    lowest = Mathf.Min(lowest, extent.w);
                    if (extent.w < card.w * 0.6f)
                    {
                        down++;
                    }
                    Assert.AreEqual(card.y, extent.y, 0.04f, "frame " + i + " of the release floats or sinks off the card's ground line");
                }
                Assert.Less(lowest, card.w * 0.55f, "he never falls to his hands and knees");
                Assert.GreaterOrEqual(down, release.Frames / 3, "he is down on his hands and knees for only " + down + " of " + release.Frames + " cells, too short to read");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(releaseAtlas);
                UnityEngine.Object.DestroyImmediate(boundAtlas);
                UnityEngine.Object.DestroyImmediate(cardArt);
            }
        }

        private static Vector4 Extent(Color32[] pixels, Texture2D atlas, AtlasClip clip, int frame)
        {
            var width = atlas.width / clip.Cols;
            var height = atlas.height / clip.Rows;
            var x0 = (frame % clip.Cols) * width;
            var y0 = atlas.height - (frame / clip.Cols + 1) * height;
            var minX = width;
            var maxX = -1;
            var minY = height;
            var maxY = -1;
            for (var row = 0; row < height; row++)
            {
                var line = (y0 + row) * atlas.width + x0;
                for (var column = 0; column < width; column++)
                {
                    if (pixels[line + column].a > 128)
                    {
                        minX = Mathf.Min(minX, column);
                        maxX = Mathf.Max(maxX, column);
                        minY = Mathf.Min(minY, row);
                        maxY = Mathf.Max(maxY, row);
                    }
                }
            }
            if (maxX < minX)
            {
                return Vector4.zero;
            }
            var rect = clip.CardRect;
            return new Vector4(
                AtlasFrames.CellToCard(minX / (float)width, rect.x, rect.z),
                AtlasFrames.CellToCard(minY / (float)height, rect.y, rect.w),
                AtlasFrames.CellToCard((maxX + 1) / (float)width, rect.x, rect.z),
                AtlasFrames.CellToCard((maxY + 1) / (float)height, rect.y, rect.w));
        }

        private static Vector2 HeadPoint(Color32[] pixels, Texture2D atlas, AtlasClip clip, int frame)
        {
            var width = atlas.width / clip.Cols;
            var height = atlas.height / clip.Rows;
            var x0 = (frame % clip.Cols) * width;
            var y0 = atlas.height - (frame / clip.Cols + 1) * height;
            var band = Mathf.Max(2, height / 12);
            var top = -1;
            for (var row = height - 1; row >= 0 && top < 0; row--)
            {
                var line = (y0 + row) * atlas.width + x0;
                for (var column = 0; column < width; column++)
                {
                    if (pixels[line + column].a > 128)
                    {
                        top = row;
                        break;
                    }
                }
            }
            if (top < 0)
            {
                return Vector2.zero;
            }
            var sum = 0f;
            var count = 0;
            for (var row = top; row > top - band && row >= 0; row--)
            {
                var line = (y0 + row) * atlas.width + x0;
                for (var column = 0; column < width; column++)
                {
                    if (pixels[line + column].a > 128)
                    {
                        sum += column;
                        count++;
                    }
                }
            }
            return new Vector2(sum / Mathf.Max(1, count) / width, top / (float)height);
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
            var names = new[] { CardClipLibrary.IdleName, CardClipLibrary.WalkName, CardClipLibrary.AttackName, CardClipLibrary.BoundName, CardClipLibrary.ReleaseName };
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

        private static bool Strikes(UnitKind kind)
        {
            return kind != UnitKind.Aldea && kind != UnitKind.Sobrevivente;
        }

        private static string CardPath(string stem)
        {
            int cut = stem.LastIndexOf('_');
            return ResourcesRoot + DemoPaths.Characters + (cut > 0 ? stem.Substring(0, cut) : stem) + ".png";
        }
    }
}
