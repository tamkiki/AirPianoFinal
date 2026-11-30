using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
namespace DesertBloom {
    public static class GardenXRContent {
        public static void BindKeys(MusicGarden3D garden,XRInteractionManager manager){
            for(int i=0;i<7;i++){
                var key=garden.KeyFaces[i].gameObject;
                if(key.GetComponent<BoxCollider>()==null)key.AddComponent<BoxCollider>();
                if(key.GetComponent<XRSimpleInteractable>()==null)key.AddComponent<XRSimpleInteractable>();
                key.GetComponent<XRSimpleInteractable>().interactionManager=manager;
                var input=key.GetComponent<GardenXRKey>();if(input==null)input=key.AddComponent<GardenXRKey>();input.Garden=garden;input.Key=i;
            }
        }
    }
}
