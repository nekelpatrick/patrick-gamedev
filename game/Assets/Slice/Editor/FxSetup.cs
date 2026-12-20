using PatrickGamedev.Core;
using UnityEditor;
using UnityEngine;
using RenderBlend = UnityEngine.Rendering.BlendMode;
using RenderBlendOp = UnityEngine.Rendering.BlendOp;
using RenderCull = UnityEngine.Rendering.CullMode;
using RenderQueueKind = UnityEngine.Rendering.RenderQueue;

namespace Slice.Editor
{
    public static class FxSetup
    {
        private const string TuningPath = "Assets/Slice/SliceFxTuning.asset";
        private const string MaterialDir = "Assets/Slice/Materials/Fx";
        private const string ShaderName = "Universal Render Pipeline/Particles/Unlit";
        private const string SourceMaterial = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";
        private const string RootName = "Fx";
        private const float LayerDuration = 1f;
        private const float SparkMiddle = 0.5f;

        public static SliceFx Build(Transform parent)
        {
            var tuning = Tuning();
            EditorUtility.SetDirty(tuning);
            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                throw new System.InvalidOperationException("FxSetup: shader " + ShaderName + " not found");
            }
            var baseMap = BaseMap();
            EnsureFolder(MaterialDir);
            var dropMat = Mat("M_FxDrop", shader, baseMap, false, 0f);
            var dustMat = Mat("M_FxDust", shader, baseMap, false, tuning.DustSoftFade);
            var sparkMat = Mat("M_FxSpark", shader, baseMap, true, 0f);
            AssetDatabase.SaveAssets();

            if (parent != null)
            {
                var old = parent.Find(RootName);
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }
            }
            var root = new GameObject(RootName).transform;
            root.SetParent(parent, false);
            var ground = new GameObject("Ground").transform;
            ground.SetParent(root, false);
            ground.SetPositionAndRotation(new Vector3(0f, tuning.GroundHeight, 0f), Quaternion.identity);

            var spray = ParticleBuilder.Layer(root, "Spray", dropMat, tuning.SprayMax, LayerDuration);
            ParticleBuilder.Gravity(spray, tuning.SprayGravity);
            ParticleBuilder.Drag(spray, tuning.SprayDrag);
            ParticleBuilder.Stretch(spray, tuning.SprayStretch.x, tuning.SprayStretch.y);
            ParticleBuilder.Colors(spray, ParticleGradients.Fade(Color.white, 0f, tuning.SprayFadeFrom));

            var drops = ParticleBuilder.Layer(root, "Drops", dropMat, tuning.DropsMax, LayerDuration);
            ParticleBuilder.Gravity(drops, tuning.DropGravity);
            ParticleBuilder.Flat(drops);
            ParticleBuilder.Collide(drops, ground, tuning.DropBounce, tuning.DropDampen, 0f);
            ParticleBuilder.Colors(drops, ParticleGradients.Fade(Color.white, 0f, tuning.DropFadeFrom));

            var dust = ParticleBuilder.Layer(root, "Dust", dustMat, tuning.DustMax, LayerDuration);
            ParticleBuilder.Drag(dust, tuning.DustDrag);
            ParticleBuilder.Grow(dust, tuning.DustGrow.x, tuning.DustGrow.y);
            ParticleBuilder.Colors(dust, ParticleGradients.Puff(Color.white, Color.white));

            var smoke = ParticleBuilder.Layer(root, "Smoke", dustMat, tuning.SmokeMax, LayerDuration);
            ParticleBuilder.Gravity(smoke, tuning.SmokeGravity);
            ParticleBuilder.Drag(smoke, tuning.SmokeDrag);
            ParticleBuilder.Noise(smoke, tuning.SmokeNoise.x, tuning.SmokeNoise.y);
            ParticleBuilder.Grow(smoke, tuning.SmokeGrow.x, tuning.SmokeGrow.y);
            ParticleBuilder.Colors(smoke, ParticleGradients.Puff(Color.white, Color.white));

            var sparks = ParticleBuilder.Layer(root, "Sparks", sparkMat, tuning.SparksMax, LayerDuration);
            ParticleBuilder.Gravity(sparks, tuning.SparkGravity);
            ParticleBuilder.Drag(sparks, tuning.SparkDrag);
            ParticleBuilder.Stretch(sparks, tuning.SparkStretch.x, tuning.SparkStretch.y);
            ParticleBuilder.Colors(sparks, ParticleGradients.Cool(Color.white, Color.Lerp(Color.white, tuning.SparkCool, SparkMiddle), tuning.SparkCool, tuning.SparkFadeFrom));

            var fx = root.gameObject.AddComponent<SliceFx>();
            var serialized = new SerializedObject(fx);
            Assign(serialized, "_tuning", tuning);
            Assign(serialized, "_spray", spray);
            Assign(serialized, "_drops", drops);
            Assign(serialized, "_dust", dust);
            Assign(serialized, "_smoke", smoke);
            Assign(serialized, "_sparks", sparks);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return fx;
        }

        private static SliceFxTuning Tuning()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<SliceFxTuning>(TuningPath);
            if (tuning != null)
            {
                return tuning;
            }
            tuning = ScriptableObject.CreateInstance<SliceFxTuning>();
            AssetDatabase.CreateAsset(tuning, TuningPath);
            AssetDatabase.SaveAssets();
            return tuning;
        }

        internal static Texture BaseMap()
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(SourceMaterial);
            var map = source != null ? source.GetTexture("_BaseMap") : null;
            if (map == null)
            {
                throw new System.InvalidOperationException("FxSetup: no _BaseMap on " + SourceMaterial);
            }
            return map;
        }

        // Slice.Editor has no URP editor reference, so this mirrors BaseShaderGUI and ParticleGUI by hand.
        internal static Material Mat(string name, Shader shader, Texture baseMap, bool additive, float softFade)
        {
            EnsureFolder(MaterialDir);
            var path = MaterialDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            var soft = softFade > 0f;
            var dst = additive ? RenderBlend.One : RenderBlend.OneMinusSrcAlpha;
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetColor("_EmissionColor", Color.black);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_ColorMode", 0f);
            mat.SetFloat("_Cull", (float)RenderCull.Off);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_AlphaToMask", 0f);
            mat.SetFloat("_BlendOp", (float)RenderBlendOp.Add);
            mat.SetFloat("_SrcBlend", (float)RenderBlend.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)dst);
            mat.SetFloat("_SrcBlendAlpha", (float)RenderBlend.One);
            mat.SetFloat("_DstBlendAlpha", (float)dst);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_QueueOffset", 0f);
            mat.SetFloat("_FlipbookBlending", 0f);
            mat.SetFloat("_DistortionEnabled", 0f);
            mat.SetFloat("_CameraFadingEnabled", 0f);
            mat.SetVector("_CameraFadeParams", new Vector4(0f, float.PositiveInfinity, 0f, 0f));
            mat.SetFloat("_SoftParticlesEnabled", soft ? 1f : 0f);
            mat.SetFloat("_SoftParticlesNearFadeDistance", 0f);
            mat.SetFloat("_SoftParticlesFarFadeDistance", soft ? softFade : 1f);
            mat.SetVector("_SoftParticleFadeParams", soft ? new Vector4(0f, 1f / softFade, 0f, 0f) : Vector4.zero);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueueKind.Transparent;
            mat.SetShaderPassEnabled("DepthOnly", false);
            Keyword(mat, "_SURFACE_TYPE_TRANSPARENT", true);
            Keyword(mat, "_SOFTPARTICLES_ON", soft);
            Keyword(mat, "_ALPHAPREMULTIPLY_ON", false);
            Keyword(mat, "_ALPHAMODULATE_ON", false);
            Keyword(mat, "_ALPHATEST_ON", false);
            Keyword(mat, "_EMISSION", false);
            Keyword(mat, "_NORMALMAP", false);
            Keyword(mat, "_FADING_ON", false);
            Keyword(mat, "_DISTORTION_ON", false);
            Keyword(mat, "_FLIPBOOKBLENDING_ON", false);
            Keyword(mat, "_COLOROVERLAY_ON", false);
            Keyword(mat, "_COLORCOLOR_ON", false);
            Keyword(mat, "_COLORADDSUBDIFF_ON", false);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            mat.enableInstancing = false;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Keyword(Material material, string keyword, bool on)
        {
            if (on)
            {
                material.EnableKeyword(keyword);
            }
            else
            {
                material.DisableKeyword(keyword);
            }
        }

        private static void Assign(SerializedObject serialized, string name, Object value)
        {
            var property = serialized.FindProperty(name);
            if (property == null)
            {
                throw new System.InvalidOperationException("FxSetup: SliceFx has no field " + name);
            }
            property.objectReferenceValue = value;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            var slash = path.LastIndexOf('/');
            var parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
