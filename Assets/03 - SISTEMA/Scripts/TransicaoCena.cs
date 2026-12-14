using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class TransicaoCena : MonoBehaviour
{
    public static TransicaoCena instance;
    public Image fade;
    public float tempoEscurecer = 1f;
    public float tempoClarear = 4f; // esse agora é SÓ pro Loading

    void Awake()
    {
        if(fade)fade.raycastTarget=false;
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    void Start()
    {
        if(fade)fade.raycastTarget=false;
        fade.color = new Color(0, 0, 0, 0);
    }

    public void TrocarCena(string nomeDaCena)
    {
        StartCoroutine(FazerFade(nomeDaCena));
    }

    IEnumerator FazerFade(string cena)
    {
        // ESCURECE sempre que sai da fase
        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / tempoEscurecer;
            fade.color = new Color(0, 0, 0, t);
            yield return null;
        }

        SceneManager.LoadScene(cena);
        yield return new WaitForSeconds(0.1f);

        // SÓ CLAREIA SE FOR A CENA DE LOADING
        if (cena == "Loading")
        {
            float t2 = 1;
            while (t2 > 0)
            {
                t2 -= Time.deltaTime / tempoClarear;
                fade.color = new Color(0, 0, 0, t2);
                yield return null;
            }
        }

        // Se for qualquer outra fase, já entra clara direto
        fade.color = new Color(0, 0, 0, 0);
    }
}