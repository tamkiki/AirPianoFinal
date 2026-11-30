using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
namespace DesertBloom {
    // Adapter beside the course rig. All mode changes share one initialization/cleanup path.
    [DefaultExecutionOrder(-11000)]
    public sealed class GardenXRBridge : MonoBehaviour {
        public static GardenXRBridge Current {get;private set;}
        public XROrigin Origin;
        public GameObject CompleteOrigin,Simulator;
        public bool VRActive {get;private set;}
        public bool IsTransitioning=>enabling;
        XRInteractionManager interactionManager;
        BloomApp app;Camera xrCamera;Canvas canvas;AirPianoSceneLayout boundLayout;
        Vector3 canvasPosition,canvasScale;Quaternion canvasRotation;
        bool ready,desiredVR,enabling,started;
        readonly List<XRInteractionManager> disabledManagers=new List<XRInteractionManager>();
        public static bool Requested;
        void Awake(){
            Current=this;
            interactionManager=CompleteOrigin.GetComponentInChildren<XRInteractionManager>(true);
            foreach(var interactor in CompleteOrigin.GetComponentsInChildren<XRBaseInteractor>(true))interactor.interactionManager=interactionManager;
            foreach(var interactable in FindObjectsOfType<XRBaseInteractable>(true))interactable.interactionManager=interactionManager;
            var body=GetComponent<XRBodyTransformer>();if(body==null)body=gameObject.AddComponent<XRBodyTransformer>();body.xrOrigin=Origin;
            var mediator=GetComponent<LocomotionMediator>();if(mediator==null)mediator=gameObject.AddComponent<LocomotionMediator>();
            foreach(var provider in CompleteOrigin.GetComponentsInChildren<LocomotionProvider>(true))provider.mediator=mediator;
            CompleteOrigin.SetActive(false);Simulator.SetActive(false);
        }
        void Start(){started=true;StartCoroutine(Prepare());}
        void OnEnable(){if(started && !ready)StartCoroutine(Prepare());}
        IEnumerator Prepare(){
            Current=this;app=FindObjectOfType<BloomApp>();
            while(app==null || app.UI==null){yield return null;app=FindObjectOfType<BloomApp>();}
            boundLayout=app.SceneLayout;xrCamera=Origin.Camera;canvas=boundLayout.Canvas;
            canvasPosition=canvas.transform.localPosition;canvasRotation=canvas.transform.localRotation;canvasScale=canvas.transform.localScale;ready=true;
            bool startVR=desiredVR || Requested || System.Array.Exists(System.Environment.GetCommandLineArgs(),s=>s=="-bloomVR");Requested=false;
            SetVR(false);if(startVR){desiredVR=true;yield return EnableVR();}
        }
        public static void Toggle(BloomApp owner){
            if(Current!=null)Current.RequestVR(!Current.desiredVR);
            else{Requested=true;owner.SetTheme(BloomTheme.Garden3D);}
        }
        public void RequestVR(bool enabled){
            desiredVR=enabled;
            if(!enabled){SetVR(false);return;}
            if(!VRActive && !enabling && isActiveAndEnabled)StartCoroutine(EnableVR());
        }
        IEnumerator EnableVR(){
            if(enabling)yield break;enabling=true;
            try{
                while(!ready){if(!desiredVR || !isActiveAndEnabled)yield break;yield return null;}
                if(!desiredVR || !isActiveAndEnabled)yield break;
                var settings=XRGeneralSettings.Instance;
                if(settings==null || settings.Manager==null){desiredVR=false;Debug.LogWarning("XR settings are not configured; staying in desktop mode.");yield break;}
                if(settings.Manager.activeLoader==null)yield return settings.Manager.InitializeLoader();
                if(!desiredVR || !isActiveAndEnabled || app==null || app.SceneLayout!=boundLayout){SetVR(false);yield break;}
                if(settings.Manager.activeLoader==null){desiredVR=false;Debug.LogWarning("No XR loader initialized; staying in desktop mode. Check the headset runtime or select Mock HMD.");yield break;}
                settings.Manager.StartSubsystems();SetVR(true);
            }finally{enabling=false;}
        }
        public void SetVR(bool enabled){
            if(enabled && (!ready || app==null || app.SceneLayout!=boundLayout || boundLayout==null || boundLayout.Garden==null))return;
            desiredVR=enabled;VRActive=enabled;Application.targetFrameRate=enabled?-1:60;
            var layout=boundLayout;var xrSettings=XRGeneralSettings.Instance;
            // Cleanup must not depend on the current presentation: scene activation may
            // have already rebound the persistent app to a different background.
            if(!enabled && xrSettings!=null && xrSettings.Manager!=null && xrSettings.Manager.activeLoader!=null)xrSettings.Manager.StopSubsystems();
            if(layout!=null && layout.Garden!=null)layout.Garden.XRActive=enabled;
            var desktopEvents=layout==null?null:layout.transform.Find("EventSystem");
            if(enabled){
                if(desktopEvents!=null)desktopEvents.gameObject.SetActive(false);
                disabledManagers.Clear();foreach(var manager in FindObjectsOfType<XRInteractionManager>(true))if(manager!=interactionManager && manager.enabled){disabledManagers.Add(manager);manager.enabled=false;}
            }
            if(CompleteOrigin!=null)CompleteOrigin.SetActive(enabled);
            bool mock=enabled && xrSettings!=null && xrSettings.Manager!=null && xrSettings.Manager.activeLoader!=null && xrSettings.Manager.activeLoader.GetType().Name=="MockHMDLoader";
            if(Simulator!=null)Simulator.SetActive(mock);
            if(xrCamera!=null){var listener=xrCamera.GetComponent<AudioListener>();if(listener!=null)listener.enabled=enabled;}
            if(layout!=null){
                if(!enabled && desktopEvents!=null)desktopEvents.gameObject.SetActive(true);
                if(layout.MainCamera!=null)layout.MainCamera.enabled=!enabled;
                if(layout.BackgroundCamera!=null)layout.BackgroundCamera.enabled=!enabled;
                if(layout.Garden!=null && layout.Garden.StageCamera!=null)layout.Garden.StageCamera.enabled=!enabled;
            }
            if(app!=null && app.Audio!=null){var listener=app.Audio.GetComponent<AudioListener>();if(listener!=null)listener.enabled=!enabled;}
            if(enabled){
                app.UI.DismissMenus();GardenXRContent.BindKeys(layout.Garden,interactionManager);
                Origin.MoveCameraToWorldLocation(new Vector3(0,1.65f,-3.6f));Origin.MatchOriginUpCameraForward(Vector3.up,Vector3.forward);
                xrCamera.cullingMask=~0;xrCamera.clearFlags=CameraClearFlags.SolidColor;xrCamera.backgroundColor=layout.Garden.StageCamera.backgroundColor;
                canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=xrCamera;
                canvas.transform.position=new Vector3(0,2.0f,.1f);canvas.transform.rotation=Quaternion.identity;canvas.transform.localScale=Vector3.one*.0045f;
                ((RectTransform)canvas.transform).sizeDelta=new Vector2(1280,720);
                if(canvas.GetComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>()==null)canvas.gameObject.AddComponent<UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster>();
            }else{
                foreach(var manager in disabledManagers)if(manager!=null)manager.enabled=true;disabledManagers.Clear();
                if(canvas!=null && layout!=null && layout.MainCamera!=null){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=layout.MainCamera;canvas.planeDistance=1;canvas.transform.localPosition=canvasPosition;canvas.transform.localRotation=canvasRotation;canvas.transform.localScale=canvasScale;}
            }
            if(app!=null && app.UI!=null)app.UI.ReleaseTextFocus();Debug.Log("AIRPIANO_XR_MODE "+(enabled?"SIMULATOR_OR_HEADSET":"DESKTOP"));
        }
        void Update(){if(app!=null && VRActive && (app.Theme!=BloomTheme.Garden3D || app.SceneLayout!=boundLayout))SetVR(false);}
        void OnDisable(){desiredVR=false;if(VRActive || enabling)SetVR(false);StopAllCoroutines();enabling=false;}
        void OnDestroy(){if(VRActive || enabling)SetVR(false);if(Current==this)Current=null;}
    }
}
