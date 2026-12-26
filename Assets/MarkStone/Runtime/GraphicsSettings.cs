using UnityEngine;

namespace MarkStone
{
    public enum GraphicsQuality { Low, Medium, High }

    // Runtime quality presets for the built-in render pipeline. The project is
    // generated from code, so these settings are applied directly instead of
    // relying on whichever QualitySettings.asset Unity creates on first import.
    public sealed class GraphicsSettings
    {
        static int nativeWidth, nativeHeight;
        const string PreferenceKey = "MarkStone.Unity.GraphicsQuality";
        public GraphicsQuality Quality { get; private set; }
        public string Label => Quality.ToString();
        public float ViewDistance => Quality == GraphicsQuality.Low ? 155f : Quality == GraphicsQuality.Medium ? 215f : 285f;

        public GraphicsSettings()
        {
            int saved = PlayerPrefs.GetInt(PreferenceKey, -1);
            Quality = saved >= 0 && saved <= 2 ? (GraphicsQuality)saved : Detect();
            Apply();
        }

        static GraphicsQuality Detect()
        {
            // A 2 GB card such as the Quadro K620 should not inherit Unity's
            // default high shadow, MSAA and pixel-light settings.
            if (SystemInfo.graphicsMemorySize <= 2048 || SystemInfo.systemMemorySize <= 4096 || SystemInfo.graphicsShaderLevel < 50)
                return GraphicsQuality.Low;
            if (SystemInfo.graphicsMemorySize >= 6144 && SystemInfo.processorCount >= 8 && SystemInfo.systemMemorySize >= 12288)
                return GraphicsQuality.High;
            return GraphicsQuality.Medium;
        }

        // One step down for the automatic performance guard. The player's
        // saved preference is left alone; Pause can raise quality again.
        public bool StepDown()
        {
            if (Quality == GraphicsQuality.Low) return false;
            Quality = Quality == GraphicsQuality.High ? GraphicsQuality.Medium : GraphicsQuality.Low;
            Apply();
            return true;
        }

        public void Cycle()
        {
            Quality = Quality == GraphicsQuality.Low ? GraphicsQuality.Medium :
                      Quality == GraphicsQuality.Medium ? GraphicsQuality.High : GraphicsQuality.Low;
            PlayerPrefs.SetInt(PreferenceKey, (int)Quality);
            PlayerPrefs.Save();
            Apply();
        }

        // Render-scale guard for weak GPUs: Low renders at 80% of the
        // display resolution (HUD is resolution-independent IMGUI). Called
        // periodically so Alt+Enter after a windowed launch is covered.
        public void RefreshDisplay()
        {
            if (Application.isEditor || !Screen.fullScreen) return;
            if (nativeWidth == 0) { nativeWidth = Screen.currentResolution.width; nativeHeight = Screen.currentResolution.height; }
            float scale = Quality == GraphicsQuality.Low ? .8f : 1f;
            int w = Mathf.Max(960, Mathf.RoundToInt(nativeWidth * scale));
            int h = Mathf.Max(540, Mathf.RoundToInt(nativeHeight * scale));
            if (Screen.width != w || Screen.height != h)
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
        }

        public void Apply()
        {
            switch (Quality)
            {
                case GraphicsQuality.Low:
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.shadowDistance = 24f;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    QualitySettings.lodBias = 0.72f;
                    QualitySettings.maximumLODLevel = 0; // Imported FBX files have no LODGroup hierarchy to fall back to.
                    QualitySettings.skinWeights = SkinWeights.TwoBones;
                    QualitySettings.softParticles = false;
                    QualitySettings.realtimeReflectionProbes = false;
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = 60;
                    break;
                case GraphicsQuality.Medium:
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowDistance = 46f;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.PerTexture;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.lodBias = 1f;
                    QualitySettings.maximumLODLevel = 0;
                    QualitySettings.skinWeights = SkinWeights.FourBones;
                    QualitySettings.softParticles = false;
                    QualitySettings.realtimeReflectionProbes = false;
                    QualitySettings.vSyncCount = 1;
                    Application.targetFrameRate = -1;
                    break;
                default:
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowDistance = 72f;
                    QualitySettings.shadowCascades = 4;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.lodBias = 1.45f;
                    QualitySettings.maximumLODLevel = 0;
                    QualitySettings.skinWeights = SkinWeights.FourBones;
                    QualitySettings.softParticles = true;
                    QualitySettings.realtimeReflectionProbes = true;
                    QualitySettings.vSyncCount = 1;
                    Application.targetFrameRate = -1;
                    break;
            }
            RefreshDisplay();
            QualitySettings.shadowNearPlaneOffset = Quality == GraphicsQuality.Low ? 2f : 3f;
            QualitySettings.particleRaycastBudget = Quality == GraphicsQuality.Low ? 64 : Quality == GraphicsQuality.Medium ? 256 : 1024;
            QualitySettings.asyncUploadTimeSlice = Quality == GraphicsQuality.Low ? 2 : 4;
            QualitySettings.asyncUploadBufferSize = Quality == GraphicsQuality.Low ? 4 : 16;
        }
    }
}
