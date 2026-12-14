using UnityEngine;

/// <summary>
/// Three real mobile graphics profiles. Applies runtime quality settings without
/// requiring a separate QualitySettings.asset, and keeps the user's choice.
/// </summary>
public static class DivaGraphicsProfile
{
    const string PreferenceKey = "diva_quality";
    static int currentLevel = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        Apply(PlayerPrefs.GetInt(PreferenceKey, 1), false);
    }

    public static int CurrentLevel { get { return currentLevel; } }

    public static string GetName(int level)
    {
        switch (Mathf.Clamp(level, 0, 2))
        {
            case 0: return "DÜŞÜK";
            case 1: return "ORTA";
            default: return "YÜKSEK";
        }
    }

    public static void Apply(int level, bool save = true)
    {
        currentLevel = Mathf.Clamp(level, 0, 2);
        int qualityCount = QualitySettings.names != null ? QualitySettings.names.Length : 0;
        if (qualityCount > 0)
        {
            int unityLevel = currentLevel == 0 ? 0 :
                currentLevel == 1 ? Mathf.Min(2, qualityCount - 1) : qualityCount - 1;
            QualitySettings.SetQualityLevel(unityLevel, true);
        }

        QualitySettings.vSyncCount = 0;
        QualitySettings.pixelLightCount = currentLevel == 0 ? 1 : currentLevel == 1 ? 2 : 4;
        QualitySettings.shadows = currentLevel == 0 ? ShadowQuality.Disable : ShadowQuality.All;
        QualitySettings.shadowResolution = currentLevel == 0 ? ShadowResolution.Low :
            currentLevel == 1 ? ShadowResolution.Medium : ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance = currentLevel == 0 ? 0f : currentLevel == 1 ? 34f : 72f;
        QualitySettings.shadowCascades = currentLevel == 2 ? 2 : 0;
        QualitySettings.antiAliasing = currentLevel == 0 ? 0 : currentLevel == 1 ? 2 : 4;
        QualitySettings.anisotropicFiltering = currentLevel == 0 ?
            AnisotropicFiltering.Disable : currentLevel == 1 ?
            AnisotropicFiltering.Enable : AnisotropicFiltering.ForceEnable;
        QualitySettings.lodBias = currentLevel == 0 ? 0.8f : currentLevel == 1 ? 1.2f : 1.8f;
        QualitySettings.maximumLODLevel = currentLevel == 0 ? 1 : 0;
        QualitySettings.streamingMipmapsActive = currentLevel > 0;
        QualitySettings.streamingMipmapsMemoryBudget = currentLevel == 2 ? 384f :
            currentLevel == 1 ? 192f : 96f;

        Application.targetFrameRate = currentLevel == 0 ? 30 : currentLevel == 1 ? 45 : 60;
        if (save)
        {
            PlayerPrefs.SetInt(PreferenceKey, currentLevel);
            PlayerPrefs.Save();
        }
    }

    public static void ApplyLighting(Light keyLight)
    {
        if (keyLight == null) return;
        keyLight.shadows = currentLevel == 0 ? LightShadows.None :
            currentLevel == 1 ? LightShadows.Hard : LightShadows.Soft;
        keyLight.shadowStrength = currentLevel == 2 ? 0.82f : 0.72f;
        keyLight.shadowBias = 0.055f;
        keyLight.shadowNormalBias = 0.4f;
    }

    public static void ApplyCamera(Camera camera)
    {
        if (camera == null) return;
        camera.allowHDR = currentLevel == 2;
        camera.allowMSAA = currentLevel > 0;
    }
}
