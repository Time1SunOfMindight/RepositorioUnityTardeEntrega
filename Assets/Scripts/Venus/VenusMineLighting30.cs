using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class VenusMineLighting30 : MonoBehaviour
{
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
 static void Install(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
 static void Loaded(Scene scene,LoadSceneMode mode){if(mode==LoadSceneMode.Single&&scene.name=="Venus_Mina")new GameObject("Luz ambiente da mina").AddComponent<VenusMineLighting30>();}
 IEnumerator Start(){yield return null;yield return null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.28f,.29f,.32f);RenderSettings.ambientIntensity=1f;}
}
