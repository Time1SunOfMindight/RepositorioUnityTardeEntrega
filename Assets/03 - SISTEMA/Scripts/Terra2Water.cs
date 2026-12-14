using UnityEngine;
public sealed class Terra2Water:MonoBehaviour
{
 Vector3[] vertices;int[] triangles;Bounds bounds;Terra2Safety player;
 void Start(){var mesh=GetComponent<MeshFilter>().sharedMesh;vertices=mesh.vertices;triangles=mesh.triangles;for(int i=0;i<vertices.Length;i++)vertices[i]=transform.TransformPoint(vertices[i]);bounds=GetComponent<Renderer>().bounds;player=FindAnyObjectByType<Terra2Safety>();}
 void Update(){if(player==null)return;var p=player.transform.position;if(p.y>bounds.max.y+.35f||p.x<bounds.min.x||p.x>bounds.max.x||p.z<bounds.min.z||p.z>bounds.max.z)return;for(int i=0;i<triangles.Length;i+=3){var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];float cross(Vector3 u,Vector3 v)=>(u.x*v.z-u.z*v.x);float d=cross(b-a,c-a);if(Mathf.Abs(d)<.0001f)continue;float u=cross(p-a,c-a)/d;float v=cross(b-a,p-a)/d;if(u>=0&&v>=0&&u+v<=1){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=player.spawn;cc.enabled=true;return;}}}
}
