using UnityEngine;
using UnityEngine.UI;

public static class WhiteStarSliderHandle
{
    static Sprite sprite;
    public static void Apply(Slider slider)
    {
        if (slider == null || slider.handleRect == null) return;
        var image = slider.handleRect.GetComponent<Image>();
        if (image == null) return;
        image.sprite = Resources.Load<Sprite>("UI/WhiteStar") ?? GetSprite(); image.color = Color.white;
        image.type = Image.Type.Simple; image.preserveAspect = true;
        slider.handleRect.sizeDelta = new Vector2(32,32);
        var colors = slider.colors;
        colors.normalColor = colors.highlightedColor = colors.pressedColor = colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1,1,1,.45f);
        slider.colors = colors;
    }
    public static Sprite GetSprite()
    {
        if (sprite != null) return sprite;
        sprite = Resources.Load<Sprite>("UI/WhiteStar");
        if (sprite != null) return sprite;
        var texture = new Texture2D(128,128,TextureFormat.RGBA32,false);
        texture.name = "White Star"; texture.wrapMode = TextureWrapMode.Clamp;
        var vertices = new Vector2[10];
        for(int i=0;i<10;i++) { float a = Mathf.PI*.5f + i*Mathf.PI/5; float r = i%2==0 ? 58 : 25; vertices[i] = new Vector2(64+Mathf.Cos(a)*r,64+Mathf.Sin(a)*r); }
        var pixels = new Color32[128*128];
        for(int y=0;y<128;y++) for(int x=0;x<128;x++)
        {
            int hits=0;
            for(int sy=0;sy<4;sy++) for(int sx=0;sx<4;sx++)
            {
                float px=x+(sx+.5f)/4, py=y+(sy+.5f)/4; bool inside=false;
                for(int i=0,j=9;i<10;j=i++) if((vertices[i].y>py)!=(vertices[j].y>py) && px<(vertices[j].x-vertices[i].x)*(py-vertices[i].y)/(vertices[j].y-vertices[i].y)+vertices[i].x) inside=!inside;
                if(inside) hits++;
            }
            pixels[y*128+x]=new Color32(255,255,255,(byte)(hits*255/16));
        }
        texture.SetPixels32(pixels); texture.Apply();
        sprite = Sprite.Create(texture,new Rect(0,0,128,128),new Vector2(.5f,.5f),128);
        sprite.name = "White Star"; return sprite;
    }
}
