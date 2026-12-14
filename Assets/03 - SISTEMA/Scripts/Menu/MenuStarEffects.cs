using UnityEngine;
using UnityEngine.UI;

/// <summary>Subtle twinkles and rare shooting stars over the static menu sky.</summary>
public sealed class MenuStarEffects : MonoBehaviour
{
    Image[] twinkles;
    RectTransform[] meteors;
    float[] phases;
    float nextMeteor;

    public static void Attach(RectTransform parent)
    {
        if (parent.GetComponentInChildren<MenuStarEffects>(true) != null) return;
        var root = new GameObject("Estrelas vivas do menu", typeof(RectTransform), typeof(MenuStarEffects));
        root.transform.SetParent(parent, false);
        var rect = (RectTransform)root.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void Awake()
    {
        Random.InitState(2411);
        twinkles = new Image[20]; phases = new float[twinkles.Length];
        for (int i = 0; i < twinkles.Length; i++)
        {
            twinkles[i] = Dot("Brilho discreto", new Vector2(Random.Range(-.47f,.47f), Random.Range(-.43f,.43f)), Random.Range(2f,5f), new Color(.72f,.82f,1f,Random.Range(.15f,.52f)));
            phases[i] = Random.value * 6.283f;
        }
        meteors = new RectTransform[2];
        for (int i = 0; i < meteors.Length; i++)
        {
            var image = Dot("Estrela cadente", new Vector2(-1, -1), 1, new Color(.78f,.86f,1f,0));
            var r = image.rectTransform; r.sizeDelta = new Vector2(92, 1.4f); r.localRotation = Quaternion.Euler(0,0,-27); meteors[i] = r;
        }
        nextMeteor = Time.unscaledTime + 3f;
    }

    Image Dot(string name, Vector2 anchor, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(transform, false);
        var image = go.GetComponent<Image>(); image.sprite = null; image.color = color; image.raycastTarget = false;
        var rect = image.rectTransform; rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f); rect.anchoredPosition = new Vector2(anchor.x * 1920, anchor.y * 1080); rect.sizeDelta = new Vector2(size,size);
        return image;
    }

    void Update()
    {
        float time = Time.unscaledTime;
        for (int i = 0; i < twinkles.Length; i++)
        {
            var color = twinkles[i].color;
            color.a = Mathf.Lerp(.08f,.62f,(Mathf.Sin(time*(.85f+i%3*.22f)+phases[i])+1)*.5f);
            twinkles[i].color = color;
        }
        if (time >= nextMeteor)
        {
            var meteor = meteors[Random.Range(0, meteors.Length)];
            meteor.gameObject.SetActive(true);
            meteor.anchoredPosition = new Vector2(Random.Range(-400f,650f),Random.Range(100f,430f));
            StartCoroutine(Shoot(meteor));
            nextMeteor = time + Random.Range(8f,15f);
        }
    }

    System.Collections.IEnumerator Shoot(RectTransform meteor)
    {
        var image = meteor.GetComponent<Image>();
        Vector2 start = meteor.anchoredPosition, end = start + new Vector2(270,-135);
        for(float t=0;t<.65f;t+=Time.unscaledDeltaTime)
        {
            float p=t/.65f; meteor.anchoredPosition=Vector2.Lerp(start,end,p); var c=image.color;c.a=Mathf.Sin(p*Mathf.PI)*.62f;image.color=c; yield return null;
        }
        meteor.gameObject.SetActive(false);
    }
}
