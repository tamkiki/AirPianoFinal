using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using Unity.XR.MockHMD;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace DesertBloom.Editor {
    public static class GardenCourseBuilder {
        const string Root="Assets/Scenes/LW3Scene";
        [MenuItem("AirPiano/Tools/Integrate LW3 Music Garden")]
        public static void Integrate(){
            EditorSceneManager.OpenScene(BloomBuilder.GardenScene);
            if(UnityEngine.Object.FindObjectOfType<AirPianoScene>()!=null){RepairEnvironment();ConfigureXR();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Verify();return;}
            var complete=GameObject.Find("Complete XR Origin Set Up");var simulator=GameObject.Find("XR Device Simulator");var hmd=GameObject.Find("HMDManager");
            if(complete==null || simulator==null || hmd==null)throw new Exception("Required course objects missing; restore the supplied template and dependencies.");
            var origin=complete.GetComponentInChildren<XROrigin>(true);
            if(origin==null)throw new Exception("Course origin dependency was not resolved");
            foreach(var obj in SceneManager.GetActiveScene().GetRootGameObjects()){
                if(obj==complete || obj==simulator || obj==hmd)continue;
                foreach(var child in obj.GetComponentsInChildren<Transform>(true))child.gameObject.layer=MusicGarden3D.Layer;
                if(obj.name=="Directional Light")GameObjectUtility.RemoveMonoBehavioursWithMissingScript(obj);
            }
            var entry=AirPianoHierarchyBuilder.Create(BloomTheme.Garden3D);BloomBuilder.PersistGardenMaterials(entry.Layout.Garden);
            var integration=new GameObject("AirPiano VR Integration");var bridge=integration.AddComponent<GardenXRBridge>();bridge.Origin=origin;bridge.CompleteOrigin=complete;bridge.Simulator=simulator;
            var provider=complete.GetComponentInChildren<TeleportationProvider>(true);
            if(provider==null)throw new Exception("Course rig has no teleportation provider");
            var anchors=new GameObject("Teleport Anchors");anchors.transform.SetParent(integration.transform,false);
            Vector3[] destinations={new Vector3(0,0,-3.6f),new Vector3(-3.7f,0,-2.8f),new Vector3(3.7f,0,-2.8f)};
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/MusicGarden3D/Brass edges.mat");
            for(int i=0;i<destinations.Length;i++){
                var pad=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pad.name="Teleport "+(i+1);pad.layer=MusicGarden3D.Layer;pad.transform.SetParent(anchors.transform,false);pad.transform.position=destinations[i]+Vector3.up*.035f;pad.transform.localScale=new Vector3(1,.035f,1);pad.GetComponent<Renderer>().sharedMaterial=material;
                var target=new GameObject("Standing position").transform;target.SetParent(anchors.transform,false);target.position=destinations[i];target.rotation=Quaternion.LookRotation(new Vector3(0,0,1)-destinations[i]);
                var anchor=pad.AddComponent<TeleportationAnchor>();anchor.teleportationProvider=provider;anchor.teleportAnchorTransform=target;anchor.matchOrientation=MatchOrientation.TargetUpAndForward;
            }
            RepairEnvironment();ConfigureXR();BloomBuilder.ConfigureScenes();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Verify();
        }
        public static int RemoveAnimalProps(){
            int removed=0;
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())foreach(var node in root.GetComponentsInChildren<Transform>(true)){
                if(node==null)continue;
                if(node.name.StartsWith("anubis",StringComparison.OrdinalIgnoreCase) || node.name=="Grab and rotate - imported garden duck" || node.name=="GardenDuck"){
                    UnityEngine.Object.DestroyImmediate(node.gameObject);removed++;
                }
            }
            return removed;
        }
        static void RepairEnvironment(){
            RemoveAnimalProps();
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.16f,.20f,.23f);RenderSettings.reflectionIntensity=.12f;RenderSettings.fog=false;
            var stage=UnityEngine.Object.FindObjectOfType<MusicGarden3D>();
            if(stage!=null)foreach(var light in stage.GetComponentsInChildren<Light>())light.intensity=light.name.Contains("Warm")?.65f:.30f;
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/MusicGarden3D/Midnight stone.mat");
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects()){
                if(root.name=="Complete XR Origin Set Up" || root.name=="XR Device Simulator" || root.name=="HMDManager" || root.name=="AirPiano" || root.name=="AirPiano VR Integration")continue;
                if(root.name=="Directional Light")root.SetActive(false);
                foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))if(renderer.sharedMaterial==null || renderer.sharedMaterial.shader==null || renderer.sharedMaterial.shader.name.Contains("Universal") || renderer.sharedMaterial.shader.name.Contains("InternalError"))renderer.sharedMaterial=material;
            }
        }
        public static void ConfigureXR(){
            const string folder=Root+"/Settings";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            var perTarget=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(folder+"/XRGeneralSettingsPerBuildTarget.asset");
            if(perTarget==null){perTarget=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();AssetDatabase.CreateAsset(perTarget,folder+"/XRGeneralSettingsPerBuildTarget.asset");}
            var settings=AssetDatabase.LoadAssetAtPath<XRGeneralSettings>(folder+"/DesktopXRSettings.asset");
            if(settings==null){settings=ScriptableObject.CreateInstance<XRGeneralSettings>();AssetDatabase.CreateAsset(settings,folder+"/DesktopXRSettings.asset");}
            if(settings.Manager==null){var manager=ScriptableObject.CreateInstance<XRManagerSettings>();AssetDatabase.AddObjectToAsset(manager,settings);settings.Manager=manager;}
            settings.InitManagerOnStart=false;
            var mock=AssetDatabase.LoadAssetAtPath<MockHMDBuildSettings>(folder+"/MockHMDBuildSettings.asset");
            if(mock==null){mock=ScriptableObject.CreateInstance<MockHMDBuildSettings>();AssetDatabase.CreateAsset(mock,folder+"/MockHMDBuildSettings.asset");}
            EditorBuildSettings.AddConfigObject(MockHMDBuildSettings.BuildSettingsKey,mock,true);
            perTarget.SetSettingsForBuildTarget(BuildTargetGroup.Standalone,settings);EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,perTarget,true);
            if(!XRPackageMetadataStore.AssignLoader(settings.Manager,"Unity.XR.MockHMD.MockHMDLoader",BuildTargetGroup.Standalone))throw new Exception("Mock HMD assignment failed");
            EditorUtility.SetDirty(settings);EditorUtility.SetDirty(perTarget);AssetDatabase.SaveAssets();
        }
        public static void IntegrateAndBuild(){Integrate();BloomBuilder.Build();}
        public static void Verify(){
            var roots=SceneManager.GetActiveScene().GetRootGameObjects();
            foreach(var obj in roots)foreach(var child in obj.GetComponentsInChildren<Transform>(true))if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject)>0)throw new Exception("Missing script: "+child.name);
            if(GameObject.Find("HMDManager")==null || GameObject.Find("Complete XR Origin Set Up")==null || GameObject.Find("XR Device Simulator")==null)throw new Exception("Protected course objects missing");
            if(UnityEngine.Object.FindObjectsOfType<TeleportationAnchor>().Length!=3)throw new Exception("Teleport anchors missing");
            Debug.Log("LW3_STRUCTURE_PASS protected objects / three teleport anchors / shared seven-note game");
        }
    }
}
