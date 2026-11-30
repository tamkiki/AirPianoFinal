using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
namespace DesertBloom {
    // One Select gesture is one musical input; hover never plays a note.
    public sealed class GardenXRKey : MonoBehaviour {
        public int Key;
        public MusicGarden3D Garden;
        void Awake(){GetComponent<XRSimpleInteractable>().selectEntered.AddListener(Pressed);}
        void OnDestroy(){var input=GetComponent<XRSimpleInteractable>();if(input!=null)input.selectEntered.RemoveListener(Pressed);}
        void Pressed(SelectEnterEventArgs args){if(Garden!=null)Garden.PressKey(Key);}
    }
}
