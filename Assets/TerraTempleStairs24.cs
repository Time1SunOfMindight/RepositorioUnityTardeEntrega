using UnityEngine;
// The imported temple staircase is 47 degrees. Permit that slope only on its central stairway.
public sealed class TerraTempleStairs24 : MonoBehaviour
{
 CharacterController controller;float original;
 void Start(){var player=FindAnyObjectByType<StarterAssets.ThirdPersonController>();if(player){controller=player.GetComponent<CharacterController>();original=controller.slopeLimit;}}
 void LateUpdate(){if(!controller)return;var p=controller.transform.position;bool onStairs=p.x< -5.5f&&p.x> -17.8f&&Mathf.Abs(p.z+32.2f)<2.8f&&p.y>7.5f&&p.y<16;controller.slopeLimit=onStairs?Mathf.Max(original,52):original;}
 void OnDestroy(){if(controller)controller.slopeLimit=original;}
}
