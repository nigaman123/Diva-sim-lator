using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class DivaAndroidBuildSettings : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report) { ApplySettings(); }

    [InitializeOnLoadMethod]
    private static void ApplyWhenEditorLoads()
    {
        EditorApplication.delayCall += ApplySettings;
    }

    private static void ApplySettings()
    {
        PlayerSettings.productName = "Keko Simülatör";
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        PlayerSettings.companyName = "Mahalle Oyunları";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.yavuz.kekosimulator");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.useAnimatedAutorotation = false;

        int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Application);
        if (sizes == null || sizes.Length == 0) return;
        Texture2D[] icons = new Texture2D[sizes.Length];
        for (int i = 0; i < sizes.Length; i++) icons[i] = MakeIcon(sizes[i]);
        PlayerSettings.SetIcons(NamedBuildTarget.Android, icons, IconKind.Application);
        foreach (Texture2D icon in icons) Object.DestroyImmediate(icon);
    }

    private static Texture2D MakeIcon(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color pink = new Color(0.82f, 0.12f, 0.39f, 1f);
        Color pale = new Color(1f, 0.78f, 0.88f, 1f);
        Color gold = new Color(1f, 0.82f, 0.30f, 1f);
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x - center, dy = y - center;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            Color col = Color.Lerp(new Color(0.22f, 0.035f, 0.18f, 1f), pink, (float)y / size);
            if (d > size * 0.44f) col = new Color(0.12f, 0.06f, 0.14f, 1f);
            if (d > size * 0.16f && d < size * 0.26f) col = pale;
            float sx = Mathf.Abs(x - size * 0.72f), sy = Mathf.Abs(y - size * 0.72f);
            if ((sx < size * 0.025f && sy < size * 0.12f) ||
                (sy < size * 0.025f && sx < size * 0.12f)) col = gold;
            tex.SetPixel(x, y, col);
        }
        tex.Apply(false, false);
        return tex;
    }
}