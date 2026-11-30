using UnityEngine;
using UnityEngine.UI;
namespace DesertBloom {
 [RequireComponent(typeof(CanvasRenderer))]
 [ExecuteAlways]
 public sealed class DinoOrchardBackdrop:Image {
  [SerializeField] DinoOrchardView owner;
  public int RebuildCount {get;private set;}
  public void Initialize(DinoOrchardView view){owner=view;raycastTarget=false;SetVerticesDirty();}
  protected override void OnPopulateMesh(VertexHelper vh){if(sprite!=null){base.OnPopulateMesh(vh);return;}vh.Clear();
   #if UNITY_EDITOR
   if(owner!=null && !(owner.Visuals!=null && System.Array.Exists(owner.Visuals,v=>v!=null&&v.AuthoredSpriteArt))){owner.EnsurePreview();owner.PopulateScenery(vh);RebuildCount++;}
   #endif
  }
 }
}
