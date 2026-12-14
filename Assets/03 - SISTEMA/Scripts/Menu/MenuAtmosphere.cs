using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

public sealed class MenuAtmosphere : MonoBehaviour
{
    public VideoClip portalVideo;
    public Texture2D stillBackground;
    public AudioClip galaxyMusic;
    public Shader cinemaShader;
    public RawImage screen;
    public VideoPlayer player;
    public AudioSource music;
    RenderTexture texture;
    Material displayMaterial;
    float musicStarted;
    public const float MusicGainDb=-15f;
    public const float FadeInSeconds=2f;
    void Awake()
    {
        if (stillBackground != null) screen.texture=stillBackground;
        else { texture=new RenderTexture(1920,1080,0); texture.Create(); screen.texture=texture; }
        displayMaterial=new Material(cinemaShader!=null ? cinemaShader : Shader.Find("UI/PortalCinema")); screen.material=displayMaterial;
        if (stillBackground == null)
        {
            player=gameObject.AddComponent<VideoPlayer>(); player.clip=portalVideo; player.isLooping=true; player.playOnAwake=false;
            player.renderMode=VideoRenderMode.RenderTexture; player.targetTexture=texture; player.audioOutputMode=VideoAudioOutputMode.None;
            player.waitForFirstFrame=true; player.skipOnDrop=true; player.prepareCompleted+=Prepared; player.Prepare();
        }
        else if (!WorldMenuStyle24.IsArtwork(stillBackground)) MenuStarEffects.Attach(screen.rectTransform);
        music=gameObject.AddComponent<AudioSource>(); GamePreferences.RouteSoundtrack(music); music.clip=Resources.Load<AudioClip>("Audio/Trilhas/Menu - Sol") ?? galaxyMusic; music.loop=true; music.spatialBlend=0; music.volume=0; musicStarted=Time.unscaledTime; music.Play();
    }
    void Prepared(VideoPlayer source) { source.Play(); }
    void Update()
    {
        if(displayMaterial==null) return;
        displayMaterial.SetFloat("_Brightness",1);
        if(music!=null) music.volume=Mathf.Pow(10,MusicGainDb/20f)*Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-musicStarted)/FadeInSeconds));
        var rect=screen.rectTransform.rect; displayMaterial.SetFloat("_ScreenAspect",rect.width/Mathf.Max(1,rect.height));
    }
    void OnDestroy()
    {
        if(player!=null) { player.prepareCompleted-=Prepared; player.Stop(); }
        if(texture!=null) { texture.Release(); Destroy(texture); }
        if(displayMaterial!=null) Destroy(displayMaterial);
    }
}
