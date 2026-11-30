using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DesertBloom
{
    // Canvas2D paths from the supplied HTML, tessellated into native Unity UI geometry.
    [RequireComponent(typeof(CanvasRenderer))]
    [ExecuteAlways]
    public sealed class DesertFlowerView : MaskableGraphic
    {
        public BloomApp App;
        [Header("Scene artwork")]
        public FlowerVisual[] Visuals;
        [HideInInspector] public bool AuthoredArtwork;
        [HideInInspector]
        public Color SkyTop=new Color(.118f,.227f,.431f),SkyMiddle=new Color(.231f,.431f,.647f),Horizon=new Color(.62f,.773f,.847f),Sand=new Color(.965f,.835f,.624f);
        [HideInInspector,Range(0,2)] public float FlowerSway=1;
        Vector2 elementOrigin;Color elementTint=Color.white;
        void EnsurePreview(){if(Application.isPlaying)return;var layout=GetComponentInParent<AirPianoSceneLayout>();if(layout!=null){App=layout.GameManager;App.EnsureDesignPreview();}}
        public Vector2 DefaultFlowerPosition(int i)=>new Vector2(BloomData.KeyX(i),720*BloomData.Y[i]+(App!=null?Mathf.Sin(App.Clock*.9f+i*.85f)*7*FlowerSway:0));
        public Vector2 DesignFlowerPosition(int i){if(Visuals!=null)foreach(var visual in Visuals)if(visual!=null && visual.Part==FlowerVisualPart.Flower && visual.Note==i){var local=rectTransform.InverseTransformPoint(visual.AuthoredSpriteArt?visual.BloomWorldPosition:visual.rectTransform.position);return new Vector2(local.x+640,360-local.y);}return DefaultFlowerPosition(i);}

        VertexHelper mesh;
        readonly List<Vector2> path=new List<Vector2>(100);
        readonly Color[][] outer=new Color[7][], inner=new Color[7][];
        readonly Color[] centers=new Color[7], stamens=new Color[7];
        protected override void Awake() {
            base.Awake(); raycastTarget=false;
            for(int i=0;i<7;i++) { outer[i]=System.Array.ConvertAll(BloomData.OuterHex[i],BloomData.Hex); inner[i]=System.Array.ConvertAll(BloomData.InnerHex[i],BloomData.Hex); centers[i]=BloomData.Hex(BloomData.Centers[i]); stamens[i]=BloomData.Hex(BloomData.Stamens[i]); }
        }
        int heardVersion=-1,butterflyKey=-1,butterflyPitch;
        Vector2 butterfly=new Vector2(640,248),flightFrom=new Vector2(640,248),flightTo=new Vector2(640,248);
        float flightAt=-10,flightDuration=.35f;
        public Vector2 ButterflyPosition=>butterfly;
        public int ButterflyKey=>butterflyKey;
        public int ButterflyPitch=>butterflyPitch;
        public bool ButterflyVisible=>App!=null && App.Theme==BloomTheme.Flowers && gameObject.activeInHierarchy;
        void Update() {
            EnsurePreview();
            if(Application.isPlaying && App!=null && App.Theme==BloomTheme.Flowers){
                if(heardVersion!=App.SoundedCount){
                    heardVersion=App.SoundedCount;
                    if(App.LastSoundedKey>=0){
                        butterflyKey=App.LastSoundedKey;butterflyPitch=App.LastSoundedPitch;flightFrom=butterfly;flightAt=App.Clock;
                        flightTo=App.FlowerPosition(butterflyKey)+new Vector2(0,-76-Mathf.Clamp(butterflyPitch-12,-12,24)*.8f);
                        flightDuration=Mathf.Clamp(Vector2.Distance(flightFrom,flightTo)/2200,.12f,.38f);
                    }
                }
                float t=Mathf.Clamp01((App.Clock-flightAt)/flightDuration),ease=1-Mathf.Pow(1-t,3);
                butterfly=Vector2.Lerp(flightFrom,flightTo,ease)+new Vector2(0,-Mathf.Sin(t*Mathf.PI)*24+Mathf.Sin(App.Clock*4)*2);
            }
            if(!AuthoredArtwork)SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();}
        #if UNITY_EDITOR
        // Legacy vector source is available only for editor artwork export.
        Vector2 ScreenPoint(Vector2 p) => new Vector2((p.x/1280f-.5f)*rectTransform.rect.width,(.5f-p.y/720f)*rectTransform.rect.height);
        void Vertex(Vector2 p,Color c) { mesh.AddVert(ScreenPoint(p)-elementOrigin,c*elementTint,Vector2.zero); }
        void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color top,Color bottom) {
            int n=mesh.currentVertCount; Vertex(a,top); Vertex(b,top); Vertex(c,bottom); Vertex(d,bottom); mesh.AddTriangle(n,n+1,n+2); mesh.AddTriangle(n,n+2,n+3);
        }
        void Rect(float x,float y,float w,float h,Color top,Color bottom) { Quad(new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h),top,bottom); }
        void Disc(Vector2 p,float r,Color center,Color edge,int count=40) {
            int n=mesh.currentVertCount; Vertex(p,center);
            for(int j=0;j<=count;j++) { float a=j*Mathf.PI*2/count; Vertex(p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,edge); if(j>0)mesh.AddTriangle(n,n+j,n+j+1); }
        }
        void Line(Vector2 a,Vector2 b,float width,Color c) { var d=(b-a).normalized; var n=new Vector2(-d.y,d.x)*width*.5f; Quad(a+n,b+n,b-n,a-n,c,c); }
        static Vector2 Bezier(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t) { float u=1-t; return u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d; }
        static Vector2 Rotate(Vector2 p,float a) { float c=Mathf.Cos(a),s=Mathf.Sin(a); return new Vector2(p.x*c-p.y*s,p.x*s+p.y*c); }
        void Petal(Vector2 p,float angle,float length,float width,Color[] colors,float phase,float alpha=1) {
            float wave=Mathf.Sin(phase)*.34f*width*.22f, tip=Mathf.Cos(phase*.7f)*.34f*length*.08f;
            int n=mesh.currentVertCount;
            for(int j=0;j<=48;j++) {
                float t=j/48f;
                var upper=Bezier(Vector2.zero,new Vector2(length*.32f,-width*1.05f+wave),new Vector2(length*.78f,-width*.78f-wave*.5f),new Vector2(length,tip),t);
                var lower=Bezier(Vector2.zero,new Vector2(length*.32f,width*1.05f-wave),new Vector2(length*.78f,width*.78f+wave*.5f),new Vector2(length,tip),t);
                Color col=t<.55f ? Color.Lerp(colors[0],colors[1],t/.55f):Color.Lerp(colors[1],colors[2],(t-.55f)/.45f); col.a*=alpha;
                Vertex(p+Rotate(upper,angle),col); Vertex(p+Rotate(lower,angle),col);
                if(j>0) { int a=n+(j-1)*2; mesh.AddTriangle(a,a+2,a+1); mesh.AddTriangle(a+1,a+2,a+3); }
            }
            Color vein=new Color(1,.98f,.95f,.22f*alpha); Line(p+Rotate(new Vector2(2,0),angle),p+Rotate(new Vector2(length*.92f,tip),angle),.8f,vein);
        }
        void Leaf(Vector2 p,float angle,float length,float width) {
            int n=mesh.currentVertCount;
            for(int i=0;i<=32;i++) { float t=i/32f; Color c=Color.Lerp(BloomData.Hex("2b5e43"),BloomData.Hex("78c286"),t); float w=2*t*(1-t)*width; Vertex(p+Rotate(new Vector2(t*length,-w),angle),c); Vertex(p+Rotate(new Vector2(t*length,w),angle),c); if(i>0) {int k=n+2*(i-1); mesh.AddTriangle(k,k+2,k+1);mesh.AddTriangle(k+1,k+2,k+3);} }
            Line(p,p+Rotate(new Vector2(length*.88f,0),angle),.8f,new Color(.92f,1,.93f,.35f));
        }
        public void PopulatePart(VertexHelper vh,FlowerVisualPart part,int index,Vector2 origin,Color tint){
            EnsurePreview();vh.Clear();if(App==null || App.Theme!=BloomTheme.Flowers)return;
            mesh=vh;elementOrigin=origin;elementTint=tint;float time=App.Clock;
            if(part==FlowerVisualPart.Background){
            Rect(0,0,1280,187,SkyTop,SkyMiddle);
            Rect(0,187,1280,197,SkyMiddle,Horizon);
            Rect(0,384,1280,150,Horizon,Sand);
            Disc(new Vector2(665,202),300*(1+App.Audio.Energy*.08f),new Color(1,.96f,.82f,.85f),new Color(1,.83f,.51f,0),80);
            // Long drifting cloud ribbon.
            int cloud=mesh.currentVertCount;
            for(int i=0;i<=160;i++) {float t=i/160f; float y=160+Mathf.Sin(t*5+time*.12f)*25; Vertex(new Vector2(t*1280,y),new Color(1,.97f,.93f,.24f)); Vertex(new Vector2(t*1280,y+37),new Color(1,.97f,.93f,.12f)); if(i>0) {int k=cloud+2*(i-1);mesh.AddTriangle(k,k+2,k+1);mesh.AddTriangle(k+1,k+2,k+3);} }
            // Flat topped mesa behind the red hills.
            path.Clear(); path.Add(new Vector2(330,534));path.Add(new Vector2(500,458));path.Add(new Vector2(557,428));path.Add(new Vector2(736,428));path.Add(new Vector2(806,461));path.Add(new Vector2(960,534));
            int start=mesh.currentVertCount; for(int i=0;i<path.Count;i++)Vertex(path[i],Color.Lerp(BloomData.Hex("7c6f8c"),BloomData.Hex("c47d5e"),(path[i].y-428)/106));for(int i=1;i<path.Count-1;i++)mesh.AddTriangle(start,start+i,start+i+1);
            for(int l=0;l<3;l++) {
                int k=mesh.currentVertCount; float baseY=508+l*39, amp=18+l*5;
                Color c1=BloomData.Hex(l==0?"b8503a":l==1?"cf5c3c":"df7249"),c2=BloomData.Hex(l==0?"7c2d26":l==1?"8a3224":"963c28");
                for(int i=0;i<=240;i++) {float x=i*(1280f/240),y=baseY+Mathf.Sin(x*(.0055f-l*.00085f)+.6f+l*1.6f+time*.12f)*amp+Mathf.Cos(x*.002f-l)*amp*.45f;Vertex(new Vector2(x,y),c1);Vertex(new Vector2(x,720),c2);if(i>0){int n=k+(i-1)*2;mesh.AddTriangle(n,n+2,n+1);mesh.AddTriangle(n+1,n+2,n+3);} }
            }
            Rect(0,620,1280,100,new Color(.84f,.42f,.26f,.12f),new Color(.16f,.08f,.09f,.72f));
            }
            if(part==FlowerVisualPart.Flower){
            for(int i=0;i<7;i++) {
                if(i!=index)continue;
                float glow=App.Glow[i]; Color beam=outer[i][2]; beam.a=glow*.2f;
                Quad(new Vector2(BloomData.KeyX(i)-8,150),new Vector2(BloomData.KeyX(i)+8,150),new Vector2(BloomData.KeyX(i)+24,700),new Vector2(BloomData.KeyX(i)-24,700),new Color(beam.r,beam.g,beam.b,0),beam);
                Flower(i,time);
            }
            }
            if(part==FlowerVisualPart.Particles){
            for(int i=0;i<65;i++) {float x=Mathf.Repeat(i*197.3f+time*(5+i%5),1280), y=Mathf.Repeat(i*71.7f-time*(3+i%4),720);Disc(new Vector2(x,y),1+i%3*.4f,new Color(1,.92f,.69f,.45f),new Color(1,.92f,.69f,0),8);}
            foreach(var p in App.Falling) {float t=Mathf.Clamp01(p.Progress),s=.5f-.5f*Mathf.Cos(t*Mathf.PI);Vector2 pos=Vector2.Lerp(p.Start,new Vector2(BloomData.KeyX(p.Note),606),s);pos.x+=Mathf.Sin(t*Mathf.PI*2+p.Phase)*14*Mathf.Sin(t*Mathf.PI);Petal(pos,Mathf.PI*.5f+Mathf.Sin(time*2+p.Phase)*.25f,38,18*(.72f+.28f*Mathf.Cos(time*3+p.Phase)),outer[p.Note],time*3,Mathf.Clamp01(p.Life));}
            }
            if(part==FlowerVisualPart.Butterfly)Butterfly(time);
        }
        void Butterfly(float time){
            int key=Mathf.Max(0,butterflyKey);float flap=.35f+.65f*Mathf.Abs(Mathf.Sin(time*17));
            Color bright=Color.Lerp(outer[key][1],new Color(1,.92f,.65f),.32f),edge=outer[key][0];
            float recent=Mathf.Clamp01(1-(time-flightAt)/.5f);
            for(int i=1;i<=4;i++){var p=Vector2.Lerp(butterfly,flightFrom,i*.045f);Disc(p,2.2f-i*.3f,new Color(1,.95f,.7f,recent*(.5f-i*.08f)),new Color(1,.95f,.7f,0),10);}
            Disc(butterfly,30,new Color(1,.97f,.75f,.17f),new Color(1,.97f,.75f,0),32);
            var palette=new[]{edge,bright,new Color(1,.97f,.84f)};
            foreach(int side in new[]{-1,1}){
                float a=side<0?-2.45f:-.69f;
                Petal(butterfly+new Vector2(side*2,-1),a,29*flap,14,palette,time*4);
                Petal(butterfly+new Vector2(side*2,2),-a,20*flap,12,palette,time*4+.5f);
                Disc(butterfly+new Vector2(side*(10+6*flap),-8),2.4f,new Color(1,.98f,.85f),bright,12);
            }
            Line(butterfly+new Vector2(0,-9),butterfly+new Vector2(0,10),3,new Color(.20f,.13f,.27f));
            Disc(butterfly+new Vector2(0,-10),3.2f,new Color(.24f,.15f,.30f),new Color(.24f,.15f,.30f),12);
            for(int side=-1;side<=1;side+=2)Line(butterfly+new Vector2(0,-11),butterfly+new Vector2(side*7,-18),1,new Color(.24f,.15f,.30f));
        }
        void Flower(int i,float time) {
            Vector2 p=DefaultFlowerPosition(i);float open=App.Open[i],r=BloomData.Radius[i]*.84f*(.82f+open*.52f),w=r*BloomData.Aspect[i]*(.86f+open*.34f);
            if(App.Glow[i]>.02f)Line(new Vector2(BloomData.KeyX(i),594),p+new Vector2(0,r),2.5f,new Color(1,.91f,.62f,App.Glow[i]*.65f));
            if(App.UI!=null && App.UI.KeyState(i)==BloomKeyState.Target)Disc(p,r*1.7f,new Color(1,.86f,.42f,.23f),new Color(1,.86f,.42f,0));
            if(App.Feedback.State(i,-1,AudioSettings.dspTime)==BloomKeyState.Wrong)Disc(p,r*1.4f,new Color(.95f,.2f,.23f,.3f),new Color(.95f,.2f,.23f,0));
            Color halo=outer[i][2];halo.a=.14f+App.Glow[i]*.25f;Disc(p,r*1.9f,halo,new Color(halo.r,halo.g,halo.b,0));
            Vector2 bottom=new Vector2(p.x+(i-3)*12,533),mid=new Vector2(p.x+Mathf.Sin(time*.7f+i*.85f)*16,(p.y+533)*.52f);
            Vector2 last=p+new Vector2(0,r*.22f);
            for(int n=1;n<=20;n++){float t=n/20f;Vector2 q=(1-t)*(1-t)*(p+new Vector2(0,r*.22f))+2*(1-t)*t*mid+t*t*bottom;Line(last,q,3.5f,BloomData.Hex("3b7a57"));last=q;}
            Leaf(mid-new Vector2(0,10),-2.55f+Mathf.Sin(time*1.2f+i)*.08f,32,22);Leaf(mid+new Vector2(0,8),-.55f+Mathf.Sin(time*1.1f+i)*.08f,35,24);
            for(int j=0;j<BloomData.Petals[i];j++) {float attached=App.Attached[i][j]; if(attached<.02f)continue;float a=j*2*Mathf.PI/BloomData.Petals[i]-Mathf.PI*.5f; a+=(1-Mathf.Min(1,open))*Mathf.Sin(a)*.22f+Mathf.Sin(time*.65f+i*.85f)*.065f;Petal(p,a,r*(.5f+.55f*attached),w*(.55f+.5f*attached),outer[i],time*1.8f+j*1.9f,Mathf.Min(1,attached*1.15f));}
            for(int j=0;j<BloomData.Petals[i];j++)Petal(p,(j+.5f)*2*Mathf.PI/BloomData.Petals[i]-Mathf.PI*.5f,r*(.52f+open*.36f),w*(.52f+open*.32f),inner[i],time*2.1f+j*1.1f,.96f);
            float cr=r*(.17f+open*.1f);Disc(p,cr,centers[i],new Color(outer[i][0].r,outer[i][0].g,outer[i][0].b,0),24);
            for(int s=0;s<11;s++){float a=s*Mathf.PI*2/11+time*.25f;Vector2 end=p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*cr*(.7f+open*.68f);Line(p,end,1.1f,stamens[i]);Disc(end,1.8f,stamens[i],stamens[i],8);}
        }
        #endif
    }
}
