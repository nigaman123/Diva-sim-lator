#if UNITY_EDITOR
using UnityEditor;

[InitializeOnLoad]
static class BickinAyar
{
    static BickinAyar()
    {
        PlayerSettings.productName = "Bıçkın Simülatör";
    }
}
#endif
