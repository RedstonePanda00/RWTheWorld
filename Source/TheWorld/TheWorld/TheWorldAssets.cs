using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Verse;

namespace TheWorld
{
    [StaticConstructorOnStartup]
    public static class TheWorldAssets
    {
        private const string BundleFileName = "theworld";
        private const string WaveMaterialName = "ZaWarudo_Wave";
        private const string GrayMaterialName = "ZaWarudo_Grayscale";
        private const string WaveShaderName = "TimeStop/ZaWarudo_Wave";
        private const string GrayShaderName = "TimeStop/ZaWarudo_Grayscale";

        private static bool triedLoad;
        private static Material waveMaterial;
        private static Material grayMaterial;
        private static MaterialPropertyBlock sharedPropertyBlock;

        public static readonly int PropWaveProgress = Shader.PropertyToID("_Progress");
        public static readonly int PropCenterUV = Shader.PropertyToID("_CenterUV");
        public static readonly int PropGrayAmount = Shader.PropertyToID("_GrayAmount");
        public static readonly int PropSweepProgress = Shader.PropertyToID("_SweepProgress");

        public static MaterialPropertyBlock SharedPropertyBlock
        {
            get
            {
                if (sharedPropertyBlock == null)
                {
                    sharedPropertyBlock = new MaterialPropertyBlock();
                }

                return sharedPropertyBlock;
            }
        }

        public static Material WaveMaterial
        {
            get
            {
                EnsureLoaded();
                return waveMaterial;
            }
        }

        public static Material GrayMaterial
        {
            get
            {
                EnsureLoaded();
                return grayMaterial;
            }
        }

        private static void EnsureLoaded()
        {
            if (triedLoad)
            {
                return;
            }

            triedLoad = true;

            try
            {
                if (TryLoadFromRimWorldLoadedBundles())
                {
                    return;
                }

                string modRoot = GuessModRootDir();
                if (string.IsNullOrEmpty(modRoot))
                {
                    Log.Error("[TheWorld] Failed to resolve mod root directory for AssetBundle loading.");
                    return;
                }

                string path = Path.Combine(modRoot, "AssetBundles", BundleFileName);
                if (File.Exists(path))
                {
                    object bundle = LoadBundleFromFileReflect(path);
                    if (bundle != null && TryPickAssetsFromBundleObject(bundle))
                    {
                        return;
                    }
                }
                else
                {
                    Log.Warning($"[TheWorld] Missing AssetBundle file: {path}");
                }

                Log.Error($"[TheWorld] Failed to load exact time-stop materials from AssetBundle '{BundleFileName}'.");
            }
            catch (Exception e)
            {
                Log.Error($"[TheWorld] Exception while loading time-stop assets: {e}");
            }
        }

        private static bool TryLoadFromRimWorldLoadedBundles()
        {
            try
            {
                string modRoot = GuessModRootDir();
                if (string.IsNullOrEmpty(modRoot))
                {
                    return false;
                }

                List<ModContentPack> mods = LoadedModManager.RunningModsListForReading;
                for (int i = mods.Count - 1; i >= 0; i--)
                {
                    ModContentPack mod = mods[i];
                    if (mod?.RootDir == null || !PathEquals(mod.RootDir, modRoot))
                    {
                        continue;
                    }

                    IList<object> bundles = GetLoadedBundles(mod);
                    if (bundles == null)
                    {
                        continue;
                    }

                    for (int j = 0; j < bundles.Count; j++)
                    {
                        if (TryPickAssetsFromBundleObject(bundles[j]))
                        {
                            return true;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Log.Warning($"[TheWorld] TryLoadFromRimWorldLoadedBundles failed: {e}");
            }

            return false;
        }

        private static bool TryPickAssetsFromBundleObject(object bundle)
        {
            if (bundle == null)
            {
                return false;
            }

            Material[] mats = LoadAllAssets<Material>(bundle);
            if (mats != null)
            {
                waveMaterial = mats.FirstOrDefault(m => IsExactMaterial(m, WaveMaterialName, WaveShaderName));
                grayMaterial = mats.FirstOrDefault(m => IsExactMaterial(m, GrayMaterialName, GrayShaderName));
            }

            ApplyMaterialDefaults();
            return waveMaterial != null && grayMaterial != null;
        }

        private static bool IsExactMaterial(Material material, string materialName, string shaderName)
        {
            if (material == null || material.shader == null)
            {
                return false;
            }

            return material.name == materialName && material.shader.name == shaderName;
        }

        private static void ApplyMaterialDefaults()
        {
            if (waveMaterial != null)
            {
                waveMaterial.SetFloat("_RingWidth", 0.08f);
                waveMaterial.SetFloat("_EdgeSharp", 85f);
                waveMaterial.SetFloat("_LensStrength", 0.035f);
                waveMaterial.SetFloat("_RippleStrength", 0.035f);
                waveMaterial.SetFloat("_RippleFrequency", 15f);
                waveMaterial.SetFloat("_InnerLensRadius", 0.18f);
                waveMaterial.SetColor("_WaveColor", new Color(0.25f, 0.10f, 1f, 1f));
                waveMaterial.SetColor("_GlowColor", new Color(0.78f, 0.50f, 1f, 1f));
            }

            if (grayMaterial != null)
            {
                grayMaterial.SetFloat("_Brightness", 0.98f);
                grayMaterial.SetFloat("_Contrast", 1.25f);
                grayMaterial.SetFloat("_InkStrength", 1.15f);
                grayMaterial.SetFloat("_LineThreshold", 0.08f);
                grayMaterial.SetColor("_Tint", new Color(0.86f, 0.88f, 0.96f, 1f));
            }
        }

        private static T[] LoadAllAssets<T>(object bundle) where T : UnityEngine.Object
        {
            if (bundle == null)
            {
                return null;
            }

            var method = bundle.GetType().GetMethod("LoadAllAssets", new[] { typeof(Type) });
            if (method == null)
            {
                return null;
            }

            object result = method.Invoke(bundle, new object[] { typeof(T) });
            if (result is T[] typed)
            {
                return typed;
            }

            if (result is UnityEngine.Object[] objects)
            {
                return objects.OfType<T>().ToArray();
            }

            return null;
        }

        private static object LoadBundleFromFileReflect(string path)
        {
            Type assetBundleType = Type.GetType("UnityEngine.AssetBundle, UnityEngine.AssetBundleModule");
            if (assetBundleType == null)
            {
                return null;
            }

            var method = assetBundleType.GetMethod("LoadFromFile", new[] { typeof(string) });
            return method?.Invoke(null, new object[] { path });
        }

        private static IList<object> GetLoadedBundles(ModContentPack mod)
        {
            object handler = mod.assetBundles;
            if (handler == null)
            {
                return null;
            }

            var field = handler.GetType().GetField("loadedAssetBundles");
            if (field == null)
            {
                return null;
            }

            if (!(field.GetValue(handler) is System.Collections.IList list))
            {
                return null;
            }

            List<object> result = new List<object>(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                result.Add(list[i]);
            }

            return result;
        }

        private static bool PathEquals(string a, string b)
        {
            try
            {
                string pa = Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string pb = Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return string.Equals(pa, pb, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static string GuessModRootDir()
        {
            try
            {
                string asmPath = typeof(TheWorldAssets).Assembly.Location;
                string asmDir = Path.GetDirectoryName(asmPath);
                DirectoryInfo dir = string.IsNullOrEmpty(asmDir) ? null : new DirectoryInfo(asmDir);
                return dir?.Parent?.Parent?.FullName;
            }
            catch
            {
                return null;
            }
        }
    }
}
