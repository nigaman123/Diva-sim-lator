using UnityEngine;
public static class KekoUiAssetLibrary
{
    static Sprite[] sprites;
    static Sprite Find(string keyword)
    {
        if(sprites==null)sprites=Resources.LoadAll<Sprite>("Art/UI/Kenney");
        if(sprites==null)return null;
        string key=keyword.ToLowerInvariant();
        for(int i=0;i<sprites.Length;i++)
            if(sprites[i]!=null&&sprites[i].name.ToLowerInvariant().Contains(key))return sprites[i];
        return null;
    }
    public static Sprite ButtonSprite { get { Sprite s=Find("button");if(s==null)s=Find("rounded");return s; } }
    public static Sprite PanelSprite { get { Sprite s=Find("panel");if(s==null)s=Find("window");return s; } }
}