using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEditor;using UnityEditor.Animations;using UnityEditor.SceneManagement;using UnityEngine;using UnityEngine.SceneManagement;using UnityEngine.UI;
namespace DesertBloom.Editor {
 // One-time editor authoring. The resulting sprites, clips, prefabs and scene objects
 // are ordinary project assets; opening or playing a scene never runs this migration.
 public static class EditableSceneArtwork {
  const string Backup="../Archive/DesignMigration/EditableArtwork20261130";
  const string FlowerArt="Assets/Art/DesertFlower";
  const string DinoArt="Assets/Art/DinoOrchard";
  const string Course="Assets/Scenes/LW3Scene";
  [MenuItem("AirPiano/Design/Open Flower Artwork")]
  public static void OpenFlowerArtwork(){if(Application.isPlaying)throw new InvalidOperationException("Stop Play before editing artwork.");EditorSceneManager.OpenScene(BloomBuilder.Scene);var view=UnityEngine.Object.FindObjectOfType<DesertFlowerView>();Selection.activeGameObject=view.gameObject;EditorGUIUtility.PingObject(view.gameObject);EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.SceneHierarchyWindow")).Focus();}
  [MenuItem("AirPiano/Design/Prepare Editable Scene Artwork")]
  public static void ConfigureAll(){
   if(Application.isPlaying)throw new InvalidOperationException("Stop Play before editing artwork.");
   EditorSceneManager.SaveOpenScenes();Directory.CreateDirectory(Backup);Directory.CreateDirectory(FlowerArt);Directory.CreateDirectory(DinoArt);AssetDatabase.Refresh();
   foreach(string path in new[]{BloomBuilder.Scene,BloomBuilder.DinoScene,BloomBuilder.GardenScene}){
    string sceneName=Path.GetFileNameWithoutExtension(path);SaveBackup(path,sceneName+".unity");SaveBackup(path+".meta",sceneName+".unity.meta");
    string prefab="Assets/Prefabs/Scenes/"+sceneName+".prefab";SaveBackup(prefab,sceneName+".prefab");SaveBackup(prefab+".meta",sceneName+".prefab.meta");
    EditorSceneManager.OpenScene(path);var entry=UnityEngine.Object.FindObjectOfType<AirPianoScene>();var layout=entry.Layout;layout.GameManager.SceneLayout=layout;layout.GameManager.EnsureDesignPreview();
    if(layout.Flowers!=null)Flowers(layout.Flowers);
    if(layout.Dino!=null)Dino(layout.Dino,layout.GameManager);
    if(layout.Garden!=null)Garden(layout);
    layout.AuthoredUIElements=layout.Viewport.GetComponentsInChildren<RectTransform>(true);
    EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    PrefabUtility.SaveAsPrefabAsset(entry.gameObject,prefab);
   }
   AssetDatabase.SaveAssets();AssetDatabase.Refresh();EditorSceneManager.OpenScene(BloomBuilder.Scene);
   Selection.activeObject=AssetDatabase.LoadAssetAtPath<SceneAsset>(BloomBuilder.Scene);SceneView.RepaintAll();
  }
  static void SaveBackup(string path,string name){string target=Backup+"/"+name;if(File.Exists(path)&&!File.Exists(target))File.Copy(path,target);}
  static RectTransform Rect(Transform parent,string name,Vector2 position,Vector2 size){var go=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)go.transform;rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;return rect;}
  static Image Image(Transform parent,string name,Sprite sprite,Vector2 position,Vector2 size){var rect=Rect(parent,name,position,size);var image=rect.gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;}
  static Sprite Bake(string path,Action<VertexHelper> draw,out Bounds bounds,Bounds? frame=null,int scale=3){
   using(var helper=new VertexHelper()){
    draw(helper);var mesh=new Mesh();helper.FillMesh(mesh);mesh.RecalculateBounds();bounds=frame??mesh.bounds;
    if(bounds.size.x<.01f || bounds.size.y<.01f){UnityEngine.Object.DestroyImmediate(mesh);throw new Exception("Empty artwork: "+path);}
    // Fixed transparent frames align native Animator sprite frames without jitter.
    int width=Mathf.Clamp(Mathf.CeilToInt(bounds.size.x*scale),8,4096),height=Mathf.Clamp(Mathf.CeilToInt(bounds.size.y*scale),8,4096);
    var render=new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){antiAliasing=4};render.Create();
    var cameraGo=new GameObject("Artwork export camera"){hideFlags=HideFlags.HideAndDontSave};var camera=cameraGo.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=bounds.size.y*.5f;camera.aspect=bounds.size.x/bounds.size.y;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<29;camera.nearClipPlane=.1f;camera.farClipPlane=200;camera.allowHDR=false;camera.allowMSAA=true;camera.targetTexture=render;camera.transform.position=new Vector3(bounds.center.x,bounds.center.y,-100);
    var artwork=new GameObject("Artwork export mesh",typeof(MeshFilter),typeof(MeshRenderer)){hideFlags=HideFlags.HideAndDontSave,layer=29};artwork.GetComponent<MeshFilter>().sharedMesh=mesh;var material=new Material(Shader.Find("Sprites/Default")){hideFlags=HideFlags.HideAndDontSave};material.mainTexture=Texture2D.whiteTexture;artwork.GetComponent<MeshRenderer>().sharedMaterial=material;
    var previous=RenderTexture.active;var texture=new Texture2D(width,height,TextureFormat.RGBAFloat,false,true);Texture2D output=null;
    try{
     camera.Render();RenderTexture.active=render;texture.ReadPixels(new UnityEngine.Rect(0,0,width,height),0,0);texture.Apply();
     // Sprites/Default writes premultiplied color. PNG/Image assets use straight alpha.
     var pixels=texture.GetPixels();int minX=width,minY=height,maxX=0,maxY=0;for(int i=0;i<pixels.Length;i++){var p=pixels[i];if(p.a>.001f){p.r=Mathf.Clamp01(p.r/p.a);p.g=Mathf.Clamp01(p.g/p.a);p.b=Mathf.Clamp01(p.b/p.a);int x=i%width,y=i/width;minX=Math.Min(minX,x);minY=Math.Min(minY,y);maxX=Math.Max(maxX,x);maxY=Math.Max(maxY,y);}else p=Color.clear;pixels[i]=p;}
     int cropX=0,cropY=0,cropWidth=width,cropHeight=height;
     if(!frame.HasValue&&minX<=maxX&&minY<=maxY){cropX=Math.Max(0,minX-2);cropY=Math.Max(0,minY-2);cropWidth=Math.Min(width-1,maxX+2)-cropX+1;cropHeight=Math.Min(height-1,maxY+2)-cropY+1;var bottom=bounds.min;Vector2 units=new Vector2(bounds.size.x/width,bounds.size.y/height);bounds=new Bounds(new Vector3(bottom.x+(cropX+cropWidth*.5f)*units.x,bottom.y+(cropY+cropHeight*.5f)*units.y,0),new Vector3(cropWidth*units.x,cropHeight*units.y,0));}
     output=new Texture2D(cropWidth,cropHeight,TextureFormat.RGBA32,false);var cropped=new Color[cropWidth*cropHeight];for(int y=0;y<cropHeight;y++)Array.Copy(pixels,(y+cropY)*width+cropX,cropped,y*cropWidth,cropWidth);output.SetPixels(cropped);output.Apply();File.WriteAllBytes(path,output.EncodeToPNG());
    }finally{RenderTexture.active=previous;if(output!=null)UnityEngine.Object.DestroyImmediate(output);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(artwork);UnityEngine.Object.DestroyImmediate(material);UnityEngine.Object.DestroyImmediate(cameraGo);render.Release();UnityEngine.Object.DestroyImmediate(render);UnityEngine.Object.DestroyImmediate(mesh);}
   }
   AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Sprite>(path);
  }
  static void Flowers(DesertFlowerView view){
   if(view.AuthoredArtwork)return;
   view.App.EnsureDesignPreview();var all=view.Visuals.ToArray();var retained=new List<FlowerVisual>();
   foreach(var visual in all){
    var kind=visual.Part;int note=visual.Note;Vector2 reference=visual.ReferenceOrigin;
    string name=kind==FlowerVisualPart.Background?"Background":kind==FlowerVisualPart.Particles?"AmbientLight":kind==FlowerVisualPart.Butterfly?"Butterfly":"Flower_"+(note+1).ToString("00");
    var sprite=Bake(FlowerArt+"/"+name+".png",vh=>view.PopulatePart(vh,kind,note,reference,Color.white),out var bounds,kind==FlowerVisualPart.Background||kind==FlowerVisualPart.Particles?new Bounds(Vector3.zero,new Vector3(1280,720,0)):(Bounds?)null);
    if(kind==FlowerVisualPart.Background || kind==FlowerVisualPart.Particles){
     var obj=visual.gameObject;UnityEngine.Object.DestroyImmediate(visual);var image=obj.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;image.rectTransform.sizeDelta=new Vector2(1280,720);image.rectTransform.anchoredPosition=Vector2.zero;obj.name=kind==FlowerVisualPart.Background?"Background":"Ambient light";
     if(kind==FlowerVisualPart.Particles)AssignDrift(image.rectTransform,"Assets/Animations/DesertFlower/AmbientDrift",new Vector2(8,12),18);
     continue;
    }
    var rect=visual.rectTransform;var original=rect.anchoredPosition;
    visual.sprite=sprite;visual.preserveAspect=false;visual.AuthoredSpriteArt=true;
    if(kind==FlowerVisualPart.Flower){
     // Anchor growth at the stem, not in the middle of the flower head.
     rect.pivot=new Vector2(.5f,0);rect.sizeDelta=bounds.size;rect.anchoredPosition=original+new Vector2(bounds.center.x,bounds.min.y);visual.BloomCenterOffset=new Vector2(-bounds.center.x,-bounds.min.y);visual.BloomGrowth=.10f;
     AssignSway(rect,"Assets/Animations/DesertFlower/Flower"+(note+1).ToString("00")+"Sway",note);
    }else{
     rect.pivot=new Vector2(.5f,.5f);rect.sizeDelta=bounds.size;rect.anchoredPosition=original+(Vector2)bounds.center;
     AssignFlap(rect,"Assets/Animations/DesertFlower/ButterflyFlap");
    }
    retained.Add(visual);visual.SetAllDirty();
   }
   view.Visuals=retained.ToArray();view.AuthoredArtwork=true;EditorUtility.SetDirty(view);
  }
  static void Dino(DinoOrchardView view,BloomApp app){
   view.Initialize(app);bool configured=view.Visuals.All(v=>v!=null&&v.AuthoredSpriteArt);
   var background=Bake(DinoArt+"/Background.png",view.PopulateScenery,out _,new Bounds(Vector3.zero,new Vector3(1280,720,0)));view.backdrop.sprite=background;view.backdrop.name="Background";view.backdrop.color=Color.white;
   var avatarFrame=new Bounds(new Vector3(0,-104,0),new Vector3(140,116,0));
   Sprite idle=Bake(DinoArt+"/Dinosaur_Idle.png",vh=>view.BakeAvatarArtwork(vh,0,false,false),out _,avatarFrame,4);
   Sprite left=Bake(DinoArt+"/Dinosaur_StepLeft.png",vh=>view.BakeAvatarArtwork(vh,Mathf.PI/56,true,false),out _,avatarFrame,4);
   Sprite right=Bake(DinoArt+"/Dinosaur_StepRight.png",vh=>view.BakeAvatarArtwork(vh,Mathf.PI*3/56,true,false),out _,avatarFrame,4);
   Sprite eat=Bake(DinoArt+"/Dinosaur_Eat.png",vh=>view.BakeAvatarArtwork(vh,0,false,true),out _,avatarFrame,4);
   var appleFrame=new Bounds(new Vector3(0,42,0),new Vector3(82,96,0));
   Sprite apple=Bake(DinoArt+"/Apple_Note.png",vh=>view.BakeAppleArtwork(vh,true),out _,appleFrame,4);
   Sprite caught=Bake(DinoArt+"/Apple_Catch.png",vh=>view.BakeAppleArtwork(vh,false),out _,appleFrame,4);
   if(configured)return;
   Sprite marker=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/PianoKey.png");
   foreach(var visual in view.Visuals){
    visual.AuthoredSpriteArt=true;visual.sprite=null;visual.color=Color.white;visual.raycastTarget=false;
    if(visual.Part==DinoVisualPart.Lanes){
     visual.sprite=Bake(DinoArt+"/NoteLanes.png",vh=>view.PopulatePart(vh,DinoVisualPart.Lanes,0,Vector2.zero,Color.white,null,Vector2.zero),out _,new Bounds(Vector3.zero,new Vector3(1280,720,0)));
     visual.LaneMarkers=new Image[7];for(int i=0;i<7;i++){var ring=Image(visual.transform,"Key "+(i+1)+" target",marker,new Vector2(BloomData.KeyX(i)-640,-44),new Vector2(60,8));ring.color=new Color(1,.85f,.45f,.7f);ring.enabled=false;visual.LaneMarkers[i]=ring;}
    }else if(visual.Part==DinoVisualPart.Avatar){
     visual.Artwork=Image(visual.transform,"Artwork",idle,new Vector2(0,13),avatarFrame.size);
     visual.CharacterAnimator=visual.Artwork.gameObject.AddComponent<Animator>();visual.CharacterAnimator.runtimeAnimatorController=DinosaurController(idle,left,right,eat);visual.CharacterAnimator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    }else if(visual.Part==DinoVisualPart.Apple){
     visual.TargetMarker=Image(visual.transform,"Target glow",marker,new Vector2(0,2),new Vector2(78,80));visual.TargetMarker.color=new Color(1,.88f,.48f,.32f);visual.TargetMarker.enabled=false;
     visual.Artwork=Image(visual.transform,"Falling apple",apple,new Vector2(0,2),appleFrame.size);
     visual.CaughtApple=Image(visual.transform,"Caught apple",caught,new Vector2(0,2),appleFrame.size);visual.CaughtApple.enabled=false;
    }
    visual.gameObject.SetActive(false);visual.gameObject.SetActive(true);visual.SetAllDirty();
   }
   view.SetAllDirty();
  }
  static RuntimeAnimatorController DinosaurController(Sprite idle,Sprite left,Sprite right,Sprite eating){
   const string folder="Assets/Animations/DinoOrchard";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
   var idleClip=SpriteClip(folder+"/DinosaurIdle.anim",new[]{idle,idle},.6f,true);
   var walkClip=SpriteClip(folder+"/DinosaurWalk.anim",new[]{idle,left,idle,right,idle},.36f,true);
   var eatClip=SpriteClip(folder+"/DinosaurEat.anim",new[]{eating,eating},.14f,true);
   string path=folder+"/Dinosaur.controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);if(controller!=null)return controller;
   controller=AnimatorController.CreateAnimatorControllerAtPath(path);controller.AddParameter("Moving",AnimatorControllerParameterType.Bool);controller.AddParameter("Eating",AnimatorControllerParameterType.Bool);var machine=controller.layers[0].stateMachine;
   var rest=machine.AddState("Idle");rest.motion=idleClip;var walk=machine.AddState("Walk");walk.motion=walkClip;var eat=machine.AddState("Eat");eat.motion=eatClip;machine.defaultState=rest;
   Transition(rest,walk,"Moving",true,"Eating",false);Transition(walk,rest,"Moving",false,"Eating",false);Transition(rest,eat,"Eating",true);Transition(walk,eat,"Eating",true);Transition(eat,rest,"Eating",false);
   return controller;
  }
  static void Transition(AnimatorState from,AnimatorState to,string parameter,bool value,string other=null,bool otherValue=false){var t=from.AddTransition(to);t.hasExitTime=false;t.duration=0;t.AddCondition(value?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,parameter);if(other!=null)t.AddCondition(otherValue?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,other);}
  static AnimationClip SpriteClip(string path,Sprite[] sprites,float duration,bool loop){var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip!=null)return clip;clip=new AnimationClip{name=Path.GetFileNameWithoutExtension(path),frameRate=30};var keys=sprites.Select((sprite,i)=>new ObjectReferenceKeyframe{time=duration*i/(sprites.Length-1),value=sprite}).ToArray();AnimationUtility.SetObjectReferenceCurve(clip,EditorCurveBinding.PPtrCurve("",typeof(Image),"m_Sprite"),keys);var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);AssetDatabase.CreateAsset(clip,path);return clip;}
  static void AssignLoop(RectTransform rect,string path,Action<AnimationClip> curves){Directory.CreateDirectory(Path.GetDirectoryName(path));AssetDatabase.Refresh();var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path+".anim");if(clip==null){clip=new AnimationClip{name=Path.GetFileName(path),frameRate=30};curves(clip);var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);AssetDatabase.CreateAsset(clip,path+".anim");}var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path+".controller");if(controller==null){controller=AnimatorController.CreateAnimatorControllerAtPath(path+".controller");var state=controller.layers[0].stateMachine.AddState(clip.name);state.motion=clip;controller.layers[0].stateMachine.defaultState=state;}var animator=rect.GetComponent<Animator>();if(animator==null)animator=rect.gameObject.AddComponent<Animator>();animator.runtimeAnimatorController=controller;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;}
  static void AssignFlap(RectTransform rect,string path){AssignLoop(rect,path,clip=>AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Transform),"m_LocalScale.x"),new AnimationCurve(new Keyframe(0,1),new Keyframe(.09f,.34f),new Keyframe(.18f,1))));}
  static void AssignSway(RectTransform rect,string path,int index){AssignLoop(rect,path,clip=>{float d=4+index*.3f;AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(Transform),"localEulerAnglesRaw.z"),new AnimationCurve(new Keyframe(0,0),new Keyframe(d*.25f,1.2f),new Keyframe(d*.75f,-1.2f),new Keyframe(d,0)));});}
  static void AssignDrift(RectTransform rect,string path,Vector2 distance,float duration){Vector2 rest=rect.anchoredPosition;AssignLoop(rect,path,clip=>{AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(RectTransform),"m_AnchoredPosition.x"),AnimationCurve.EaseInOut(0,rest.x,duration*.5f,rest.x+distance.x));var y=new AnimationCurve(new Keyframe(0,rest.y),new Keyframe(duration*.5f,rest.y+distance.y),new Keyframe(duration,rest.y));AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(RectTransform),"m_AnchoredPosition.y"),y);AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(RectTransform),"m_AnchoredPosition.x"),new AnimationCurve(new Keyframe(0,rest.x),new Keyframe(duration*.5f,rest.x+distance.x),new Keyframe(duration,rest.x)));});}
  static void Garden(AirPianoSceneLayout layout){
   var garden=layout.Garden;var environment=garden.transform.Find("Environment");
   Mesh cylinder=AssetDatabase.LoadAllAssetsAtPath(Course+"/Models/Primitive_Cylinder.fbx").OfType<Mesh>().First();
   foreach(var filter in garden.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh!=null && filter.sharedMesh.name=="Cylinder"){
    var old=filter.sharedMesh.bounds;var current=cylinder.bounds;var scale=filter.transform.localScale;Vector3 dimensions=Vector3.Scale(old.size,scale);filter.sharedMesh=cylinder;filter.transform.localScale=new Vector3(dimensions.x/current.size.x,dimensions.y/current.size.y,dimensions.z/current.size.z);
    filter.transform.localPosition+=Vector3.Scale(old.center,scale)-Vector3.Scale(current.center,filter.transform.localScale);
   }
   // Reuse the supplied course materials through built-in-renderer-compatible copies.
   const string folder="Assets/Art/Materials/MusicGarden3D/Course";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
   var courseLit=AssetDatabase.LoadAssetAtPath<Material>(Course+"/Materials/Lit.mat");
   foreach(var renderer in garden.GetComponentsInChildren<Renderer>(true)){
    var original=renderer.sharedMaterial;if(original==null || !AssetDatabase.GetAssetPath(original).StartsWith("Assets/Art/Materials/MusicGarden3D/") || AssetDatabase.GetAssetPath(original).Contains("/Course/"))continue;
    string path=folder+"/"+original.name+".mat";var replacement=AssetDatabase.LoadAssetAtPath<Material>(path);if(replacement==null){replacement=new Material(courseLit){name=original.name,shader=Shader.Find("Standard")};replacement.color=original.color;replacement.SetFloat("_Glossiness",.28f);replacement.EnableKeyword("_EMISSION");replacement.SetColor("_EmissionColor",original.GetColor("_EmissionColor"));AssetDatabase.CreateAsset(replacement,path);}renderer.sharedMaterial=replacement;
   }
   var arches=environment.Find("Garden arches");if(arches!=null && arches.childCount>2){
    var torus=AssetDatabase.LoadAllAssetsAtPath(Course+"/Models/Primitive_Torus.fbx").OfType<Mesh>().First();var brass=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Brass edges.mat");
    for(int i=arches.childCount-1;i>=0;i--)UnityEngine.Object.DestroyImmediate(arches.GetChild(i).gameObject);
    for(int i=0;i<2;i++){var obj=new GameObject("Course torus arch "+(i+1),typeof(MeshFilter),typeof(MeshRenderer));obj.layer=MusicGarden3D.Layer;obj.transform.SetParent(arches,false);obj.transform.localPosition=new Vector3(0,-.5f,3.3f+i*.5f);obj.transform.localRotation=Quaternion.identity;var size=torus.bounds.size;float diameter=8.9f+i*1.4f;obj.transform.localScale=new Vector3(diameter/size.x,diameter/size.y,.09f/size.z);obj.GetComponent<MeshFilter>().sharedMesh=torus;obj.GetComponent<MeshRenderer>().sharedMaterial=brass;obj.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
   }
   // The supplied torus is already in the XY plane, unlike Unity's horizontal ring primitive.
   if(arches!=null)for(int i=0;i<arches.childCount;i++){var arch=arches.GetChild(i);if(arch.name.StartsWith("Course torus arch")&&Quaternion.Angle(arch.localRotation,Quaternion.Euler(90,0,0))<1){var size=arch.GetComponent<MeshFilter>().sharedMesh.bounds.size;float diameter=8.9f+i*1.4f;arch.localRotation=Quaternion.identity;arch.localScale=new Vector3(diameter/size.x,diameter/size.y,.09f/size.z);arch.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}}
   // Save a thinner profile as an ordinary mesh asset derived from the course torus.
   // The rings remain editable objects, not dozens of generated contour segments.
   if(arches!=null){
    const string meshFolder="Assets/Art/Meshes/MusicGarden3D";Directory.CreateDirectory(meshFolder);AssetDatabase.Refresh();string meshPath=meshFolder+"/CourseTorusArch.asset";var slender=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
    if(slender==null){var source=AssetDatabase.LoadAllAssetsAtPath(Course+"/Models/Primitive_Torus.fbx").OfType<Mesh>().First();slender=UnityEngine.Object.Instantiate(source);slender.name="Course torus - slender arch";var vertices=slender.vertices;float min=vertices.Min(v=>new Vector2(v.x,v.y).magnitude),max=vertices.Max(v=>new Vector2(v.x,v.y).magnitude),radius=(min+max)*.5f;for(int i=0;i<vertices.Length;i++){var v=vertices[i];float r=new Vector2(v.x,v.y).magnitude,factor=(radius+(r-radius)*.065f)/r;v.x*=factor;v.y*=factor;vertices[i]=v;}slender.vertices=vertices;slender.RecalculateBounds();slender.RecalculateNormals();AssetDatabase.CreateAsset(slender,meshPath);}
    for(int i=0;i<arches.childCount;i++){var arch=arches.GetChild(i);if(!arch.name.StartsWith("Course torus arch"))continue;arch.GetComponent<MeshFilter>().sharedMesh=slender;var size=slender.bounds.size;float diameter=8.9f+i*1.4f;arch.localScale=new Vector3(diameter/size.x,diameter/size.y,.09f/size.z);arch.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(folder+(i==0?"/Brass edges.mat":"/Midnight stone.mat"));}
   }
   var floor=SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g=>g.name=="Plane");if(floor!=null){
    string path=folder+"/Course grid floor.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){var source=AssetDatabase.LoadAssetAtPath<Material>(Course+"/Materials/Grid.mat");mat=new Material(source){name="Course grid floor",shader=Shader.Find("Standard")};mat.color=new Color(.22f,.32f,.34f);mat.mainTexture=source.GetTexture("_BaseMap");mat.mainTextureScale=new Vector2(16,16);AssetDatabase.CreateAsset(mat,path);}floor.GetComponent<Renderer>().sharedMaterial=mat;floor.name="Course ground";
    floor.transform.SetParent(environment,true);
   }
   var lighting=garden.transform.Find("Lighting");if(lighting==null){lighting=new GameObject("Lighting").transform;lighting.SetParent(garden.transform,false);}foreach(var light in garden.GetComponentsInChildren<Light>(true))light.transform.SetParent(lighting,true);
   var keyboard=garden.transform.Find("Piano - seven input keys");if(keyboard!=null)keyboard.name="Keyboard";var flowers=garden.transform.Find("Flowers - seven note responses");if(flowers!=null)flowers.name="Flowers";
   var flowerGroup=garden.transform.Find("Flowers");for(int i=0;i<7;i++){string name="Flower "+(i+1)+" - "+"ASDFGHJ"[i];if(flowerGroup.Find(name)!=null)continue;var whole=new GameObject(name).transform;whole.gameObject.layer=MusicGarden3D.Layer;whole.SetParent(flowerGroup,false);whole.localPosition=new Vector3(garden.Flowers[i].localPosition.x,0,garden.Flowers[i].localPosition.z);foreach(string part in new[]{"Flower bed "+(i+1),"Stem "+(i+1),"Leaf "+(i+1)}){var child=flowerGroup.Find(part);if(child!=null)child.SetParent(whole,true);}garden.Flowers[i].SetParent(whole,true);}
   EditorUtility.SetDirty(garden);GardenCourseBuilder.Verify();
  }
 }
}
