using UnityEngine;

// A small pose-space fabric clearance layer. Original mesh and skin weights
// stay intact; only the skirt copy is adjusted around the animated legs.
[DefaultExecutionOrder(300)]
public sealed class SkirtLegClearance : MonoBehaviour
{
 public SkinnedMeshRenderer skirt;
 public float thighRadius=.135f,shinRadius=.105f,fabricGap=.035f;
 Animator body;Mesh original,cloth;Vector3[] rest,vertices,offsets;BoneWeight[] weights;Matrix4x4[] bind,skin;
 Transform hips,leftThigh,leftShin,leftFoot,rightThigh,rightShin,rightFoot;
 public float MaximumDisplacement {get;private set;}
 void Awake(){Initialize();}
 void Initialize(){
  body=GetComponent<Animator>();if(!body||!body.isHuman||!skirt||!skirt.sharedMesh)return;
  hips=body.GetBoneTransform(HumanBodyBones.Hips);leftThigh=body.GetBoneTransform(HumanBodyBones.LeftUpperLeg);leftShin=body.GetBoneTransform(HumanBodyBones.LeftLowerLeg);leftFoot=body.GetBoneTransform(HumanBodyBones.LeftFoot);rightThigh=body.GetBoneTransform(HumanBodyBones.RightUpperLeg);rightShin=body.GetBoneTransform(HumanBodyBones.RightLowerLeg);rightFoot=body.GetBoneTransform(HumanBodyBones.RightFoot);
  original=skirt.sharedMesh;cloth=Instantiate(original);cloth.name=original.name+" / dynamic fabric clearance";cloth.MarkDynamic();rest=original.vertices;vertices=new Vector3[rest.Length];offsets=new Vector3[rest.Length];weights=original.boneWeights;bind=original.bindposes;skin=new Matrix4x4[bind.Length];skirt.sharedMesh=cloth;
  foreach(var copy in GetComponentsInChildren<SkinnedMeshRenderer>(true))if(copy!=skirt&&copy.sharedMesh==original&&copy.name.Contains("Contorno"))copy.sharedMesh=cloth;
  var bounds=skirt.localBounds;bounds.Expand(.8f);skirt.localBounds=bounds;
 }
 static Matrix4x4 Weighted(Matrix4x4 a,float weight,Matrix4x4 sum){for(int i=0;i<16;i++)sum[i]+=a[i]*weight;return sum;}
 static Vector3 Push(Vector3 point,Vector3 a,Vector3 b,float radius,Vector3 forward){
  var ab=b-a;float t=Mathf.Clamp01(Vector3.Dot(point-a,ab)/Mathf.Max(.0001f,ab.sqrMagnitude));var nearest=a+ab*t;var d=point-nearest;float required=radius*radius-d.y*d.y;if(required<=0)return point;
  var horizontal=new Vector3(d.x,0,d.z);float length=horizontal.magnitude;float target=Mathf.Sqrt(required);if(length>=target)return point;
  var direction=length>.0001f?horizontal/length:forward;return point+direction*(target-length);
 }
 void LateUpdate(){
  if(!cloth||!skirt||!hips)return;
  for(int i=0;i<skin.Length;i++)skin[i]=skirt.bones[i].localToWorldMatrix*bind[i];MaximumDisplacement=0;
  float release=Mathf.Exp(-Mathf.Min(Time.deltaTime,.05f)*14f);
  for(int i=0;i<rest.Length;i++){
   var w=weights[i];var matrix=Matrix4x4.zero;matrix=Weighted(skin[w.boneIndex0],w.weight0,matrix);matrix=Weighted(skin[w.boneIndex1],w.weight1,matrix);matrix=Weighted(skin[w.boneIndex2],w.weight2,matrix);matrix=Weighted(skin[w.boneIndex3],w.weight3,matrix);
   var raw=matrix.MultiplyPoint3x4(rest[i]);float free=Mathf.Clamp01((hips.position.y+.02f-raw.y)/.22f);
   if(free<=0){vertices[i]=rest[i];offsets[i]=Vector3.zero;continue;}
   var point=raw+offsets[i]*release;
   for(int pass=0;pass<3;pass++){
    point=Push(point,leftThigh.position,leftShin.position,thighRadius+fabricGap,transform.forward);
    point=Push(point,rightThigh.position,rightShin.position,thighRadius+fabricGap,transform.forward);
    point=Push(point,leftShin.position,leftFoot.position,shinRadius+fabricGap,transform.forward);
    point=Push(point,rightShin.position,rightFoot.position,shinRadius+fabricGap,transform.forward);
   }
   var shift=point-raw;shift.y=0;shift=Vector3.ClampMagnitude(shift,.32f)*free;offsets[i]=shift;MaximumDisplacement=Mathf.Max(MaximumDisplacement,shift.magnitude);vertices[i]=matrix.inverse.MultiplyPoint3x4(raw+shift);
  }
  cloth.vertices=vertices;cloth.RecalculateNormals();
 }
 void OnDestroy(){if(skirt&&original)skirt.sharedMesh=original;if(cloth)Destroy(cloth);}
}
