using UnityEngine;
public sealed class VenusMechanicalTrap:MonoBehaviour{
 public enum Kind{Arrows,Spikes,Pendulum}public Kind kind;public Transform[] moving;public Transform checkpoint;public float phaseOffset,period=2.45f,damage=20;public float width=7;public Renderer warning;
 public float arrowWarning=.65f,arrowTravel=.18f,arrowCooldown=2.4f;
 public int HitCount{get;private set;}public bool HazardActive{get;private set;}public bool IsWarning{get;private set;}
 float lastHit=-10,shotAt=-100,readyAt;Transform player;MaterialPropertyBlock block;
 void Update(){if(Time.timeScale<=0)return;if(!player){var p=FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(p)player=p.transform;}float phase=Mathf.Repeat(Time.time+phaseOffset,period);float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,.63f,phase))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.1f,1.23f,phase)));HazardActive=IsWarning=false;Vector3 point=player?transform.InverseTransformPoint(player.position):Vector3.one*10000;bool hit=false;
 if(kind==Kind.Spikes){foreach(var t in moving){var p=t.localPosition;p.y=Mathf.Lerp(-1.1f,.05f,rise);t.localPosition=p;}HazardActive=rise>.6f;IsWarning=phase>.2f&&phase<.55f&&Mathf.Abs(point.z)<3&&Mathf.Abs(point.x)<width*.5f;hit=HazardActive&&Mathf.Abs(point.x)<width*.5f&&Mathf.Abs(point.z)<1.1f&&point.y<1.05f&&point.y>-.5f;}
 else if(kind==Kind.Arrows){if(Time.time>=readyAt&&Mathf.Abs(point.x)<width*.5f&&Mathf.Abs(point.z)<3.5f&&Mathf.Abs(point.y)<2){shotAt=Time.time+arrowWarning;readyAt=shotAt+arrowCooldown;}IsWarning=Time.time<shotAt&&Time.time>=shotAt-arrowWarning&&Mathf.Abs(point.z)<5;for(int i=0;i<moving.Length;i++){float age=Time.time-shotAt-i*.075f;float previous=age-Time.deltaTime;bool visible=age>=0&&age<=arrowTravel;moving[i].gameObject.SetActive(visible);var p=moving[i].localPosition;p.x=Mathf.Lerp(-width*.5f,width*.5f,Mathf.Clamp01(age/arrowTravel));moving[i].localPosition=p;if(age>=0&&previous<=arrowTravel){HazardActive=true;float from=Mathf.Lerp(-width*.5f,width*.5f,Mathf.Clamp01(previous/arrowTravel));float to=p.x;if(point.x>=from-.3f&&point.x<=to+.3f&&Mathf.Abs(point.z-p.z)<.35f&&point.y<p.y+.25f&&point.y+1.7f>p.y)hit=true;}}}
 else{float angle=Mathf.Sin((Time.time+phaseOffset)*1.65f)*65;moving[0].localRotation=Quaternion.Euler(0,0,angle);var head=moving[0].TransformPoint(new Vector3(0,-3.8f,0));var p=transform.InverseTransformPoint(head);HazardActive=Mathf.Abs(angle)<55;hit=HazardActive&&Mathf.Abs(point.x-p.x)<.65f&&Mathf.Abs(point.z-p.z)<.5f&&point.y+1.65f>p.y-.45f&&point.y<p.y+.45f;}
 if(warning){block??=new MaterialPropertyBlock();block.SetColor("_EmissionColor",IsWarning?new Color(.35f,.08f,.01f):Color.black);warning.SetPropertyBlock(block);}
 var dodge=player?player.GetComponent<Terra2Dodge>():null;
 if(hit&&Time.time>lastHit+.9f&&player&&!(dodge&&dodge.IsInvulnerable)&&player.GetComponent<StarterAssets.ThirdPersonController>().enabled){var health=PlayerStatusHUD.Instance;if(!health)return;lastHit=Time.time;HitCount++;health.TakeDamage(damage);if (health.Health <= 0)
 {
     var movement = player.GetComponent<StarterAssets.ThirdPersonController>();
     string cause = kind == Kind.Arrows ? "Atingido pelas flechas" : kind == Kind.Spikes ? "Atingido pelos espinhos" : "Atingido pelo machado";
     VenusDeathScreen.Respawn(movement, checkpoint, cause);
 }}
 }
 void OnGUI(){if(!IsWarning||Time.timeScale<=0)return;var style=new GUIStyle(GUI.skin.box){font=GameTypography.Body,fontSize=Mathf.RoundToInt(Mathf.Clamp(Screen.height/40f,18,28)*GamePreferences.TextMultiplier),alignment=TextAnchor.MiddleCenter};style.normal.textColor=new Color(1,.8f,.4f);float width=Mathf.Min(490,Screen.width-30);GUI.Box(new Rect((Screen.width-width)/2,Screen.height*.68f,width,58),kind==Kind.Arrows?"FLECHAS!  Esquive: Q / botão direito":"ESPINHOS!  Afaste-se ou pule",style);}
}
