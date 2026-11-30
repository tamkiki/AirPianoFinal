using System.Collections.Generic;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine;

namespace DesertBloom {
    // Presentation only. All inputs, scoring and audio still belong to BloomApp.
    public sealed class MusicGarden3D : MonoBehaviour {
        public const int Layer=30;
        public Camera StageCamera;
        public Transform TrackingOrigin;
        public Transform[] Keys=new Transform[7],Flowers=new Transform[7],Lanterns=new Transform[7];
        public Renderer[] KeyFaces=new Renderer[7],FlowerCenters=new Renderer[7];
        [HideInInspector] public Renderer[] Petals=new Renderer[42];
        [Header("Key and flower animation")]
        [Range(0,.2f)] public float KeyTravel=.065f;
        [Min(.1f)] public float PulseRecovery=3.8f;
        [Range(0,10)] public float SwayAngle=1.6f;
        [Min(0)] public float SwaySpeed=.8f;
        [Range(0,1)] public float BloomExpansion=.375f;
        public bool UseMaterialColors=true;
        Vector3[] keyRest,petalRest,lightRest;Quaternion[] flowerRest;
        Color[] keyColors,petalColors;
        void CacheDesign(){
            if(keyRest!=null)return;
            keyRest=new Vector3[7];lightRest=new Vector3[7];flowerRest=new Quaternion[7];petalRest=new Vector3[42];keyColors=new Color[7];petalColors=new Color[42];
            for(int i=0;i<7;i++){keyRest[i]=Keys[i].localPosition;flowerRest[i]=Flowers[i].localRotation;lightRest[i]=Lanterns[i].localPosition;keyColors[i]=KeyFaces[i].sharedMaterial.color;}
            for(int i=0;i<42;i++){petalRest[i]=Petals[i].transform.localPosition;petalColors[i]=Petals[i].sharedMaterial.color;}
        }
        BloomApp app;
        MaterialPropertyBlock properties;
        readonly float[] pulse=new float[7];
        static readonly Color Ivory=new Color(.94f,.91f,.81f);
        [Header("Feedback colors")] public Color TargetColor=new Color(242/255f,198/255f,109/255f,1);
        public Color WrongColor=new Color(228/255f,154/255f,159/255f,1);
        public Color CorrectColor=new Color(141/255f,189/255f,157/255f,1);
        static readonly string[] Palette={"ef886b","efbd65","e9df9c","a9cf9b","70c7c0","a0b8e8","c3a0db"};
        public bool XRActive {get;set;}
        public bool Visible=>gameObject.activeInHierarchy;
        public int PressCount {get;private set;}
        public int LastPressedKey {get;private set;}=-1;
        #if UNITY_EDITOR
        public static MusicGarden3D Create(Transform parent){
            var root=new GameObject("Music Garden 3D");root.transform.SetParent(parent,false);
            var garden=root.AddComponent<MusicGarden3D>();garden.Build();return garden;
        }
        #endif
        public void Initialize(BloomApp owner){
            CacheDesign();
            if(app!=owner){if(app!=null)app.NoteSounded-=OnNote;app=owner;app.NoteSounded+=OnNote;}
            if(properties==null)properties=new MaterialPropertyBlock();
            gameObject.SetActive(app.Theme==BloomTheme.Garden3D);
        }
        void OnDestroy(){if(app!=null)app.NoteSounded-=OnNote;}
        void OnNote(BloomApp.SoundedNote note){if(Visible)pulse[note.Note]=1;}
        public bool PressKey(int key){
            if(app==null || !Visible || key<0 || key>6 || app.FocusPaused || app.Replay || app.UI==null || app.UI.KeyboardCaptured)return false;
            int before=app.TriggerCount;app.TriggerNote(key);
            if(app.TriggerCount==before)return false;
            pulse[key]=1;PressCount++;LastPressedKey=key;return true;
        }
        // A controller ray can use this same entry point later, without a second input/scoring system.
        public bool PressRay(Ray ray){
            int closest=-1;float distance=float.MaxValue;
            for(int i=0;i<7;i++)if(KeyFaces[i].bounds.IntersectRay(ray,out float hit) && hit<distance){closest=i;distance=hit;}
            return closest>=0 && PressKey(closest);
        }
        public Vector3 KeyPosition(int key)=>KeyFaces[key].bounds.center;
        void Update(){
            if(app==null || app.UI==null)return;
            if(!XRActive && Application.isFocused && Input.GetMouseButtonDown(0) && (EventSystem.current==null || !EventSystem.current.IsPointerOverGameObject()))PressRay(StageCamera.ScreenPointToRay(Input.mousePosition));
            for(int i=0;i<7;i++){
                pulse[i]=Mathf.MoveTowards(pulse[i],0,Time.unscaledDeltaTime*PulseRecovery);
                BloomKeyState state=app.UI.KeyState(i);
                Color c=state==BloomKeyState.Target?TargetColor:(state==BloomKeyState.Wrong || state==BloomKeyState.Miss)?WrongColor:(state==BloomKeyState.Correct || state==BloomKeyState.Played)?CorrectColor:(UseMaterialColors?keyColors[i]:Ivory);
                Colorize(KeyFaces[i],c,.12f+pulse[i]*.2f);
                Keys[i].localPosition=keyRest[i]+Vector3.down*(pulse[i]*KeyTravel);
                float wave=app.FocusPaused?0:Mathf.Sin(app.Clock*SwaySpeed+i)*SwayAngle;
                Flowers[i].localRotation=flowerRest[i]*Quaternion.Euler(0,0,wave+pulse[i]*5);
                Color petalColor=(state==BloomKeyState.Wrong || state==BloomKeyState.Miss)?WrongColor:(state==BloomKeyState.Correct || state==BloomKeyState.Played)?CorrectColor:BloomData.Hex(Palette[i]);
                for(int j=0;j<6;j++){
                    var petal=Petals[i*6+j];
                    float angle=j*60*Mathf.Deg2Rad;
                    float radius=.20f+.075f*pulse[i];
                    petal.transform.localPosition=petalRest[i*6+j]*(1+BloomExpansion*pulse[i]);
                    Color baseColor=UseMaterialColors && state!=BloomKeyState.Wrong && state!=BloomKeyState.Correct?petalColors[i*6+j]:petalColor;Colorize(petal,baseColor,.10f+pulse[i]*.22f);
                }
                Colorize(FlowerCenters[i],state==BloomKeyState.Target?TargetColor:new Color(1,.87f,.48f),.25f+pulse[i]*.4f);
                bool cue=state==BloomKeyState.Target || pulse[i]>.03f;
                Lanterns[i].gameObject.SetActive(cue);
                if(cue)Lanterns[i].localPosition=lightRest[i]+Vector3.up*(pulse[i]*.5f);
            }
        }
        void LateUpdate(){if(app!=null && !XRActive){StageCamera.rect=app.SceneLayout.MainCamera.rect;StageCamera.aspect=BloomViewport.Aspect;}}
        void Colorize(Renderer target,Color color,float emission){
            properties.SetColor("_Color",color);properties.SetColor("_EmissionColor",color*emission);target.SetPropertyBlock(properties);
        }
        #if UNITY_EDITOR
        public void Build(){
            var objects=Group(transform,"Environment");
            var stone=Material("Midnight stone","243f4a");var edge=Material("Brass edges","b79962");
            var floor=Material("Garden moss","345b59");var stem=Material("Stems and leaves","428478");
            var ivory=Material("Ivory keys","efe8d0");var dark=Material("Ebony keys","172e36");
            var gold=Material("Pollen and light","ffd278",.4f);
            Shape(objects,"Floating garden foundation",PrimitiveType.Cylinder,new Vector3(0,-.25f,1),new Vector3(11,.28f,7.7f),stone);
            Shape(objects,"Moss terrace",PrimitiveType.Cylinder,new Vector3(0,.025f,1),new Vector3(10.6f,.06f,7.3f),floor);
            Shape(objects,"Piano brass rim",PrimitiveType.Cube,new Vector3(0,.66f,-1.1f),new Vector3(7.32f,.20f,2.02f),edge);
            Shape(objects,"Piano cabinet",PrimitiveType.Cube,new Vector3(0,.75f,-1.1f),new Vector3(7.2f,.19f,1.9f),stone);
            var keyboard=Group(transform,"Piano - seven input keys");
            var blooms=Group(transform,"Flowers - seven note responses");
            var cues=Group(transform,"Note lights");
            for(int i=0;i<7;i++){
                float x=(i-3)*.98f;
                Keys[i]=Group(keyboard,"Key "+(i+1)+" - "+"ASDFGHJ"[i]);Keys[i].localPosition=new Vector3(x,.88f,-1.25f);
                KeyFaces[i]=Shape(Keys[i],"Press surface",PrimitiveType.Cube,Vector3.zero,new Vector3(.89f,.13f,1.55f),ivory);
                var number=Text(Keys[i],"Number",(i+1).ToString(),new Vector3(0,.073f,-.35f),.51f,new Color(.10f,.20f,.23f));number.transform.localRotation=Quaternion.Euler(90,0,0);
                var shortcut=Text(Keys[i],"Keyboard shortcut","ASDFGHJ"[i].ToString(),new Vector3(0,.074f,-.65f),.22f,new Color(.22f,.34f,.36f));shortcut.transform.localRotation=Quaternion.Euler(90,0,0);
                if(i<6 && i!=2){Shape(keyboard,"Decorative black key "+i,PrimitiveType.Cube,new Vector3(x+.49f,1.015f,-.72f),new Vector3(.29f,.17f,.70f),dark);}
                Shape(blooms,"Flower bed "+(i+1),PrimitiveType.Cylinder,new Vector3(x,.13f,1.15f),new Vector3(.82f,.10f,.82f),stone);
                float height=1.65f+Mathf.Sin(i*.9f)*.22f;
                Shape(blooms,"Stem "+(i+1),PrimitiveType.Cylinder,new Vector3(x,height*.5f,1.15f),new Vector3(.045f,height*.5f,.045f),stem);
                var leaf=Shape(blooms,"Leaf "+(i+1),PrimitiveType.Sphere,new Vector3(x+.15f,height*.45f,1.15f),new Vector3(.38f,.12f,.16f),stem);leaf.transform.localRotation=Quaternion.Euler(0,0,28);
                Flowers[i]=Group(blooms,"Bloom "+(i+1));Flowers[i].localPosition=new Vector3(x,height,1.15f);
                var petal=Material("Petals "+(i+1),Palette[i],.1f);
                for(int j=0;j<6;j++){
                    float a=j*60*Mathf.Deg2Rad;
                    Petals[i*6+j]=Shape(Flowers[i],"Petal "+(j+1),PrimitiveType.Sphere,new Vector3(Mathf.Cos(a)*.2f,Mathf.Sin(a)*.2f,0),new Vector3(.37f,.23f,.15f),petal);
                    Petals[i*6+j].transform.localRotation=Quaternion.Euler(0,0,j*60);
                }
                FlowerCenters[i]=Shape(Flowers[i],"Pollen center",PrimitiveType.Sphere,new Vector3(0,0,-.11f),new Vector3(.22f,.22f,.17f),gold);
                Lanterns[i]=Shape(cues,"Key "+(i+1)+" response light",PrimitiveType.Sphere,new Vector3(x,1.4f,-1.2f),Vector3.one*.10f,gold).transform;
                Lanterns[i].gameObject.SetActive(false);
            }
            var architecture=Group(objects,"Garden arches");
            for(int arch=0;arch<2;arch++){
                float radius=arch==0?4.45f:5.15f;
                for(int j=0;j<23;j++){
                    float a=(j*6.4f+19)*Mathf.Deg2Rad;
                    var segment=Shape(architecture,"Arch "+arch+" segment "+j,PrimitiveType.Cube,new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius-.50f,3.3f+arch*.5f),new Vector3(.52f,.065f,.10f),arch==0?edge:stone);
                    segment.transform.localRotation=Quaternion.Euler(0,0,j*6.4f+109);
                }
            }
            Shape(objects,"Evening sun",PrimitiveType.Sphere,new Vector3(3.8f,3.3f,5.5f),Vector3.one*1.3f,Material("Sun glow","e7b579",.6f));
            for(int i=0;i<15;i++)Shape(objects,"Distant floating stone "+i,PrimitiveType.Sphere,new Vector3(Mathf.Sin(i*5.1f)*7,-.4f+(i%4)*.3f,4+i%3),new Vector3(.8f,.3f,.6f),stone);
            Text(objects,"Scene title","M U S I C   G A R D E N",new Vector3(0,3.15f,2),.28f,new Color(.84f,.78f,.62f));
            TrackingOrigin=Group(transform,"Tracking Origin - future XR rig");
            var camera=new GameObject("Desktop Camera - replace with XR camera");camera.layer=Layer;camera.transform.SetParent(TrackingOrigin,false);
            camera.transform.localPosition=new Vector3(0,3.25f,-8.8f);camera.transform.LookAt(new Vector3(0,1.1f,.35f));
            StageCamera=camera.AddComponent<Camera>();StageCamera.fieldOfView=48;StageCamera.nearClipPlane=.05f;StageCamera.farClipPlane=50;
            StageCamera.clearFlags=CameraClearFlags.SolidColor;StageCamera.backgroundColor=new Color(.055f,.105f,.14f);
            StageCamera.cullingMask=1<<Layer;StageCamera.depth=-1;StageCamera.allowHDR=false;StageCamera.allowMSAA=true;
            var lightObject=new GameObject("Warm garden light");lightObject.transform.SetParent(transform,false);lightObject.transform.localRotation=Quaternion.Euler(38,-28,0);
            var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.88f,.72f);light.intensity=.65f;light.cullingMask=1<<Layer;light.shadows=LightShadows.None;
            var fillObject=new GameObject("Cool fill light");fillObject.transform.SetParent(transform,false);fillObject.transform.localRotation=Quaternion.Euler(30,150,0);
            var fill=fillObject.AddComponent<Light>();fill.type=LightType.Directional;fill.color=new Color(.55f,.80f,1);fill.intensity=.30f;fill.cullingMask=1<<Layer;
        }
        static Transform Group(Transform parent,string name){var group=new GameObject(name);group.layer=Layer;group.transform.SetParent(parent,false);return group.transform;}
        static Renderer Shape(Transform parent,string name,PrimitiveType kind,Vector3 position,Vector3 scale,Material material){
            var obj=GameObject.CreatePrimitive(kind);obj.name=name;obj.layer=Layer;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;obj.transform.localScale=scale;
            var collider=obj.GetComponent<Collider>();if(collider!=null){if(Application.isPlaying)Destroy(collider);else DestroyImmediate(collider);}
            var renderer=obj.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;return renderer;
        }
        static Material Material(string name,string hex,float glow=0){
            var material=new Material(Shader.Find("Standard")){name=name};var color=BloomData.Hex(hex);
            material.color=color;material.SetFloat("_Glossiness",.28f);material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*glow);return material;
        }
        static TextMeshPro Text(Transform parent,string name,string value,Vector3 position,float size,Color color){
            var obj=new GameObject(name);obj.layer=Layer;obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
            var text=obj.AddComponent<TextMeshPro>();text.font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");text.text=value;text.fontSize=size*10;text.alignment=TextAlignmentOptions.Center;text.color=color;text.rectTransform.sizeDelta=new Vector2(8,1);text.enableWordWrapping=false;return text;
        }
        #endif
    }
}
