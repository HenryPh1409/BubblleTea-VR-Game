using UnityEditor;
using UnityEngine;
namespace MoriTeaV8.EditorTools {
    public static class MoriBake {
        // Optional authoring tool. Never replaces any existing mesh or prefab.
        [MenuItem("Tools/MORI V8/Export native mesh copies")]
        public static void Bake() {
            const string root="Assets/MoriTeaV8";
            var dir=AssetDatabase.GenerateUniqueAssetPath(root+"/NativeMeshes");
            AssetDatabase.CreateFolder(root,dir.Substring(dir.LastIndexOf('/')+1));
            int count=0;
            foreach(var guid in AssetDatabase.FindAssets("t:TextAsset",new[]{root+"/Geometry"})) {
                var path=AssetDatabase.GUIDToAssetPath(guid);
                if(!path.EndsWith(".bytes"))continue;
                var source=AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                var mesh=MoriShape.Decode(source);
                AssetDatabase.CreateAsset(mesh,dir+"/"+source.name+".asset");
                var copy=new GameObject(source.name);
                try{
                    copy.AddComponent<MeshFilter>().sharedMesh=mesh;
                    copy.AddComponent<MeshRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(root+"/Materials/Shop.mat");
                    PrefabUtility.SaveAsPrefabAsset(copy,dir+"/"+source.name+".prefab");
                }finally{Object.DestroyImmediate(copy);}
                ++count;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Mori Tea: exported "+count+" mesh and prefab copies to "+dir);
        }
    }
}
