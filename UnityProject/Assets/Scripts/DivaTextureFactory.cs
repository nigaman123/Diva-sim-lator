using System.Collections.Generic;
using UnityEngine;

public enum DivaSurface
{
    Asphalt, Grass, Plaster, Brick, Concrete, Fabric, Leather, BrushedMetal, Wood
}

/// <summary>Small deterministic seamless surface maps generated once and shared by the world.</summary>
public static class DivaTextureFactory
{
    static readonly Dictionary<DivaSurface, Texture2D> cache = new Dictionary<DivaSurface, Texture2D>();

    public static void Apply(Material material, DivaSurface surface)
    {
        if (material == null) return;
        Texture2D texture = Get(surface);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
    }

    static Texture2D Get(DivaSurface surface)
    {
        Texture2D texture;
        if (cache.TryGetValue(surface, out texture) && texture != null) return texture;

        const int size = 256;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
        texture.name = "Diva " + surface + " seamless surface";
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        texture.anisoLevel = 4;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (float)size;
            float v = y / (float)size;
            float broad = Mathf.PerlinNoise(u * 13f + (int)surface * 7.1f, v * 13f + 3.7f);
            float fine = Mathf.PerlinNoise(u * 67f + 9.2f, v * 67f + (int)surface * 2.3f);
            float grain = (broad - .5f) * .12f + (fine - .5f) * .10f;
            float pattern = 0f;

            switch (surface)
            {
                case DivaSurface.Asphalt:
                    pattern = fine > .78f ? .10f : fine < .16f ? -.08f : 0f;
                    break;
                case DivaSurface.Grass:
                    pattern = Mathf.Sin((u * 91f + broad * 8f) * 6.28318f) * .035f;
                    break;
                case DivaSurface.Plaster:
                    pattern = fine > .84f ? -.055f : 0f;
                    break;
                case DivaSurface.Brick:
                    {
                        int row = Mathf.FloorToInt(v * 16f);
                        float rowOffset = (row & 1) == 0 ? 0f : .5f;
                        float cellX = Mathf.Repeat(u * 16f + rowOffset, 1f);
                        float cellY = Mathf.Repeat(v * 16f, 1f);
                        bool mortar = cellX < .035f || cellY < .045f;
                        pattern = mortar ? -.22f : (broad - .5f) * .08f;
                        break;
                    }
                case DivaSurface.Concrete:
                    pattern = fine > .82f ? -.12f : 0f;
                    break;
                case DivaSurface.Fabric:
                    pattern = (Mathf.Sin(x * .78f) + Mathf.Sin(y * .78f)) * .018f;
                    break;
                case DivaSurface.Leather:
                    pattern = (fine - .5f) * .09f + (Mathf.Sin((u + v) * 190f) * .012f);
                    break;
                case DivaSurface.BrushedMetal:
                    pattern = Mathf.Sin(y * 1.7f) * .035f + (fine - .5f) * .025f;
                    break;
                case DivaSurface.Wood:
                    pattern = Mathf.Sin((u * 9f + broad * .28f) * 6.28318f) * .075f;
                    break;
            }

            float value = Mathf.Clamp01(.78f + grain + pattern);
            byte channel = (byte)Mathf.RoundToInt(value * 255f);
            pixels[y * size + x] = new Color32(channel, channel, channel, 255);
        }

        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        cache[surface] = texture;
        return texture;
    }
}
