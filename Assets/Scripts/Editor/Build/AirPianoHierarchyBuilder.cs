using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DesertBloom.Editor {
    public static class AirPianoHierarchyBuilder {
        static GameObject Object(Transform parent,string name){var obj=new GameObject(name);obj.transform.SetParent(parent,false);return obj;}
        static RectTransform Fill(Transform parent,string name){
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;
        }
        static RectTransform Panel(Transform parent,string name,float x,float y,float w,float h){
            var r=Fill(parent,name);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        public static AirPianoScene Create(BloomTheme theme){
            var root=new GameObject("AirPiano");var entry=root.AddComponent<AirPianoScene>();entry.Configure(theme);
            var layout=root.AddComponent<AirPianoSceneLayout>();entry.Layout=layout;
            var managers=Object(root.transform,"Managers").transform;
            layout.GameModeManager=Object(managers,"GameModeManager").AddComponent<BloomChallenge>();
            layout.AudioManager=Object(managers,"AudioManager").AddComponent<BloomAudio>();
            layout.AudioManager.gameObject.AddComponent<AudioListener>();
            layout.ArduinoManager=Object(managers,"ArduinoManager").AddComponent<ArduinoInput>();
            layout.SceneManager=Object(managers,"SceneManager").AddComponent<AirPianoSceneNavigation>();
            layout.GameManager=Object(managers,"GameManager").AddComponent<BloomApp>();
            layout.GameManager.SceneLayout=layout;layout.GameManager.StartingTheme=theme;
            var cameras=Object(root.transform,"Cameras").transform;
            layout.BackgroundCamera=Object(cameras,"BackgroundCamera").AddComponent<Camera>();
            layout.BackgroundCamera.depth=-2;layout.BackgroundCamera.clearFlags=CameraClearFlags.SolidColor;layout.BackgroundCamera.backgroundColor=BloomData.Hex("101724");layout.BackgroundCamera.cullingMask=0;
            layout.MainCamera=Object(cameras,"MainCamera").AddComponent<Camera>();
            layout.MainCamera.clearFlags=CameraClearFlags.SolidColor;layout.MainCamera.backgroundColor=BloomData.Hex("17243b");
            layout.MainCamera.orthographic=true;layout.MainCamera.allowMSAA=true;layout.MainCamera.allowHDR=false;
            var canvas=Object(root.transform,"Canvas");layout.Canvas=canvas.AddComponent<Canvas>();
            layout.Canvas.renderMode=RenderMode.ScreenSpaceCamera;layout.Canvas.worldCamera=layout.MainCamera;layout.Canvas.planeDistance=1;
            var scaler=canvas.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            canvas.AddComponent<GraphicRaycaster>();
            layout.Viewport=Fill(canvas.transform,"Viewport");layout.Viewport.anchorMin=layout.Viewport.anchorMax=new Vector2(.5f,.5f);layout.Viewport.sizeDelta=new Vector2(1280,720);
            var viewport=layout.MainCamera.gameObject.AddComponent<BloomViewport>();viewport.Stage=layout.Viewport;
            layout.SceneObjects=Fill(layout.Viewport,"Scene Objects");
            if(theme==BloomTheme.Flowers)layout.Flowers=Fill(layout.SceneObjects,"Desert Flowers").gameObject.AddComponent<DesertFlowerView>();
            else if(theme==BloomTheme.Dino)layout.Dino=Fill(layout.SceneObjects,"Dino Orchard").gameObject.AddComponent<DinoOrchardView>();
            if(theme==BloomTheme.Garden3D)layout.Garden=MusicGarden3D.Create(root.transform);
            var ui=Fill(layout.Viewport,"UI");layout.Panels=Fill(ui,"Panels");layout.PianoKeyboard=Fill(ui,"Piano Keyboard");layout.Overlays=Fill(ui,"Overlays");
            Panel(layout.Panels,"Performance controls",226,16,828,64);
            Panel(layout.Panels,"Note readout",256,192,768,25);
            Panel(layout.Panels,"Ode to Joy guide",256,540,768,48);
            Panel(layout.Panels,"Arduino connection",12,18,198,178);
            Panel(layout.Panels,"Your performance",12,214,198,132);
            Panel(layout.Panels,"Song library",12,360,198,338);
            Panel(layout.Panels,"Challenge progress",256,518,768,70);
            Panel(layout.Panels,"Background selection",1068,18,200,115);
            var keys=Panel(layout.PianoKeyboard,"Seven piano keys",248,596,784,102);
            for(int i=0;i<7;i++)Panel(keys,"Key "+(i+1),8+i*(768f/7)+3,6,102,89);
            Panel(layout.PianoKeyboard,"Keyboard help",256,699,768,19);
            foreach(var name in new[]{"COM port list","Browse song library","Sound settings overlay","Challenge result overlay"}){
                var panel=Panel(layout.Overlays,name,0,0,1280,720);
                if(name=="COM port list"){panel.anchoredPosition=new Vector2(12,-202);panel.sizeDelta=new Vector2(198,40);}
                panel.gameObject.SetActive(false);
            }
            var events=Object(root.transform,"EventSystem");events.AddComponent<EventSystem>();events.AddComponent<StandaloneInputModule>();
            layout.AuthoredUIElements=layout.Viewport.GetComponentsInChildren<RectTransform>(true);
            return entry;
        }
    }
}
