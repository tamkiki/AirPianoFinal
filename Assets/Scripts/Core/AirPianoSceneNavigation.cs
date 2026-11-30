using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DesertBloom {
    // Keep serial/audio/UI alive across scene loads, including rapid background clicks.
    public sealed class AirPianoSceneNavigation : MonoBehaviour {
        BloomTheme requested;
        Coroutine loading;
        public bool IsLoading=>loading!=null;
        public void Request(BloomTheme theme){
            requested=theme;
            if(loading==null && SceneManager.GetActiveScene().name!=SceneName(theme))loading=StartCoroutine(Load());
        }
        public static string SceneName(BloomTheme theme)=>theme==BloomTheme.HandDrawn?AirPianoScene.HandDrawnScene:theme==BloomTheme.Garden3D?AirPianoScene.GardenScene:theme==BloomTheme.Dino?AirPianoScene.DinoScene:AirPianoScene.FlowerScene;
        IEnumerator Load(){
            // Defer one frame so the coroutine handle is assigned before completion.
            yield return null;
            while(SceneManager.GetActiveScene().name!=SceneName(requested)){
                var operation=SceneManager.LoadSceneAsync(SceneName(requested),LoadSceneMode.Single);
                yield return operation;
            }
            loading=null;
        }
    }
}
