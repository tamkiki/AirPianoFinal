using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine.Events;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
namespace DesertBloom.Editor {
    public static class AirPianoDesignAuthoring {
        static RectTransform Item(Transform parent,string name,Vector2 position,Vector2 size){
            var obj=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)obj.transform;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        [MenuItem("AirPiano/Design/Configure All Scenes")]
        public static void ConfigureAll(){
            if(Application.isPlaying)throw new Exception("Stop Play before authoring scene designs.");
            EditorSceneManager.SaveOpenScenes();
            foreach(var path in BloomBuilder.ActiveScenes){
                EditorSceneManager.OpenScene(path);ConfigureCurrent();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                Debug.Log("AIRPIANO_DESIGN_SCENE_SAVED "+path);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(BloomBuilder.Scene);Debug.Log("AIRPIANO_DESIGN_ALL_READY");
        }
        public static void ConfigureCurrent(){
            var entry=UnityEngine.Object.FindObjectOfType<AirPianoScene>();var layout=entry.Layout;var app=layout.GameManager;
            app.SceneLayout=layout;app.EnsureDesignPreview();
            var style=layout.Canvas.GetComponent<AirPianoInterface>();if(style==null)style=layout.Canvas.gameObject.AddComponent<AirPianoInterface>();
            var ui=layout.Viewport.GetComponent<BloomUI>();if(ui==null)ui=layout.Viewport.gameObject.AddComponent<BloomUI>();
            app.PrepareInterfaceDesign();
            if(!ui.AuthoredDesign){
                ui.RefreshDesignPreview();SaveArtwork(ui);ui.FinishAuthoring();
            }
            bool renamed=ui.NameDesignObjects();var controls=ui.DesignObject("Panels/Performance controls");if(controls!=null)ConfigureToolbar(controls,renamed);ui.FinishAuthoring();
            WireInspectorEvents(ui);
            if(layout.Flowers!=null)ConfigureFlowers(layout.Flowers,app);
            if(layout.Dino!=null)ConfigureDino(layout.Dino,app);
            if(layout.Garden!=null)ConfigureGarden(layout);
            layout.SceneObjects.name="Visuals";layout.Panels.name="HUD";layout.Overlays.name="Menus";layout.PianoKeyboard.name="Keyboard";
            layout.AuthoredUIElements=layout.Viewport.GetComponentsInChildren<RectTransform>(true);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }
        static void WireInspectorEvents(BloomUI ui){
            foreach(var button in ui.GetComponentsInChildren<Button>(true)){
                if(button.onClick.GetPersistentEventCount()>0){
                    var serialized=new SerializedObject(button);var calls=serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
                    for(int i=0;i<button.onClick.GetPersistentEventCount();i++)if(button.onClick.GetPersistentTarget(i)==ui && button.onClick.GetPersistentMethodName(i)=="ExecuteDesignAction")calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Arguments.m_StringArgument").stringValue=ui.ActionId(button);
                    serialized.ApplyModifiedPropertiesWithoutUndo();continue;
                }
                var key=button.GetComponent<BloomPianoKeyInput>();
                if(key!=null)UnityEventTools.AddPersistentListener(button.onClick,key.ClickFallback);
                else UnityEventTools.AddStringPersistentListener(button.onClick,ui.ExecuteDesignAction,ui.ActionId(button));
                EditorUtility.SetDirty(button);
            }
            UnityAction<float>[] actions={ui.SetPianoMix,ui.SetGuitarMix,ui.SetKanteleMix};
            for(int i=0;i<ui.MixSliders.Length;i++)if(ui.MixSliders[i].onValueChanged.GetPersistentEventCount()==0){UnityEventTools.AddPersistentListener<float>(ui.MixSliders[i].onValueChanged,actions[i]);EditorUtility.SetDirty(ui.MixSliders[i]);}
        }
        static void ConfigureToolbar(RectTransform root,bool arrange){
            var group=root.GetComponent<HorizontalLayoutGroup>();if(group==null){group=root.gameObject.AddComponent<HorizontalLayoutGroup>();arrange=true;}
            if(arrange){group.padding=new RectOffset(18,18,12,12);group.spacing=12;group.childAlignment=TextAnchor.MiddleLeft;group.childControlWidth=true;group.childControlHeight=true;group.childForceExpandWidth=false;group.childForceExpandHeight=false;}
            string[] names={"App title","Free Mode","Game Mode","Guide","Guidance","Reset","Settings","My progress"};
            float[] widths={142,136,142,108,188,110,142,160};
            for(int i=0;i<names.Length;i++){Transform obj=null;foreach(Transform child in root)if(child.name==names[i]){obj=child;break;}if(obj==null)continue;if(arrange)obj.SetSiblingIndex(i);var element=obj.GetComponent<LayoutElement>();if(element==null){element=obj.gameObject.AddComponent<LayoutElement>();element.preferredWidth=widths[i];element.preferredHeight=i==0?38:36;element.flexibleWidth=names[i]=="Guidance"?1:0;}}
        }
        static void SaveArtwork(BloomUI ui){
            const string folder="Assets/Art/UI";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            string[] names={"Panel","PianoKey","Star","Correct","Wrong","Miss"};var originals=ui.DesignArtwork();var assets=new Sprite[originals.Length];var replacements=new Dictionary<Sprite,Sprite>();
            for(int i=0;i<originals.Length;i++){
                var source=originals[i];if(source==null)throw new Exception("Missing UI artwork "+names[i]);
                string path=folder+"/"+names[i]+".png";
                if(!File.Exists(path))File.WriteAllBytes(path,source.texture.EncodeToPNG());
                AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=source.pixelsPerUnit;importer.spriteBorder=source.border;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
                assets[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path);replacements[source]=assets[i];
            }
            foreach(var image in ui.GetComponentsInChildren<Image>(true))if(image.sprite!=null && replacements.TryGetValue(image.sprite,out var asset))image.sprite=asset;
            ui.AssignArtwork(assets);
        }
        static FlowerVisual FlowerPart(DesertFlowerView owner,Transform parent,string name,FlowerVisualPart kind,int note,Vector2 point,Vector2 size){
            var rect=Item(parent,name,point,size);var visual=rect.gameObject.AddComponent<FlowerVisual>();visual.Controller=owner;visual.Part=kind;visual.Note=note;visual.ReferenceOrigin=point;visual.raycastTarget=false;return visual;
        }
        static void ConfigureFlowers(DesertFlowerView view,BloomApp app){
            view.App=app;if(view.Visuals!=null && view.Visuals.Length>0)return;
            view.gameObject.name="Desert Flowers";var list=new List<FlowerVisual>();
            list.Add(FlowerPart(view,view.transform,"Environment",FlowerVisualPart.Background,0,Vector2.zero,new Vector2(1280,720)));
            var flowers=Item(view.transform,"Flowers",Vector2.zero,new Vector2(1280,720));
            for(int i=0;i<7;i++){var p=view.DefaultFlowerPosition(i);list.Add(FlowerPart(view,flowers,"Flower "+(i+1)+" - "+"ASDFGHJ"[i],FlowerVisualPart.Flower,i,new Vector2(p.x-640,360-p.y),new Vector2(280,400)));}
            list.Add(FlowerPart(view,view.transform,"Drifting petals",FlowerVisualPart.Particles,0,Vector2.zero,new Vector2(1280,720)));
            list.Add(FlowerPart(view,view.transform,"Butterfly",FlowerVisualPart.Butterfly,0,new Vector2(0,112),new Vector2(100,90)));
            view.Visuals=list.ToArray();foreach(var visual in view.Visuals)visual.SetAllDirty();
        }
        static DinoSceneVisual DinoPart(DinoOrchardView owner,Transform parent,string name,DinoVisualPart part,int key,Vector2 point,Vector2 size){
            var rect=Item(parent,name,point,size);var visual=rect.gameObject.AddComponent<DinoSceneVisual>();visual.Controller=owner;visual.Part=part;visual.Note=key;visual.ReferenceOrigin=point;visual.raycastTarget=false;return visual;
        }
        static void ConfigureDino(DinoOrchardView view,BloomApp app){
            view.Initialize(app);var existingLabels=view.transform.Find("Note labels");if(existingLabels!=null)existingLabels.SetAsLastSibling();if(view.Visuals!=null && view.Visuals.Length>0)return;
            var list=new List<DinoSceneVisual>();
            list.Add(DinoPart(view,view.transform,"Note lanes",DinoVisualPart.Lanes,0,Vector2.zero,new Vector2(1280,720)));
            list.Add(DinoPart(view,view.transform,"Dinosaur",DinoVisualPart.Avatar,0,new Vector2(0,-117),new Vector2(126,100)));
            var apples=Item(view.transform,"Apple notes",Vector2.zero,new Vector2(1280,720));
            for(int i=0;i<7;i++)list.Add(DinoPart(view,apples,"Apple "+(i+1)+" - "+"ASDFGHJ"[i],DinoVisualPart.Apple,i,new Vector2(BloomData.KeyX(i)-640,40),new Vector2(74,84)));
            view.Visuals=list.ToArray();var labels=view.transform.Find("Note labels");if(labels!=null)labels.SetAsLastSibling();
        }
        static void ConfigureGarden(AirPianoSceneLayout layout){
            var garden=layout.Garden;
            for(int i=0;i<7;i++){
                var key=garden.KeyFaces[i].gameObject;if(key.GetComponent<BoxCollider>()==null)key.AddComponent<BoxCollider>();
                var input=key.GetComponent<XRSimpleInteractable>();if(input==null)input=key.AddComponent<XRSimpleInteractable>();
                var relay=key.GetComponent<GardenXRKey>();if(relay==null)relay=key.AddComponent<GardenXRKey>();relay.Key=i;relay.Garden=garden;
            }
            var bridge=UnityEngine.Object.FindObjectOfType<GardenXRBridge>();
            if(bridge!=null){var body=bridge.GetComponent<XRBodyTransformer>();if(body==null)body=bridge.gameObject.AddComponent<XRBodyTransformer>();body.xrOrigin=bridge.Origin;if(bridge.GetComponent<LocomotionMediator>()==null)bridge.gameObject.AddComponent<LocomotionMediator>();}
            var cameras=layout.MainCamera.transform.parent;garden.TrackingOrigin.SetParent(cameras,true);garden.TrackingOrigin.name="Desktop View";
            layout.MainCamera.cullingMask &= ~(1<<MusicGarden3D.Layer);layout.MainCamera.clearFlags=CameraClearFlags.Depth;
        }
        [MenuItem("AirPiano/Design/Save Scene Templates")]
        public static void SaveTemplates(){
            const string folder="Assets/Prefabs/Scenes";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            foreach(string scene in BloomBuilder.ActiveScenes){
                EditorSceneManager.OpenScene(scene);var root=UnityEngine.Object.FindObjectOfType<AirPianoScene>().gameObject;
                string path=folder+"/"+Path.GetFileNameWithoutExtension(scene)+".prefab";
                if(!File.Exists(path))PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            AssetDatabase.SaveAssets();
        }
        public static void Preview(AirPianoInterface design,int panel){
            var layout=design.GetComponentInParent<AirPianoSceneLayout>();var app=layout.GameManager;app.SceneLayout=layout;app.PrepareInterfaceDesign();var ui=layout.Viewport.GetComponent<BloomUI>();
            ui.CloseModernMenus();ui.CloseSongLibrary();
            if(panel==0){ui.RestoreMode(false,false);ui.RefreshDesignPreview();}
            if(panel==1){ui.RestoreMode(true,true);ui.RefreshDesignPreview();}
            if(panel==2)ui.SettingsButton.onClick.Invoke();
            if(panel==3)ui.InstrumentButton.onClick.Invoke();
            if(panel==4)ui.ShowRules();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());SceneView.RepaintAll();
        }
    }
    [CustomEditor(typeof(AirPianoInterface))]
    public sealed class AirPianoInterfaceEditor:UnityEditor.Editor {
        public override void OnInspectorGUI(){DrawDefaultInspector();EditorGUILayout.Space();EditorGUILayout.HelpBox("Edit RectTransforms, Image sprites and TMP text directly in the scene. These authored objects are reused during Play.",MessageType.Info);
            if(Application.isPlaying)return;string[] names={"Preview Free Mode","Preview Game Mode","Show Settings","Show Sound","Show Instructions"};for(int i=0;i<names.Length;i++){int panel=i;if(GUILayout.Button(names[i]))AirPianoDesignAuthoring.Preview((AirPianoInterface)target,panel);}}
    }
}
