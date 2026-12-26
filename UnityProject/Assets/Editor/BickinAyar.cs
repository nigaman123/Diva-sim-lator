#if UNITY_EDITOR
using UnityEditor;

[InitializeOnLoad]
static class BickinAyar
{
    static BickinAyar()
    {
        PlayerSettings.productName = "Bıçkın Simülatör";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.Android.minSdkVersion = Android最低Sdk();
        AssetDatabase.SaveAssets();
    }

    static Android最低Sdk() => PlayerSettings.Android.minSdkVersion;
}
#endif
