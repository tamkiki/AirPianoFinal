#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
namespace DesertBloom {
 public sealed partial class DinoOrchardView {
  // Shared vector contours: no textures, per-frame path allocation, or render-time trig for the outline.
  static readonly Vector2[] appleContour=BuildAppleContour(),leafContour=BuildLeafContour();
  static void Curve(Vector2[] points,int start,int count,Vector2 a,Vector2 b,Vector2 c,Vector2 d){
   for(int i=0;i<count;i++){float t=i/(float)count,u=1-t;points[start+i]=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d;}
  }
  static Vector2[] BuildAppleContour(){
   var points=new Vector2[36];
   Curve(points,0,6,new Vector2(0,-17),new Vector2(9,-27),new Vector2(25,-24),new Vector2(27,-10));
   Curve(points,6,6,new Vector2(27,-10),new Vector2(35,5),new Vector2(22,28),new Vector2(9,26));
   Curve(points,12,6,new Vector2(9,26),new Vector2(5,25),new Vector2(2,23),new Vector2(0,24));
   Curve(points,18,6,new Vector2(0,24),new Vector2(-3,23),new Vector2(-7,27),new Vector2(-11,26));
   Curve(points,24,6,new Vector2(-11,26),new Vector2(-24,26),new Vector2(-34,5),new Vector2(-27,-10));
   Curve(points,30,6,new Vector2(-27,-10),new Vector2(-24,-24),new Vector2(-8,-26),new Vector2(0,-17));return points;
  }
  static Vector2[] BuildLeafContour(){var points=new Vector2[16];Curve(points,0,8,Vector2.zero,new Vector2(2,-10),new Vector2(18,-15),new Vector2(24,-7));Curve(points,8,8,new Vector2(24,-7),new Vector2(16,4),new Vector2(5,8),Vector2.zero);return points;}
  void AppleSurface(Vector2 origin,float inset,Color top,Color bottom,bool bitten,bool flesh=false){
   int start=mesh.currentVertCount;V(origin+new Vector2(-3,-2)*inset,Color.Lerp(top,bottom,.3f));
   for(int i=0;i<=appleContour.Length;i++){
    var point=appleContour[i%appleContour.Length];bool notch=bitten && point.x>12 && point.y>-8 && point.y<18;
    if(notch)point.x-=Mathf.Sin((point.y+8)/26*Mathf.PI)*11;
    var color=Color.Lerp(top,bottom,Mathf.Clamp01((point.y+24)/50));if(notch && flesh)color=Fade(C("ffe8b9"),top.a);
    V(origin+point*inset,color);if(i>0)mesh.AddTriangle(start,start+i,start+i+1);
   }
  }
  void AppleLeaf(Vector2 origin,float inset,Color top,Color bottom){
   Vector2 center=new Vector2(11,-4);int start=mesh.currentVertCount;V(origin+center,top);
   for(int i=0;i<=leafContour.Length;i++){var point=leafContour[i%leafContour.Length];V(origin+center+(point-center)*inset,Color.Lerp(top,bottom,Mathf.Clamp01((point.y+12)/16)));if(i>0)mesh.AddTriangle(start,start+i,start+i+1);}
  }
  void DrawApple(Vector2 p,float alpha,bool target,int group,bool badge=true,float scale=1){
   if(elementSprite!=null){SpriteArt(p,alpha,scale);return;}
   int start=mesh.currentVertCount;bool bitten=!badge && scale<.85f;
   Oval(p.x,p.y+31,22,4,new Color(.24f,.30f,.22f,alpha*.10f),new Color(.24f,.30f,.22f,0),16);
   if(target){Oval(p.x,p.y+2,38,38,new Color(1,.90f,.48f,alpha*.19f),new Color(1,.90f,.48f,0),28);AppleSurface(p,1.075f,Fade(C("fff1ac"),alpha),Fade(C("dca748"),alpha),false);}
   Line(p+new Vector2(0,-17),p+new Vector2(2,-28),4,Fade(C("715042"),alpha));Line(p+new Vector2(2,-28),p+new Vector2(7,-35),3.5f,Fade(C("715042"),alpha));
   AppleLeaf(p+new Vector2(3,-28),1,Fade(C("477a53"),alpha),Fade(C("35694d"),alpha));
   AppleLeaf(p+new Vector2(3,-28),.82f,Fade(C("acd88a"),alpha),Fade(C("52996a"),alpha));
   Line(p+new Vector2(5,-28),p+new Vector2(24,-35),.8f,Fade(C("cce6a6"),alpha*.8f));
   AppleSurface(p,.99f,Fade(C("a74250"),alpha),Fade(C("943447"),alpha),bitten);
   AppleSurface(p,.92f,Fade(C("fa8a79"),alpha),Fade(C("d94b60"),alpha),bitten,true);
   Oval(p.x-16,p.y-7,3,7,new Color(1,.97f,.85f,alpha*.55f),new Color(1,.97f,.85f,alpha*.18f),12);
   Oval(p.x-10,p.y-16,2,2,new Color(1,.98f,.88f,alpha*.6f),new Color(1,.98f,.88f,0),10);
   if(badge){
    Oval(p.x,p.y+3,12.5f,12.5f,Fade(C("bd655c"),alpha*.65f),Fade(C("bd655c"),alpha*.65f),24);
    Oval(p.x,p.y+3,11.3f,11.3f,Fade(C(target?"fff1b4":"fff7e2"),alpha),Fade(C(target?"f7d879":"f7e8c9"),alpha),24);
   }
   if(scale<1){var vertex=new UIVertex();Vector3 center=new Vector3(p.x-640-elementOrigin.x,360-p.y-elementOrigin.y,0);for(int i=start;i<mesh.currentVertCount;i++){mesh.PopulateUIVertex(ref vertex,i);vertex.position=center+(vertex.position-center)*scale;mesh.SetUIVertex(vertex,i);}}
  }
 }
}
#endif
