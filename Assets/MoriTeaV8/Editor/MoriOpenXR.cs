#if MORI_OPENXR
using System;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace MoriTeaV8.EditorTools {
    // MORI_OPENXR is set only in the full project. An imported package
    // leaves an existing team's XR configuration alone.
    public static class MoriOpenXR {
        const string Loader="UnityEngine.XR.OpenXR.OpenXRLoader";
        const string Once="MoriV8_InitialOpenXR";
        [InitializeOnLoadMethod]
        static void Boot(){
            if(!SessionState.GetBool(Once,false))
                EditorApplication.delayCall+=FirstImport;
        }
        static void FirstImport(){
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){
                EditorApplication.delayCall+=FirstImport;return;
            }
            SessionState.SetBool(Once,true);
            if(!System.IO.File.Exists("ProjectSettings/MoriFirstRun.txt"))return;
            if(!XRPackageMetadataStore.IsLoaderAssigned(Loader,BuildTargetGroup.Standalone))
                Setup(BuildTargetGroup.Standalone);
        }
        [MenuItem("Tools/MORI V8/Set up OpenXR for PC or Link")]
        public static void PC(){Setup(BuildTargetGroup.Standalone);}
        [MenuItem("Tools/MORI V8/Set up OpenXR for Quest Android")]
        public static void Quest(){Setup(BuildTargetGroup.Android);}
        static void Setup(BuildTargetGroup group){
            bool android=group==BuildTargetGroup.Android;
            if(android&&!BuildPipeline.IsBuildTargetSupported(group,BuildTarget.Android)){
                Debug.LogWarning("Install Android Build Support in Unity Hub. Run the Quest setup again.");return;
            }
            XRGeneralSettingsPerBuildTarget all;
            if(!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,out all)||!all){
                const string path="Assets/MoriTeaV8/MoriXR.asset";
                all=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
                if(!all){
                    all=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(all,path);
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,all,true);
            }
            if(!all.HasSettingsForBuildTarget(group))all.CreateDefaultSettingsForBuildTarget(group);
            if(!all.HasManagerSettingsForBuildTarget(group))all.CreateDefaultManagerSettingsForBuildTarget(group);
            var general=all.SettingsForBuildTarget(group);
            var manager=all.ManagerSettingsForBuildTarget(group);
            if(!XRPackageMetadataStore.IsLoaderAssigned(Loader,group) &&
               !XRPackageMetadataStore.AssignLoader(manager,Loader,group)){
                Debug.LogWarning("Enable OpenXR under XR Plug-in Management, then run MORI setup again.");return;
            }
            general.InitManagerOnStart=true;
            manager.automaticLoading=true;manager.automaticRunning=true;
            EditorUtility.SetDirty(manager);EditorUtility.SetDirty(general);EditorUtility.SetDirty(all);
            AssetDatabase.SaveAssets();
            if(android){
                PlayerSettings.SetScriptingBackend(group,ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                if((int)PlayerSettings.Android.minSdkVersion<29)PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel29;
            }
            EditorApplication.delayCall+=()=>Profiles(group);
        }
        static void Profiles(BuildTargetGroup group){
            FeatureHelpers.RefreshFeatures(group);
            var settings=OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if(!settings){Debug.LogWarning("Open the OpenXR settings for "+group+" and select your headset profile.");return;}
            bool android=group==BuildTargetGroup.Android;
            bool touch=false,quest=false,hands=false;
            foreach(var f in settings.GetFeatures()){
                if(!f)continue;
                string n=f.GetType().Name;
                bool match=n=="OculusTouchControllerProfile";
                if(match)touch=true;
                if(n=="HandTracking"){match=true;hands=true;}
                if(android && (n=="MetaQuestFeature"||n=="OculusQuestFeature")){match=true;quest=true;}
                if(!android&&(n=="ValveIndexControllerProfile"||n=="HTCViveControllerProfile"))match=true;
                if(match){f.enabled=true;EditorUtility.SetDirty(f);}
            }
            EditorUtility.SetDirty(settings);AssetDatabase.SaveAssets();
            Debug.Log("MORI V8  "+group+"    Touch "+touch+"    Pinch provider "+hands+"    Quest "+quest);
            if(!touch||(android&&!quest))Debug.LogWarning("Review active profiles and Quest support in XR Plug-in Management > OpenXR.");
        }
    }
}
#endif
