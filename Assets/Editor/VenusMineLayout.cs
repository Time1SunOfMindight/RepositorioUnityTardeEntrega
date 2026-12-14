using System;using System.Collections.Generic;using System.Linq;using UnityEngine;
public static class VenusMineLayout {
 public const int Size=5;public const float Cell=7;
 public static readonly Vector2Int[][] Branches={
 new[]{new Vector2Int(0,0),new Vector2Int(0,1),new Vector2Int(1,1),new Vector2Int(1,2),new Vector2Int(2,2),new Vector2Int(2,1),new Vector2Int(3,1),new Vector2Int(3,2),new Vector2Int(3,3),new Vector2Int(2,3),new Vector2Int(2,4),new Vector2Int(3,4),new Vector2Int(4,4)},
 new[]{new Vector2Int(0,0),new Vector2Int(1,0),new Vector2Int(2,0),new Vector2Int(3,0),new Vector2Int(4,0)},
 new[]{new Vector2Int(0,1),new Vector2Int(0,2),new Vector2Int(0,3),new Vector2Int(1,3),new Vector2Int(1,4),new Vector2Int(0,4)},
 new[]{new Vector2Int(3,1),new Vector2Int(4,1),new Vector2Int(4,2),new Vector2Int(4,3)}};
 public static Vector3 Center(int x,int z)=>new Vector3((x-2)*Cell,0,(z-2)*Cell);
 public static bool Open(Vector2Int a,Vector2Int b){foreach(var branch in Branches)for(int i=1;i<branch.Length;i++)if((branch[i-1]==a&&branch[i]==b)||(branch[i-1]==b&&branch[i]==a))return true;return false;}
 public static void Validate(){var visited=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();queue.Enqueue(Vector2Int.zero);while(queue.Count>0){var a=queue.Dequeue();if(!visited.Add(a))continue;foreach(var d in new[]{Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right}){var b=a+d;if(b.x>=0&&b.y>=0&&b.x<Size&&b.y<Size&&Open(a,b))queue.Enqueue(b);}}if(visited.Count!=25||!visited.Contains(new Vector2Int(4,4)))throw new Exception("Galerias desconectadas");}
}
