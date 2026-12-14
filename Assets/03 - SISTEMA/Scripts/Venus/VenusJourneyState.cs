using UnityEngine;
[DefaultExecutionOrder(11000)]
public sealed class VenusJourneyState : MonoBehaviour {
 public static bool HasTorch {get;private set;}
 public static bool TorchEquipped {get;private set;}
 public static int Stage => VenusFortressChest.LaboratoryKeyInserted?3:VenusFortressChest.HasLaboratoryKey?2:HasTorch?1:0;
 GameObject carried;Transform player,upper,lower,hand;Animator animator;float next;Light glow;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Init(){HasTorch=TorchEquipped=false;UnityEngine.SceneManagement.SceneManager.sceneLoaded-=CleanSavedTorch;UnityEngine.SceneManagement.SceneManager.sceneLoaded+=CleanSavedTorch;var g=new GameObject("Progressao de Venus - inventario");DontDestroyOnLoad(g);g.AddComponent<VenusJourneyState>();}
 static void CleanSavedTorch(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode){foreach(var root in scene.GetRootGameObjects()){if(root.name=="QA tocha"||root.name=="QA camera"){root.SetActive(false);Dispose(root);continue;}foreach(var t in root.GetComponentsInChildren<Transform>(true)){if(t.name=="Wooden Torch - Quaternius - mao esquerda"||t.name=="Tocha da mina - equipada"){t.gameObject.SetActive(false);Dispose(t.gameObject);}}}}
 public static void CollectTorch(){HasTorch=TorchEquipped=true;}
 public static void EquipTorch(bool equip){TorchEquipped=HasTorch&&equip;}
 void Bind(){var p=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();var found=p?p.transform:null;if(found==player&&hand)return;if(carried){Dispose(carried);carried=null;}player=found;hand=upper=lower=null;if(!player)return;animator=player.GetComponentInChildren<Animator>();if(animator&&animator.isHuman){hand=animator.GetBoneTransform(HumanBodyBones.RightHand);upper=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);lower=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);}}
 static void Dispose(UnityEngine.Object obj){if(!obj)return;if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);}
 void MakeTorch(Vector3 position, Quaternion rotation)
 {
    var prefab = Resources.Load<GameObject>("Venus/WoodenTorch");
    if (!prefab)
    {
        Debug.LogError("Prefab da tocha WoodenTorch nao encontrado.");
        return;
    }

    carried = Instantiate(prefab, position, rotation, hand);
    carried.name = "Wooden Torch - Quaternius - mao direita";
    glow = carried.GetComponentInChildren<Light>();

    foreach (var emitter in carried.GetComponentsInChildren<ParticleSystem>())
    {
        emitter.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = emitter.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.gravityModifier = 0f;
        if (emitter.name == "Fogo - chamas")
        {
            main.startSizeMultiplier *= .70f;
            main.startLifetimeMultiplier *= .72f;
            main.startColor = new Color(1f, 1f, 1f, .73f);
        }
        emitter.Play(false);
    }
 }

 void LateUpdate()
 {
    if (Time.unscaledTime >= next || !player || !hand)
    {
        next = Time.unscaledTime + 1f;
        Bind();
    }

    if (VenusFinalPass22.Busy || !HasTorch || !TorchEquipped || !player || !hand)
    {
        if (carried) carried.SetActive(false);
        return;
    }

        Quaternion rotation = Quaternion.LookRotation(player.forward, Vector3.up) * Quaternion.Euler(0f, 140f, -20f);
        if (upper && lower)
    {
        var restTarget=player.TransformPoint(new Vector3(.38f, 1.27f, .38f));
        var target=VenusSecretPassage.TorchTarget;
        Solve(target?Vector3.Lerp(restTarget,VenusTorchContact23.Reach(target,carried,hand,animator,player),VenusSecretPassage.TorchBlend):restTarget);
        // Orient the wrist using the rig's palm axes, rather than forcing the bone to world identity.
        var index=animator.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        var little=animator.GetBoneTransform(HumanBodyBones.RightLittleProximal);
        if(index&&little){
            Vector3 fingers=hand.InverseTransformDirection((index.position+little.position)*.5f-hand.position);
            Vector3 across=hand.InverseTransformDirection(index.position-little.position);
            if(fingers.sqrMagnitude>.00001f&&Vector3.Cross(fingers,across).sqrMagnitude>.0000001f)
                hand.rotation=Quaternion.LookRotation(player.forward,player.right)*Quaternion.Inverse(Quaternion.LookRotation(fingers,across));
        }
    }

        Vector3 position = hand.position + player.forward * 0.05f - Vector3.up * 0.02f;
        if (!carried) MakeTorch(position, rotation);
    if (!carried) return;

    carried.transform.SetPositionAndRotation(position, rotation); VenusTorchContact23.Align(carried,hand,animator);
    if (!carried.activeSelf) carried.SetActive(true);
    if (glow)
    {
        bool fortress = player.gameObject.scene.name == "Venus_Fortaleza";
        glow.range = fortress ? 7.5f : 10f;
        glow.intensity = (fortress ? 2.6f : 2.8f) + Mathf.Sin(Time.time * 9f) * .12f;
        glow.color = fortress ? new Color(1f, .74f, .45f) : new Color(1f, .62f, .25f);
    }
 }
 void Solve(Vector3 target){Vector3 shoulder=upper.position;float a=Vector3.Distance(shoulder,lower.position),b=Vector3.Distance(lower.position,hand.position);Vector3 delta=target-shoulder;float length=Mathf.Clamp(delta.magnitude,.02f,a+b-.002f);Vector3 dir=delta.normalized;Vector3 pole=Vector3.ProjectOnPlane(player.right+Vector3.down*.5f,dir).normalized;float along=(a*a-b*b+length*length)/(2*length);float height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));Vector3 elbow=shoulder+dir*along+pole*height;upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,elbow-upper.position)*upper.rotation;lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,shoulder+dir*length-lower.position)*lower.rotation;}
 void OnDestroy(){if(carried)Dispose(carried);}
}


