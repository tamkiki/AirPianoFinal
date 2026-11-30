using UnityEngine;
namespace DesertBloom {
    public sealed partial class BloomApp {
        public bool RebindingScene {get;private set;}
        public void EnsureDesignPreview(){
            if(Application.isPlaying || SceneLayout==null)return;
            Theme=SceneLayout.GetComponent<AirPianoScene>().Presentation;
            Audio=SceneLayout.AudioManager;Serial=SceneLayout.ArduinoManager;Challenge=SceneLayout.GameModeManager;
            BloomCatalog.Initialize();SelectedSongIndex=Mathf.Clamp(SelectedSongIndex,0,BloomSongs.All.Length-1);
            EnsureFlowerState();
            if(Challenge.Chart==null)Challenge.Initialize(this);
        }
        void EnsureFlowerState(){for(int i=0;i<7;i++)if(Attached[i]==null){Open[i]=.45f;Attached[i]=new float[BloomData.Petals[i]];Regrow[i]=new float[BloomData.Petals[i]];for(int j=0;j<Attached[i].Length;j++)Attached[i][j]=1;}}
        public void PrepareInterfaceDesign(){EnsureDesignPreview();var stage=SceneLayout.Viewport.gameObject;UI=stage.GetComponent<BloomUI>();if(UI==null)UI=stage.AddComponent<BloomUI>();UI.Initialize(this);}
        public void AdoptPresentation(AirPianoSceneLayout layout,BloomTheme theme){
            var previous=SceneLayout;var previousRoot=previous.transform.root.gameObject;
            bool game=UI!=null && UI.GameModeSelected,level=UI!=null && UI.LevelSelected,settings=UI!=null && UI.SettingsVisible;
            var previousEvents=previous.transform.Find("EventSystem");if(previousEvents!=null)previousEvents.gameObject.SetActive(false);
            layout.GameManager=this;layout.GameModeManager=Challenge;layout.AudioManager=Audio;layout.ArduinoManager=Serial;layout.SceneManager=SceneNavigation;
            SceneLayout=layout;Theme=theme;RebindingScene=true;
            BindPresentation();UI.RestoreMode(game,level);if(settings)UI.RestoreSettingsContext();RebindingScene=false;
            if(previousRoot!=layout.transform.root.gameObject)Destroy(previousRoot);
        }
        void BindPresentation(){
            Viewport=SceneLayout.MainCamera.GetComponent<BloomViewport>();Viewport.Refresh();
            if(SceneLayout.Flowers!=null)SceneLayout.Flowers.App=this;
            Dino=SceneLayout.Dino;if(Dino!=null)Dino.Initialize(this);
            var stage=SceneLayout.Viewport.gameObject;UI=stage.GetComponent<BloomUI>();if(UI==null)UI=stage.AddComponent<BloomUI>();UI.Initialize(this);
            RefreshGarden();RestoreDisplayQuality();
        }
    }
}
