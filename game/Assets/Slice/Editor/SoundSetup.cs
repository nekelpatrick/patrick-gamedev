using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Slice.Editor
{
    public static class SoundSetup
    {
        private const string TuningPath = "Assets/Slice/SliceSoundTuning.asset";
        private const string AudioDir = "Assets/Slice/Audio";
        private const string RootName = "Sound";

        private static readonly (string Field, string Prefix)[] BankFiles =
        {
            ("_swingLight", "swing_light"),
            ("_swingHeavy", "swing_heavy"),
            ("_swipe", "swipe"),
            ("_rasp", "rasp"),
            ("_groan", "groan"),
            ("_fleshLight", "flesh_light"),
            ("_fleshHeavy", "flesh_heavy"),
            ("_armor", "armor"),
            ("_deathUndead", "death_undead"),
            ("_deathSoldier", "death_soldier"),
            ("_deathHero", "death_hero"),
            ("_step", "step"),
            ("_dash", "dash"),
            ("_rise", "rise"),
            ("_mouthHit", "mouth_hit"),
            ("_mouthClosed", "mouth_closed"),
            ("_bell", "bell"),
            ("_birds", "birds"),
        };

        private static readonly (string Field, string Prefix)[] LoopFiles =
        {
            ("_windLoop", "loop_wind"),
            ("_pulseLoop", "loop_pulse"),
            ("_fireLoop", "loop_fire"),
        };

        public static SliceSound Build(Transform parent, Camera view, Transform[] torches)
        {
            var tuning = Tuning();
            EditorUtility.SetDirty(tuning);
            var found = Files();
            foreach (var (_, prefix) in BankFiles)
            {
                foreach (var clip in Clips(found, prefix))
                {
                    Import(clip, AudioClipLoadType.DecompressOnLoad);
                }
            }
            foreach (var (_, prefix) in LoopFiles)
            {
                Import(Clips(found, prefix)[0], AudioClipLoadType.CompressedInMemory);
            }
            var files = Files();
            var root = new GameObject(RootName);
            root.transform.SetParent(parent, false);
            var sound = root.AddComponent<SliceSound>();
            var serialized = new SerializedObject(sound);
            Property(serialized, "_tuning").objectReferenceValue = tuning;
            Property(serialized, "_view").objectReferenceValue = view;
            Fill(Property(serialized, "_torches"), torches);
            foreach (var (field, prefix) in BankFiles)
            {
                Fill(Property(serialized, field), Clips(files, prefix));
            }
            foreach (var (field, prefix) in LoopFiles)
            {
                Property(serialized, field).objectReferenceValue = Clips(files, prefix)[0];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("SLICE| sound banks " + BankFiles.Length + " loops " + LoopFiles.Length + " files " + files.Count + " torches " + torches.Length);
            return sound;
        }

        private static SliceSoundTuning Tuning()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<SliceSoundTuning>(TuningPath);
            if (tuning != null)
            {
                return tuning;
            }
            tuning = ScriptableObject.CreateInstance<SliceSoundTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            AssetDatabase.SaveAssets();
            return tuning;
        }

        private static Dictionary<string, AudioClip> Files()
        {
            var result = new Dictionary<string, AudioClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                result[Path.GetFileNameWithoutExtension(path)] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            return result;
        }

        private static AudioClip[] Clips(Dictionary<string, AudioClip> files, string prefix)
        {
            var pattern = new Regex("^" + Regex.Escape(prefix) + "_\\d+$");
            var names = new List<string>();
            foreach (var name in files.Keys)
            {
                if (pattern.IsMatch(name))
                {
                    names.Add(name);
                }
            }
            if (names.Count == 0)
            {
                throw new System.InvalidOperationException("SoundSetup: no clips named " + prefix + "_NN in " + AudioDir + ". Run tools/slice-sfx.py first.");
            }
            names.Sort(System.StringComparer.Ordinal);
            var clips = new AudioClip[names.Count];
            for (var i = 0; i < clips.Length; i++)
            {
                clips[i] = files[names[i]];
            }
            return clips;
        }

        private static void Import(AudioClip clip, AudioClipLoadType loadType)
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(clip)) as AudioImporter;
            if (importer == null)
            {
                throw new System.InvalidOperationException("No AudioImporter for " + AssetDatabase.GetAssetPath(clip));
            }
            var settings = importer.defaultSampleSettings;
            if (settings.loadType == loadType && settings.preloadAudioData)
            {
                return;
            }
            settings.loadType = loadType;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        private static void Fill(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static SerializedProperty Property(SerializedObject serialized, string name)
        {
            var property = serialized.FindProperty(name);
            if (property == null)
            {
                throw new System.InvalidOperationException("SoundSetup: SliceSound has no field " + name);
            }
            return property;
        }
    }
}
