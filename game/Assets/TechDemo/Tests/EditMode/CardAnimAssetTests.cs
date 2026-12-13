using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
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
        public void AnimImport_EveryAtlas_ImportsAsAClampedMippedCutout()
        {
            foreach (var path in AtlasPaths())
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, path);
                Assert.IsTrue(importer.sRGBTexture, path + " sRGB");
                Assert.IsTrue(importer.alphaIsTransparency, path + " alpha is transparency");
                Assert.IsTrue(importer.mipmapEnabled, path + " mipmaps");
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
                Assert.IsTrue(KnownClip(Path.GetFileNameWithoutExtension(path)), path + " matches no <kind>_<idle|walk|attack> name, so no card loads it");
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
                Assert.IsTrue(CardClip.TryParse(json.text, atlas, out var clip), path + " has a json the cards cannot read");
                var card = AssetDatabase.LoadAssetAtPath<Texture2D>(CardPath(Path.GetFileNameWithoutExtension(path)));
                Assert.IsNotNull(card, path + " has no card art");
                float framedAspect = CardFrameMath.FramedAspect(atlas.width, atlas.height, clip.Cols, clip.Rows, clip.CardRect);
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
                Assert.IsTrue(CardClip.TryParse(json.text, atlas, out var clip), path + " has a json the cards cannot read");
                Assert.Greater(clip.Frames, 2, path + " has too few frames to strike");
                Assert.Greater(clip.PeakFrame, 0, path + " lands its blow on the first frame");
            }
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
            var names = new[] { CardClipLibrary.IdleName, CardClipLibrary.WalkName, CardClipLibrary.AttackName };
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
