using UnityEngine;
using UnityEngine.UI;
namespace DesertBloom {
    public enum DinoVisualPart { All,Lanes,Avatar,Apple }
    [ExecuteAlways,DefaultExecutionOrder(100)]
    public sealed class DinoSceneVisual : Image {
        public DinoOrchardView Controller;
        public DinoVisualPart Part;
        [Range(0,6)] public int Note;
        [HideInInspector] public Vector2 ReferenceOrigin;
        [Header("Authored sprite objects")]
        [HideInInspector] public bool AuthoredSpriteArt;
        public Image Artwork,CaughtApple,TargetMarker;
        public Animator CharacterAnimator;
        public Image[] LaneMarkers;
        Vector2 artRest,catchRest;Vector3 artScale,catchScale;Color artColor,catchColor;
        protected override void OnEnable(){base.OnEnable();raycastTarget=false;if(Artwork!=null){artRest=Artwork.rectTransform.anchoredPosition;artScale=Artwork.rectTransform.localScale;artColor=Artwork.color;}if(CaughtApple!=null){catchRest=CaughtApple.rectTransform.anchoredPosition;catchScale=CaughtApple.rectTransform.localScale;catchColor=CaughtApple.color;}}
        void LateUpdate(){
            if(!AuthoredSpriteArt){if(sprite==null)SetVerticesDirty();return;}
            if(!Application.isPlaying || Controller==null)return;
            if(Part==DinoVisualPart.Lanes){if(LaneMarkers!=null)for(int i=0;i<LaneMarkers.Length;i++)if(LaneMarkers[i]!=null)LaneMarkers[i].enabled=Controller.HasArtworkTarget(i);return;}
            if(Part==DinoVisualPart.Avatar && Artwork!=null){
                Artwork.rectTransform.anchoredPosition=artRest+new Vector2(Controller.AvatarX-640,-Controller.AvatarBob);
                Artwork.rectTransform.localScale=new Vector3(Mathf.Abs(artScale.x)*(Controller.AvatarFacingRight?1:-1),artScale.y,artScale.z);
                Artwork.color=Controller.AvatarWarning?Color.Lerp(artColor,new Color(1,.55f,.55f,artColor.a),.6f):artColor;
                if(CharacterAnimator!=null){CharacterAnimator.SetBool("Moving",Controller.Moving);CharacterAnimator.SetBool("Eating",Controller.AvatarEating);}
            }
            if(Part==DinoVisualPart.Apple){
                bool visible=Controller.TryGetApplePose(Note,out var position,out bool target);
                if(Artwork!=null){Artwork.enabled=visible;if(visible)Artwork.rectTransform.anchoredPosition=artRest+new Vector2(position.x-BloomData.KeyX(Note),320-position.y);}
                if(TargetMarker!=null){TargetMarker.enabled=visible&&target;if(visible)TargetMarker.rectTransform.anchoredPosition=Artwork.rectTransform.anchoredPosition;}
                bool catching=Controller.TryGetCatchPose(Note,out var catchPosition,out float scale,out float alpha);
                if(CaughtApple!=null){CaughtApple.enabled=catching;if(catching){CaughtApple.rectTransform.anchoredPosition=catchRest+new Vector2(catchPosition.x-BloomData.KeyX(Note),320-catchPosition.y);CaughtApple.rectTransform.localScale=catchScale*scale;var c=catchColor;c.a*=alpha;CaughtApple.color=c;}}
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            if(sprite!=null){base.OnPopulateMesh(vh);return;}vh.Clear();if(AuthoredSpriteArt)return;
            #if UNITY_EDITOR
            if(Controller!=null){var size=rectTransform.rect.size;Controller.PopulatePart(vh,Part,Note,ReferenceOrigin,color,null,size);}
            #endif
        }
    }
}
