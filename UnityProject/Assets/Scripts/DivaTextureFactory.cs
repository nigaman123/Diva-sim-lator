using System.Collections.Generic;
using UnityEngine;

public enum DivaSurface { Asphalt, Grass, Plaster, Brick, Concrete, Soil, Fabric, Leather, BrushedMetal, Wood }

/// <summary>Shared tileable mobile albedo and normal maps for the Keko neighbourhood.</summary>
public static class DivaTextureFactory
{
    static readonly Dictionary<DivaSurface, Texture2D> albedos = new Dictionary<DivaSurface, Texture2D>();
    static readonly Dictionary<DivaSurface, Texture2D> normals = new Dictionary<DivaSurface, Texture2D>();
    const int Size = 192;

    public static void Apply(Material material, DivaSurface surface)
    {
        if (material == null) return;
        Texture2D albedo = GetAlbedo(surface);
        Texture2D normal = GetNormal(surface);
        string realStem = null;
        switch(surface)
        {
            case DivaSurface.Asphalt: realStem = "Asphalt021"; break;
            case DivaSurface.Grass: realStem = "Grass004"; break;
            case DivaSurface.Plaster: realStem = "Concrete012"; break;
            case DivaSurface.Brick: realStem = "Bricks066"; break;
            case DivaSurface.Concrete: realStem = "Concrete012"; break;
            case DivaSurface.Soil: realStem = "Ground037"; break;
            case DivaSurface.BrushedMetal: realStem = "Metal063"; break;
        }
        if(!string.IsNullOrEmpty(realStem))
        {
            Texture2D realAlbedo = Resources.Load<Texture2D>("Textures/Real/"+realStem+"_Color");
            Texture2D realNormal = Resources.Load<Texture2D>("Textures/Real/"+realStem+"_NormalGL");
            Texture2D realRoughness = Resources.Load<Texture2D>("Textures/Real/"+realStem+"_Roughness");
            if(realAlbedo!=null)albedo=realAlbedo;
            if(realNormal!=null)normal=realNormal;
            if(material.HasProperty("_RoughnessMap"))
            {
                material.SetTexture("_RoughnessMap", realRoughness);
                material.SetFloat("_UseRoughnessMap", realRoughness!=null ? 1f : 0f);
            }
        }
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
        if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", normal);
        if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", .38f);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", surface == DivaSurface.BrushedMetal ? .4f : .12f);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", surface == DivaSurface.BrushedMetal ? .4f : .12f);
    }

    static Texture2D GetAlbedo(DivaSurface surface)
    {
        Texture2D cached;
        if (albedos.TryGetValue(surface, out cached) && cached != null) return cached;
        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, false);
        tex.name = "Keko " + surface + " tileable albedo";
        tex.wrapMode = TextureWrapMode.Repeat; tex.filterMode = FilterMode.Bilinear; tex.anisoLevel = 4;
        Color32[] pixels = new Color32[Size * Size];
        for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
        {
            float u=x/(float)Size, v=y/(float)Size;
            float broad=Noise(u,v,10f,(int)surface*4f,3f);
            float mid=Noise(u,v,37f,11f,(int)surface*7f);
            float fine=Noise(u,v,91f,23f,17f);
            float detail=(broad-.5f)*.18f+(mid-.5f)*.14f+(fine-.5f)*.12f;
            switch(surface)
            {
                case DivaSurface.Asphalt:
                    detail += fine>.8f?-.2f:fine<.12f?.1f:0f;
                    if(Mathf.Abs(Mathf.Sin((u*19f+broad)*Mathf.PI))<.025f) detail-=.1f;
                    break;
                case DivaSurface.Grass:
                    detail += Mathf.Sin((u*119f+broad*5f)*Mathf.PI)*.07f;
                    detail += Mathf.Sin((v*83f+mid*4f)*Mathf.PI)*.04f;
                    break;
                case DivaSurface.Plaster: detail += fine>.86f?-.16f:0f; break;
                case DivaSurface.Brick:
                    float row=Mathf.Repeat(v*16f,1f);
                    float col=Mathf.Repeat(u*16f+((Mathf.FloorToInt(v*16f)&1)==0?0f:.5f),1f);
                    detail += row<.045f||col<.035f?-.3f:0f;
                    break;
                case DivaSurface.Concrete: detail += fine>.82f?-.18f:fine<.08f?.08f:0f; break;
                case DivaSurface.Fabric: detail += (Mathf.Sin(x*.8f)+Mathf.Sin(y*.8f))*.04f; break;
                case DivaSurface.Leather: detail += Mathf.Sin((u+v)*190f)*.035f; break;
                case DivaSurface.BrushedMetal: detail += Mathf.Sin(y*1.7f)*.08f; break;
                case DivaSurface.Wood: detail += Mathf.Sin((u*11f+broad*.4f)*Mathf.PI*2f)*.12f; break;
            }
            byte c=(byte)Mathf.RoundToInt(Mathf.Clamp01(.78f+detail)*255f);
            pixels[y*Size+x]=new Color32(c,c,c,255);
        }
        tex.SetPixels32(pixels); tex.Apply(true,true); albedos[surface]=tex; return tex;
    }

    static Texture2D GetNormal(DivaSurface surface)
    {
        Texture2D cached;
        if(normals.TryGetValue(surface,out cached)&&cached!=null)return cached;
        const int n=96;
        float[] h=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=x/(float)n,v=y/(float)n;
            h[y*n+x]=(Noise(u,v,13f,(int)surface*3f,9f)-.5f)*.7f+
                (Noise(u,v,57f,19f,(int)surface*5f)-.5f)*.3f;
        }
        Color32[] pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float dx=(At(h,n,x+1,y)-At(h,n,x-1,y))*2.8f;
            float dy=(At(h,n,x,y+1)-At(h,n,x,y-1))*2.8f;
            Vector3 v=new Vector3(-dx,-dy,1f).normalized;
            pixels[y*n+x]=new Color32((byte)((v.x*.5f+.5f)*255f),
                (byte)((v.y*.5f+.5f)*255f),(byte)((v.z*.5f+.5f)*255f),255);
        }
        Texture2D tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
        tex.name="Keko "+surface+" tileable normal"; tex.wrapMode=TextureWrapMode.Repeat;
        tex.filterMode=FilterMode.Bilinear; tex.SetPixels32(pixels); tex.Apply(true,true);
        normals[surface]=tex; return tex;
    }

    static float At(float[] h,int n,int x,int y)
    {
        x=(x+n)%n; y=(y+n)%n; return h[y*n+x];
    }

    // Opposite-edge blending keeps repeated ground/building surfaces visually seamless.
    static float Noise(float u,float v,float scale,float ox,float oy)
    {
        float a=Mathf.PerlinNoise(u*scale+ox,v*scale+oy);
        float b=Mathf.PerlinNoise((u-1f)*scale+ox,v*scale+oy);
        float c=Mathf.PerlinNoise(u*scale+ox,(v-1f)*scale+oy);
        float d=Mathf.PerlinNoise((u-1f)*scale+ox,(v-1f)*scale+oy);
        return Mathf.Lerp(Mathf.Lerp(a,b,u),Mathf.Lerp(c,d,u),v);
    }
}
