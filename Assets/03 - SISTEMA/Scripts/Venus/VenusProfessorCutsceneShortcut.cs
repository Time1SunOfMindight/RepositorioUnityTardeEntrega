#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
public sealed class VenusProfessorCutsceneShortcut : MonoBehaviour
{
 static VenusProfessorCutsceneShortcut instance;
 static bool pending;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetState(){instance=null;pending=false;}
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot(){if(instance)return;var host=new GameObject("Atalho cutscene final - F8");DontDestroyOnLoad(host);instance=host.AddComponent<VenusProfessorCutsceneShortcut>();}
 void OnEnable(){SceneManager.sceneLoaded+=OnSceneLoaded;}
 void OnDisable(){SceneManager.sceneLoaded-=OnSceneLoaded;}
 void Update(){if(pending||Time.timeScale<=0||Keyboard.current==null||!Keyboard.current.f8Key.wasPressedThisFrame)return;pending=true;Time.timeScale=1;if(SceneManager.GetActiveScene().name=="Venus_TorreCentral")StartCoroutine(PlayAfterArrival());else if(Application.CanStreamedLevelBeLoaded("Venus_TorreCentral"))SceneManager.LoadScene("Venus_TorreCentral");else{pending=false;Debug.LogError("Venus_TorreCentral não está habilitada para carregar.");}}
 void OnSceneLoaded(Scene scene,LoadSceneMode mode){if(pending&&mode!=LoadSceneMode.Additive&&scene.name=="Venus_TorreCentral")StartCoroutine(PlayAfterArrival());}
 IEnumerator PlayAfterArrival(){yield return new WaitForSecondsRealtime(4.2f);float waited=0;VenusCoreSequence19 sequence=null;while(waited<8&&!sequence){sequence=FindAnyObjectByType<VenusCoreSequence19>();if(!sequence){waited+=.1f;yield return new WaitForSecondsRealtime(.1f);}}bool started=sequence&&sequence.TryActivateForProfessorDemo();pending=false;if(!started)Debug.LogError("F8 não conseguiu iniciar a cutscene final da Torre Central.");}
}
#endif