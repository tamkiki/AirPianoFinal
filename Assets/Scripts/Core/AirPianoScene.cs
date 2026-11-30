using UnityEngine;

namespace DesertBloom {
    // Each authored scene selects a presentation; the session owns music/input/state.
    [DefaultExecutionOrder(-10000)]
    public sealed class AirPianoScene : MonoBehaviour {
        public const string FlowerScene="DesertFlower";
        public const string DinoScene="DinoOrchard";
        public const string GardenScene="LW3Scene";
        public const string HandDrawnScene="HandDrawnGarden";
        [SerializeField] BloomTheme presentation=BloomTheme.Flowers;
        public BloomTheme Presentation=>presentation;
        public AirPianoSceneLayout Layout;
        public void Configure(BloomTheme theme){presentation=theme;}
        void Awake(){
            foreach(var existing in FindObjectsOfType<BloomApp>()){
                if(Layout!=null && existing==Layout.GameManager)continue;
                if(existing.transform.root!=transform.root){
                    var duplicateManagers=Layout.GameManager.transform.parent.gameObject;duplicateManagers.SetActive(false);Destroy(duplicateManagers);
                    DontDestroyOnLoad(gameObject);existing.AdoptPresentation(Layout,presentation);return;
                }
            }
            if(Layout==null || Layout.GameManager==null)throw new System.InvalidOperationException("Missing authored AirPiano scene layout");
            DontDestroyOnLoad(gameObject);
            Layout.GameManager.StartingTheme=presentation;
            Layout.GameManager.SceneLayout=Layout;
            var managers=Layout.GameManager.transform.parent;
            var session=new GameObject("AirPiano Session");DontDestroyOnLoad(session);managers.SetParent(session.transform,false);
        }
    }

}
