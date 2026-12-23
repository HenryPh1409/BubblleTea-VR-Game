using UnityEditor;
using UnityEngine;
using System;
using System.Collections.Generic;
namespace MoriTeaV8.EditorTools
{
    public static class MoriStationTools
    {
        [MenuItem("Tools/MORI V8/Enable XR Hands input")]
        static void EnableHands()
        {
#if MORI_XR_HANDS
            Debug.Log("MORI V8 pinch input is compiled. Check that your OpenXR hand tracking provider is active.");
#else
            bool installed=false;
            foreach(var package in UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages())
                if(package.name=="com.unity.xr.hands"){installed=true;break;}
            if(!installed){
                Debug.LogWarning("Install XR Hands through Package Manager before enabling pinch input.");
                return;
            }
            var group=BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);
            string symbols=PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
            var list=new HashSet<string>(symbols.Split(';'));
            if(!list.Contains("MORI_XR_HANDS"))
                PlayerSettings.SetScriptingDefineSymbolsForGroup(group,
                    (symbols.Length>0?symbols+";":"")+"MORI_XR_HANDS");
            Debug.Log("Pinch input enabled for "+group+". Enable hand tracking in your OpenXR features.");
#endif
        }
        // New projects already contain the station tags. When the portable
        // package lands in another project, append the missing MORI tags once.
        // Do not replace the project's TagManager, tags, sorting layers or layers.
        [InitializeOnLoadMethod]
        static void OnLoad()
        {
            EditorApplication.delayCall += RegisterAfterImport;
        }
        static void RegisterAfterImport()
        {
            const string key="MoriTeaV8_Tags_1";
            if (SessionState.GetBool(key,false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/MoriTeaV8/Runtime/MoriZone.cs")) return;
            Register();
            SessionState.SetBool(key,true);
        }
        [MenuItem("Tools/MORI V8/Register station tags")]
        public static void Register()
        {
            var files=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if(files.Length==0)return;
            var manager=new SerializedObject(files[0]);
            var tags=manager.FindProperty("tags");
            if(tags==null || !tags.isArray)return;
            var entries=new HashSet<string>();
            for(int i=0;i<tags.arraySize;i++)entries.Add(tags.GetArrayElementAtIndex(i).stringValue);
            int added=0;
            foreach(string id in Enum.GetNames(typeof(TeaStation)))
            {
                string tag="Mori_"+id+"Zone";
                if(entries.Contains(tag))continue;
                int n=tags.arraySize;tags.InsertArrayElementAtIndex(n);
                tags.GetArrayElementAtIndex(n).stringValue=tag;added++;
            }
            if(added>0)
            {
                manager.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(files[0]);
                Debug.Log("MORI V8 added "+added+" station tags. Player and MainCamera use Unity's built-in tags.");
            }
        }
        [MenuItem("Tools/MORI V8/Run 10-zone Play Mode test")]
        static void Test()
        {
            if(!Application.isPlaying){ Debug.LogWarning("Open MoriTea_Demo and press Play first.");return; }
            var demo=UnityEngine.Object.FindObjectOfType<MoriDemo>();
            if(!demo){Debug.LogError("MoriTea_Demo is not open.");return;}
            demo.RunZoneTest();
        }
    }
}
