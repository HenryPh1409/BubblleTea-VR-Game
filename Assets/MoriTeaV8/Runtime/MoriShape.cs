using UnityEngine;
using UnityEngine.Rendering;
namespace MoriTeaV8 {
    // Local-space geometry. Each record stores three XYZ triplets in signed
    // little-endian units of 1/3000 m, followed by three sRGB colour bytes.
    [ExecuteAlways, DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
    public sealed class MoriShape : MonoBehaviour {
        public TextAsset geometry;
        Mesh owned;
        static float Read(byte[] b, int i) {
            return unchecked((short)(b[i] | b[i+1]<<8)) / 3000f;
        }
        public static Mesh Decode(TextAsset source) {
            var b=source.bytes;
            if (b.Length==0 || b.Length%21!=0) throw new System.FormatException(source.name);
            int n=b.Length/7;
            var v=new Vector3[n]; var c=new Color32[n]; var t=new int[n];
            for (int o=0, i=0;o<b.Length;o+=21) {
                var color=new Color32(b[o+18],b[o+19],b[o+20],255);
                for(int j=o;j<o+18;j+=6) {
                    v[i]=new Vector3(Read(b,j),Read(b,j+2),Read(b,j+4));
                    c[i]=color;t[i]=i;i++;
                }
            }
            var mesh=new Mesh {name=source.name};
            if(n>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.vertices=v;mesh.colors32=c;mesh.triangles=t;
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }
        void OnEnable() {
            var filter=GetComponent<MeshFilter>();
            if (geometry==null || filter.sharedMesh!=null) return;
            owned=Decode(geometry);owned.hideFlags=HideFlags.DontSave;
            filter.sharedMesh=owned;
        }
        void OnDestroy() {
            if(owned==null) return;
            if(Application.isPlaying)Destroy(owned);else DestroyImmediate(owned);
        }
    }
}
