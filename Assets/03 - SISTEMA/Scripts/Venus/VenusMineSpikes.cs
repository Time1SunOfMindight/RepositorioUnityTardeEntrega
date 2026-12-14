using UnityEngine;
public sealed class VenusMineSpikes:MonoBehaviour{
 public BoxCollider deathZone;public bool IsDying{get;private set;}StarterAssets.ThirdPersonController player;
 public bool IsLethalPosition(Vector3 feet)=>deathZone&&deathZone.bounds.Contains(feet+Vector3.up*.1f);
 void Update(){if(IsDying||Time.timeScale<=0)return;if(!player)player=Object.FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(player&&IsLethalPosition(player.transform.position))Kill(player);}
 void OnTriggerEnter(Collider other){var p=other.GetComponentInParent<StarterAssets.ThirdPersonController>();if(p)Kill(p);}
 void Kill(StarterAssets.ThirdPersonController target)
 {
     if (IsDying || !Application.isPlaying || Time.timeScale <= 0f) return;
     IsDying = true;
     VenusDeathScreen.Respawn(target, null, "Queda nos espinhos da mina");
 }
}
