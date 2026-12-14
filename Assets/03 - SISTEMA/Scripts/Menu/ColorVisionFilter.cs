using UnityEngine;

public static class ColorVisionFilter
{
    // Full severity linear-sRGB matrices from Machado, Oliveira & Fernandes (2009).
    // Simulation estimates lost information; error redistribution produces assistance.
    public static Color Correct(Color srgb, int mode)
    {
        if(mode==0) return srgb;
        var c=srgb.linear;
        Vector3 original=new Vector3(c.r,c.g,c.b), simulated;
        if(mode==1) simulated=new Vector3(.152286f*c.r+1.052583f*c.g-.204868f*c.b, .114503f*c.r+.786281f*c.g+.099216f*c.b, -.003882f*c.r-.048116f*c.g+1.051998f*c.b);
        else if(mode==2) simulated=new Vector3(.367322f*c.r+.860646f*c.g-.227968f*c.b, .280085f*c.r+.672501f*c.g+.047413f*c.b, -.011820f*c.r+.042940f*c.g+.968881f*c.b);
        else simulated=new Vector3(1.255528f*c.r-.076749f*c.g-.178779f*c.b, -.078411f*c.r+.930809f*c.g+.147602f*c.b, .004733f*c.r+.691367f*c.g+.303900f*c.b);
        var error=original-simulated;
        Vector3 shift=mode==3 ? new Vector3(.7f*error.z+error.x,.7f*error.z+error.y,0)
            : new Vector3(0,.7f*error.x+error.y,.7f*error.x+error.z);
        var corrected=original+shift;
        return new Color(Mathf.Clamp01(corrected.x),Mathf.Clamp01(corrected.y),Mathf.Clamp01(corrected.z),srgb.a).gamma;
    }
    public static Texture2D CreateLut(int size,int mode)
    {
        var lut=new Texture2D(size*size,size,TextureFormat.RGBA32,false,true);
        lut.name="Daltonização global / "+GamePreferences.ModeNames[mode]; lut.wrapMode=TextureWrapMode.Clamp; lut.filterMode=FilterMode.Bilinear;
        var pixels=new Color[size*size*size];
        for(int b=0;b<size;b++) for(int g=0;g<size;g++) for(int r=0;r<size;r++)
            pixels[g*size*size+b*size+r]=Correct(new Color(r/(float)(size-1),g/(float)(size-1),b/(float)(size-1)),mode);
        lut.SetPixels(pixels); lut.Apply(false,true); return lut;
    }
}
