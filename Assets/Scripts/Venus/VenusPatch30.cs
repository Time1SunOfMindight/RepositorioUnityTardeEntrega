using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Unity.VisualScripting.Antlr3.Runtime;
using static UnityEngine.Audio.GeneratorInstance;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

using UnityEngine.Analytics;
using static Unity.Burst.Intrinsics.X86;
using Unity.VisualScripting;


using TMPro;


#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

[DefaultExecutionOrder(20000)]
public class VenusPatch30 : MonoBehaviour
{
    public const string RestoredKey = "Venus.Restored30", ArtifactKey = "Venus.Artifact30"; static Vector3 entry; static Quaternion entryRot; static bool pendingReturn; static string previous = ""; GameObject exit; float next; bool loading;
    public static bool Restored => PlayerPrefs.GetInt(RestoredKey, 0) == 1;
    public static void CompleteRestoration() { PlayerPrefs.SetInt(RestoredKey, 1); CampaignProgress26.Data.stage = Mathf.Max(1, CampaignProgress26.Data.stage); CampaignProgress26.Save(); }
    public static void Remember(VenusStructureDoor door) { var p = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); if (!p) return; if (!door.isReturn) { PlayerPrefs.SetString("Venus.Entrance30." + door.destinationScene, JsonUtility.ToJson(new Entry30 { p = p.transform.position, r = p.transform.rotation })); PlayerPrefs.Save(); } else if (door.destinationScene == "FaseVenus") { var saved = JsonUtility.FromJson<Entry30>(PlayerPrefs.GetString("Venus.Entrance30." + door.gameObject.scene.name, "")); if (saved != null) { entry = saved.p; entryRot = saved.r; pendingReturn = true; } } }
    [Serializable] class Entry30 { public Vector3 p; public Quaternion r; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { var g = new GameObject("Correcoes de Venus - fluxo e cursor"); DontDestroyOnLoad(g); g.AddComponent<VenusPatch30>(); }
    void Awake() { SceneManager.sceneLoaded += Loaded; }
    void OnDestroy() { SceneManager.sceneLoaded -= Loaded; }
    void Loaded(Scene s, LoadSceneMode mode) { if (mode == LoadSceneMode.Additive) return; string old = previous; previous = s.name; exit = null; loading = false; StartCoroutine(Configure(s, old)); }
    IEnumerator Configure(Scene s, string old)
    {
        yield return null; yield return null; var p = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); if (!p) yield break; if (s.name == "FaseVenus" && pendingReturn && !VenusCoreSequence19.IsCinematic) { pendingReturn = false; var c = p.GetComponent<CharacterController>(); bool ce = c && c.enabled; if (c) c.enabled = false; p.transform.SetPositionAndRotation(entry, entryRot); if (c) c.enabled = ce; Physics.SyncTransforms(); }
        if (CampaignProgress26.IsLobby(s.name) && (old == "menu" || old == "Loading")) { yield return new WaitForSecondsRealtime(1); if (!LobbyOpening.IsActive && !LobbyReturnArrival.IsActive && CampaignProgress26.Data.stage == 0) new GameObject("Abertura de Lactarys").AddComponent<LobbyOpening>(); }
        if (s.name == "Venus_TorreCentral") { var seq = UnityEngine.Object.FindAnyObjectByType<VenusCoreSequence19>(); if (seq) { foreach (var c in seq.leverPivot.GetComponentsInChildren<Collider>()) c.enabled = false;  var bounds = seq.core.GetComponent<Renderer>().bounds; var g = new GameObject("Hitbox ajustada do nucleo", typeof(BoxCollider)); g.transform.position = bounds.center; g.GetComponent<BoxCollider>().size = new Vector3(Mathf.Min(3.2f, bounds.size.x), bounds.size.y, Mathf.Min(3.2f, bounds.size.z)); } Boundary(new Vector3(-13.2f, 3.8f, 2), new Vector3(.4f, 7.6f, 32), false); Boundary(new Vector3(13.2f, 3.8f, 2), new Vector3(.4f, 7.6f, 32), false); Boundary(new Vector3(0, 3.8f, 18), new Vector3(26.5f, 7.6f, .4f), false); Boundary(new Vector3(-7.6f, 3.8f, -14), new Vector3(11.2f, 7.6f, .4f), true); Boundary(new Vector3(7.6f, 3.8f, -14), new Vector3(11.2f, 7.6f, .4f), true); Boundary(new Vector3(-2.1f, 3.8f, -15.6f), new Vector3(.3f, 7.6f, 3.2f), true); Boundary(new Vector3(2.1f, 3.8f, -15.6f), new Vector3(.3f, 7.6f, 3.2f), true); }
        if (s.name == "Venus_Fortaleza") { foreach (var door in UnityEngine.Object.FindObjectsByType<VenusStructureDoor>().Where(d => d.isReturn)) { var center = door.passageVolume ? door.passageVolume.bounds.center : door.transform.position + Vector3.up; foreach (var c in UnityEngine.Object.FindObjectsByType<Collider>()) { if (c.transform.IsChildOf(door.transform) || c.GetComponentInParent<StarterAssets.ThirdPersonController>() || c.isTrigger) continue; if (c.bounds.Contains(center) && c.bounds.size.y > 2 && c.bounds.size.x < 15) { c.enabled = false; } } } }
        if (s.name == "FaseVenus" && (Restored || CampaignProgress26.Data.stage>=4)) { var marker = GameObject.Find("Campanha26_Carta"); Vector3 pos = marker ? marker.transform.position : new Vector3(-2, 2.1f, -61); pos += Vector3.back * 2; var floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder); floor.name = "Passagem de regresso ao dominio"; floor.transform.position = pos + Vector3.up * .03f; floor.transform.localScale = new Vector3(2.4f, .025f, 2.4f); Destroy(floor.GetComponent<Collider>()); var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = new Color(.08f, .7f, .9f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.1f, .65f, 1) * 2); floor.GetComponent<Renderer>().material = m; exit = floor; }
    }
    static void Boundary(Vector3 p, Vector3 size, bool visible) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Fechamento da sala de controle"; g.transform.position = p; g.transform.localScale = size; if (!visible) Destroy(g.GetComponent<Renderer>()); else { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color = new Color(.35f, .42f, .44f); g.GetComponent<Renderer>().material = m; } }
    void Update() {  var p = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); if (!p) return; if (exit && !loading && !CampaignFlow26.ModalOpen && Time.timeScale>0 && Vector3.Distance(p.transform.position, exit.transform.position) < 1.45f && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) { loading = true; LobbyReturnArrival.PrepareReturn("FaseVenus"); SceneManager.LoadScene(CampaignProgress26.LobbyScene); } }
    void LateUpdate() { if (!Application.isFocused) return; var name = SceneManager.GetActiveScene().name; var p = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); bool cinematic = LobbyOpening.IsActive || VenusCoreSequence19.IsCinematic; bool play = p && p.enabled && Time.timeScale > 0 && !CampaignFlow26.ModalOpen && !Terra2MoleculePuzzle.AnyOpen && !VenusLabRiddle.ModalOpen; bool inventory = VenusInventoryState30.IsOpen; bool locked = name != "menu" && name != "Loading" && !inventory && (play || cinematic); Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !locked; }
    void OnGUI() { var p = UnityEngine.Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>(); if (!p) return; string text = exit && Vector3.Distance(p.transform.position, exit.transform.position) < 1.6f ? "[E] Voltar ao seu domínio" : ""; if (text != "") GUI.Box(new Rect(Screen.width / 2 - 270, Screen.height - 120, 540, 55), text); }
}
