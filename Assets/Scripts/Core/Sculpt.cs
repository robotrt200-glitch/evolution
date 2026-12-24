using UnityEngine;
using System.Collections.Generic;

namespace Evolution.Core
{
    // Vertex alpha is the emissive mask. Each rigid group shares one draw call.
    internal sealed class Sculpt
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        internal static Material paint;
        internal static Color Ink(int hex, float glow=0) =>
            new Color((hex>>16)/255f, ((hex>>8)&255)/255f, (hex&255)/255f, glow);
        public int Point(Vector3 p, Color c)
        {
            points.Add(p);
            colors.Add(c);
            return points.Count-1;
        }
        public void Face(int a,int b,int c)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
        }
        public void Oval(Vector3 p,float x,float y,float z,Color c,float roll=0,float pitch=0,int sides=9)
        {
            var rot=Quaternion.Euler(pitch,0,roll);
            int start=points.Count;
            for(int j=0;j<=6;j++)
            {
                float a=j*Mathf.PI/6, r=Mathf.Sin(a);
                for(int i=0;i<sides;i++)
                {
                    float t=i*2*Mathf.PI/sides;
                    Point(p+rot*new Vector3(x*r*Mathf.Cos(t),y*Mathf.Cos(a),z*r*Mathf.Sin(t)),c);
                    if(j==0) continue;
                    int b=start+j*sides+i, d=start+j*sides+(i+1)%sides;
                    if(j>1) Face(b-sides,d-sides,b);
                    if(j<6) Face(b,d-sides,d);
                }
            }
        }
        public void Horn(Vector3 a,Vector3 b,float width,Color c)
        {
            var rot=Quaternion.FromToRotation(Vector3.up,b-a);
            int apex=Point(b,c);
            for(int i=0;i<8;i++)
            {
                float t=i*Mathf.PI/4;
                Point(a+rot*new Vector3(Mathf.Cos(t)*width,0,Mathf.Sin(t)*width),c);
                Face(apex,apex+1+(i+1)%8,apex+1+i);
            }
        }
        public Transform Make(Transform parent,string name)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            var mesh=new Mesh {name=name};
            if(points.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=paint;
            return obj.transform;
        }
        public static void Release(Transform root)
        {
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
                Object.Destroy(filter.sharedMesh);
            Object.Destroy(root.gameObject);
        }
    }
}
