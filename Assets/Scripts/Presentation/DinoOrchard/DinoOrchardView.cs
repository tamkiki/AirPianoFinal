using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace DesertBloom {
 [RequireComponent(typeof(CanvasRenderer))]
 [ExecuteAlways]
 public sealed partial class DinoOrchardView:MaskableGraphic {
  [Header("Apple movement")]
  public float SpawnY=232,CatchY=404;
  [Header("Dinosaur movement")]
  [Min(100)] public float TravelSpeed=5500;
  [Range(.01f,.5f)] public float MovementStartSeconds=.10f;
  [Header("Scene artwork")]
  public DinoSceneVisual[] Visuals;
  [SerializeField] RectTransform labelRoot;
  Vector2 elementOrigin;Color elementTint=Color.white;Sprite elementSprite;Vector2 elementSize;
  public void EnsurePreview(){if(Application.isPlaying)return;var layout=GetComponentInParent<AirPianoSceneLayout>();if(layout!=null){app=layout.GameManager;app.EnsureDesignPreview();}}

  double Lead=>app.Replay?1.15:app.Challenge.CueLeadSeconds;
  BloomApp app;VertexHelper mesh;float x=640,fromX=640,targetX=640,facing=1;double moveAt,moveLength,lastCatch=-100,shakeUntil;
  struct AppleView {public int Key,Pitch,Group;public float Y,Alpha;public bool Target;}
  struct Flight {public int Key,Pitch;public Vector2 Start,Burst,Destination;public double At,Duration;public bool Success,Ate;}
  readonly List<AppleView> views=new List<AppleView>(8);readonly List<Flight> flights=new List<Flight>(24);readonly List<BloomVisualNote> schedule=new List<BloomVisualNote>(64);
  [SerializeField,HideInInspector] TMP_Text[] notes=new TMP_Text[16],shortcuts=new TMP_Text[16];readonly int[] labelPitch=new int[16],labelKey=new int[16];
  BloomSong groupedSong;int[] phraseGroups;
  double visualRunOrigin=double.NaN,missUntil,biteUntil;
  [SerializeField] public DinoOrchardBackdrop backdrop;
  static readonly Dictionary<int,Vector2[]> circles=new Dictionary<int,Vector2[]>();
  public int DynamicVertexCount {get;private set;}
  public void BenchmarkPopulate(VertexHelper vh){
   #if UNITY_EDITOR
   PopulatePart(vh,DinoVisualPart.All,-1,Vector2.zero,Color.white,null,Vector2.zero);
   #else
   vh.Clear();
   #endif
  }
  [SerializeField] TMP_Text sceneStatus;
  static readonly Dictionary<string,Color> palette=new Dictionary<string,Color>();
  public int AcceptedCount {get;private set;}public int EatenCount {get;private set;}public int WrongCount {get;private set;}public int MissCount {get;private set;}
  public int LastKey {get;private set;}=-1;public float AvatarX=>x;public float TargetX=>targetX;public int VisibleApples=>views.Count;
  public int HighlightedKey {get{foreach(var v in views)if(v.Target)return v.Key;return -1;}}
  public int HighlightedPitch {get{foreach(var v in views)if(v.Target)return v.Pitch;return 0;}}
  public float PreviewY=>views.Count>0?views[0].Y:-1;
  public bool AvatarFacingRight=>facing>=0;
  public bool AvatarWarning=>app!=null && app.PerformanceTime<shakeUntil;
  public bool AvatarEating=>app!=null && app.PerformanceTime<biteUntil;
  public float AvatarBob {get{if(app==null)return 0;double now=app.PerformanceTime;float gait=Moving?Mathf.Sin((float)now*28):0,hop=Mathf.Sin(Mathf.Clamp01((float)((now-lastCatch)/.3))*Mathf.PI)*5;return (Moving?Mathf.Abs(gait)*2:Mathf.Sin((float)now*2)*.7f)-hop;}}
  public bool TryGetApplePose(int key,out Vector2 position,out bool target){foreach(var v in views)if(v.Key==key){position=new Vector2(BloomData.KeyX(key),v.Y);target=v.Target;return true;}position=default;target=false;return false;}
  public bool TryGetCatchPose(int key,out Vector2 position,out float scale,out float alpha){
   position=default;scale=1;alpha=0;if(app==null || flights.Count==0)return false;
   var f=flights[flights.Count-1];double now=app.PerformanceTime;if(f.Key!=key || f.Ate || now>=f.At+f.Duration)return false;
   float p=Mathf.Clamp01((float)((now-f.At)/f.Duration));position=FlightPosition(f,p,now);scale=1-.85f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,1,p));alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1,p));return true;
  }
  public bool HasArtworkTarget(int key)=>app!=null && app.Challenge.Active && app.Challenge.CueKey==key;
  #if UNITY_EDITOR
  public void BakeAvatarArtwork(VertexHelper vh,float phase,bool moving,bool eating){
   EnsurePreview();float savedX=x,savedTarget=targetX;double savedBite=biteUntil;float savedFacing=facing;
   try{vh.Clear();mesh=vh;elementOrigin=Vector2.zero;elementTint=Color.white;elementSprite=null;x=640;targetX=moving?650:640;facing=1;biteUntil=eating?10:-1;DrawDino(phase);}finally{x=savedX;targetX=savedTarget;biteUntil=savedBite;facing=savedFacing;}
  }
  public void BakeAppleArtwork(VertexHelper vh,bool badge){EnsurePreview();vh.Clear();mesh=vh;elementOrigin=Vector2.zero;elementTint=Color.white;elementSprite=null;DrawApple(new Vector2(640,320),1,false,0,badge);}
  #endif
  public float HighlightedY {get{foreach(var v in views)if(v.Target)return v.Y;return -1;}}
  public bool Moving=>Mathf.Abs(x-targetX)>.5f;public bool LabelsHidden {get{foreach(var t in notes)if(t!=null && t.gameObject.activeSelf)return false;return true;}}
  public int ActiveFlights{get{int count=0;foreach(var f in flights)if(!f.Ate)count++;return count;}}
  public bool IdleCueReady=>AudioSettings.dspTime-lastCatch>.48 && !flights.Exists(f=>!f.Ate);
  public bool SettlingResult=>app!=null && app.DinoTheme && app.Challenge.ResultsVisible && app.Challenge.Engine.Result.Completed && app.RecordedCount>0 && (app.PendingCount>0 || AudioSettings.dspTime-lastCatch<.52 || flights.Exists(f=>f.Success && !f.Ate));
  public string SceneStatus=>sceneStatus==null?"":sceneStatus.text;
  static Color C(string hex){if(!palette.TryGetValue(hex,out var color)){color=BloomData.Hex(hex);palette.Add(hex,color);}return color;}
  static Color Fade(Color c,float a){c.a*=a;return c;}
  public void Initialize(BloomApp performance){
   app=performance;raycastTarget=false;
   // Keep scenery outside the animated canvas: a moving jaw must not rebuild the landscape.
   if(backdrop==null){
    var scenery=new GameObject("Environment",typeof(RectTransform),typeof(CanvasRenderer));
    scenery.transform.SetParent(transform.parent,false);scenery.transform.SetSiblingIndex(transform.GetSiblingIndex());
    var rect=(RectTransform)scenery.transform;rect.anchorMin=rectTransform.anchorMin;rect.anchorMax=rectTransform.anchorMax;rect.pivot=rectTransform.pivot;rect.sizeDelta=rectTransform.sizeDelta;rect.anchoredPosition=rectTransform.anchoredPosition;
    backdrop=scenery.AddComponent<DinoOrchardBackdrop>();
   }
   backdrop.Initialize(this);
   if(labelRoot==null){labelRoot=new GameObject("Note labels",typeof(RectTransform)).GetComponent<RectTransform>();labelRoot.SetParent(transform,false);labelRoot.anchorMin=labelRoot.anchorMax=new Vector2(0,1);labelRoot.pivot=new Vector2(0,1);labelRoot.sizeDelta=new Vector2(1280,720);labelRoot.anchoredPosition=Vector2.zero;}
   if(GetComponent<Canvas>()==null)gameObject.AddComponent<Canvas>();
   app.NoteSounded-=Sounded;app.NoteSounded+=Sounded;app.Challenge.Engine.Judged-=Judged;app.Challenge.Engine.Judged+=Judged;
   var font=Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
   for(int i=0;i<notes.Length;i++){if(notes[i]==null)notes[i]=Label("Number "+(i+1),font,17,48,26);if(shortcuts[i]==null)shortcuts[i]=Label("Shortcut "+(i+1),font,9,18,16);labelPitch[i]=int.MinValue;labelKey[i]=-1;}
   if(sceneStatus==null){sceneStatus=Label("Orchard transition",font,22,220,38);sceneStatus.rectTransform.anchoredPosition=new Vector2(640,-164);sceneStatus.color=C("284b47");}
   RefreshTheme();
  }
  TMP_Text Label(string name,TMP_FontAsset font,float size,float w,float h){var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(labelRoot,false);var r=(RectTransform)go.transform;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);var t=go.AddComponent<TextMeshProUGUI>();t.font=font;t.fontSize=size;t.fontStyle=FontStyles.Bold;t.alignment=TextAlignmentOptions.Center;t.raycastTarget=false;t.enableWordWrapping=false;go.SetActive(false);return t;}
  public void RefreshTheme(){views.Clear();for(int i=0;i<notes.Length;i++){if(notes[i]!=null)notes[i].gameObject.SetActive(false);if(shortcuts[i]!=null)shortcuts[i].gameObject.SetActive(false);}if(sceneStatus!=null)sceneStatus.gameObject.SetActive(false);if(backdrop!=null)backdrop.gameObject.SetActive(app.DinoTheme);SetVerticesDirty();canvasRenderer.cull=false;}
  // Transport changes cancel visual work only; no catch may survive a reset or become a new reward.
  public void ResetScene(){views.Clear();flights.Clear();lastCatch=-100;shakeUntil=missUntil=biteUntil=0;visualRunOrigin=double.NaN;MoveTo(BloomData.KeyX(3),AudioSettings.dspTime);RefreshTheme();}
  float PositionAt(double now){float t=moveLength>0?Mathf.Clamp01((float)((now-moveAt)/moveLength)):1;return Mathf.Lerp(fromX,targetX,t*t*(3-2*t));}
  void MoveTo(float destination,double now){x=PositionAt(now);fromX=x;targetX=destination;if(Mathf.Abs(targetX-x)>1)facing=Mathf.Sign(targetX-x);moveAt=now;moveLength=MovementStartSeconds+Mathf.Abs(targetX-x)/TravelSpeed;}
  float DropY(double due,double now)=>Mathf.Lerp(SpawnY,CatchY,Mathf.Clamp01((float)(1-(due-now)/Lead)));
  int Group(int step){if(groupedSong!=app.SelectedSong){groupedSong=app.SelectedSong;phraseGroups=new int[groupedSong.Notes.Length];int group=0;for(int i=1;i<phraseGroups.Length;i++){if(BloomArrangement.Chord(groupedSong,i,out _,out bool attack) && attack)group++;phraseGroups[i]=group;}}return phraseGroups[Mathf.Clamp(step,0,phraseGroups.Length-1)];}
  public void ReactToInput(int key,double now){if(app==null || !app.DinoTheme)return;LastKey=key;MoveTo(BloomData.KeyX(key),now);if(app.Feedback.State(key,-1,now)==BloomKeyState.Wrong)shakeUntil=now+.55;}
  public void ShiftClock(double delta){moveAt+=delta;lastCatch+=delta;shakeUntil+=delta;missUntil+=delta;biteUntil+=delta;if(!double.IsNaN(visualRunOrigin))visualRunOrigin+=delta;for(int i=0;i<flights.Count;i++){var f=flights[i];f.At+=delta;flights[i]=f;}}
  void Sounded(BloomApp.SoundedNote note){
   if(app==null || !app.DinoTheme || note.Source==BloomApp.NoteSource.Preview)return;
   double now=app.PerformanceTime;LastKey=note.Note;if(note.Source==BloomApp.NoteSource.Demo || note.Source==BloomApp.NoteSource.Take)MoveTo(BloomData.KeyX(note.Note),now);
   if(note.Source==BloomApp.NoteSource.Warmup){if(app.Feedback.State(note.Note,-1,now)==BloomKeyState.Wrong)shakeUntil=now+.55;return;}
   if(!note.Settings.RewardFlower){WrongCount++;shakeUntil=now+.55;return;}
   AcceptedCount++;lastCatch=now;float y=CatchY;
   if(note.Source==BloomApp.NoteSource.Live){
    if(app.Challenge.Active || app.Challenge.ResultsVisible){int step=Mathf.Clamp(app.Challenge.Engine.Index-1,0,app.Challenge.Chart.Onsets.Length-1);y=DropY(app.Challenge.Engine.Origin+app.Challenge.Engine.TimelineDelay+app.Challenge.Chart.Onsets[step],now);}
    else y=app.Guide?337:CatchY-28;
   }
   if(flights.Count>=24)flights.RemoveAt(0);flights.Add(new Flight{Key=note.Note,Pitch=note.Settings.MelodyPitch,Start=new Vector2(targetX,y),At=now,Duration=Math.Max(.16,moveAt+moveLength-now+.025),Destination=new Vector2(targetX+facing*37,455),Success=true});
  }
  void Judged(BloomJudgment judgment,int actual,int expected,double now){
   if(app==null || !app.DinoTheme || judgment!=BloomJudgment.Miss || expected<0)return;
   MissCount++;missUntil=AudioSettings.dspTime+.38;if(flights.Count>=24)flights.RemoveAt(0);int step=Mathf.Clamp(app.Challenge.Engine.Index,0,app.SelectedSong.Notes.Length-1);
   // Let the missed fruit fall away while the chart continues to the next scheduled note.
   flights.Add(new Flight{Key=expected,Pitch=app.SelectedSong.Semitones[step],Start=new Vector2(BloomData.KeyX(expected),CatchY),At=now,Duration=.28,Success=false});
  }
  Vector2 Mouth(double now){float hop=Mathf.Sin(Mathf.Clamp01((float)((now-lastCatch)/.3))*Mathf.PI)*5;return new Vector2(x+facing*37,455-hop);}
  void LateUpdate(){
   if(!Application.isPlaying){EnsurePreview();if(notes!=null && notes.Length>=7 && notes[0]!=null)for(int i=0;i<7;i++)SetLabel(i,0,i,new Vector2(BloomData.KeyX(i),320),1,false);return;}
   if(app==null || !app.DinoTheme)return;
   if(app.Challenge.Active){if(visualRunOrigin!=app.Challenge.Engine.Origin){visualRunOrigin=app.Challenge.Engine.Origin;flights.Clear();lastCatch=-100;shakeUntil=0;}}else visualRunOrigin=double.NaN;
   double now=app.PerformanceTime;x=PositionAt(now);
   for(int i=flights.Count-1;i>=0;i--){var f=flights[i];if(now>=f.At+f.Duration && f.Success && !f.Ate){f.Ate=true;f.Burst=f.Destination;flights[i]=f;EatenCount++;if(Mathf.Abs(x-f.Destination.x)<85)biteUntil=now+.14;}if(now>f.At+f.Duration+.35)flights.RemoveAt(i);}
   views.Clear();
   if(app.Challenge.Active){var e=app.Challenge.Engine;var chart=app.Challenge.Chart;int i=e.Index;if(i<chart.Song.Notes.Length && !(app.Feedback.HoldsNextCue(now) && app.Feedback.Judgment!=BloomJudgment.Miss)){double due=e.Due;if(due-now<=Lead)views.Add(new AppleView{Key=chart.Song.Notes[i],Pitch=chart.Song.Semitones[i],Y=DropY(due,now),Alpha=1,Target=app.Challenge.CueKey==chart.Song.Notes[i],Group=Group(i)});}}
   else if(app.Demo || app.TakeReplay){app.CopyVisualSchedule(schedule);if(schedule.Count>0){var n=schedule[0];if(n.Due-now<=Lead)views.Add(new AppleView{Key=n.Key,Pitch=n.Pitch,Y=DropY(n.Due,now),Alpha=1,Target=true,Group=n.Step>=0?Group(n.Step):(int)(n.Due/3)});}}
   else if(app.Guide && (app.UI==null || !app.UI.GameModeSelected) && !app.Challenge.ResultsVisible && !app.Feedback.HoldsNextCue(now) && IdleCueReady){int step=app.GuideStep;views.Add(new AppleView{Key=app.SelectedSong.Notes[step],Pitch=app.SelectedSong.Semitones[step],Y=337+Mathf.Sin(app.Clock*2)*3,Alpha=1,Target=true,Group=Group(step)});}
   string status="";
   if(app.Challenge.Active && app.Challenge.Engine.State==BloomRunState.Countdown)status="READY  "+Math.Max(1,(int)Math.Ceiling(app.Challenge.Engine.Origin-now));
   else if(app.Challenge.Active && now-app.Challenge.Engine.Origin<.5)status="GO!";
   else if(SettlingResult)status="FINISH!";

   sceneStatus.text=status;sceneStatus.gameObject.SetActive(status.Length>0);
   // Dense recorded repeats share a preview silhouette; every sounded note still gets its own catch.
   for(int i=views.Count-1;i>0;i--)for(int j=0;j<i;j++)if(views[i].Key==views[j].Key && Mathf.Abs(views[i].Y-views[j].Y)<53){views.RemoveAt(i);break;}
   int slot=0;foreach(var v in views)SetLabel(slot++,v.Pitch,v.Key,new Vector2(BloomData.KeyX(v.Key),v.Y),v.Alpha,v.Target);
   for(int i=slot;i<notes.Length;i++){notes[i].gameObject.SetActive(false);shortcuts[i].gameObject.SetActive(false);}SetVerticesDirty();
  }
  Vector2 FlightPosition(Flight f,float p,double now){if(!f.Success)return f.Start+new Vector2(Mathf.Sin(p*7)*5,p*90);var pos=Vector2.Lerp(f.Start,f.Destination,p*p*(3-2*p));pos.y-=Mathf.Sin(p*Mathf.PI)*12;return pos;}
  void SetLabel(int i,int pitch,int key,Vector2 pos,float alpha,bool badge){if(Visuals!=null)foreach(var visual in Visuals)if(visual!=null && visual.Part==DinoVisualPart.Apple && visual.Note==key){var p=rectTransform.InverseTransformPoint(visual.rectTransform.position);pos+=new Vector2(p.x-visual.ReferenceOrigin.x,visual.ReferenceOrigin.y-p.y);break;}if(i>=notes.Length)return;var a=notes[i];a.gameObject.SetActive(true);if(labelPitch[i]!=pitch || labelKey[i]!=key){a.text=(key+1).ToString();labelPitch[i]=pitch;}a.rectTransform.anchoredPosition=new Vector2(pos.x,-pos.y-3);a.color=Fade(C("58343c"),alpha);var b=shortcuts[i];b.gameObject.SetActive(false);if(labelKey[i]!=key){b.text="ASDFGHJ"[key].ToString();labelKey[i]=key;}b.rectTransform.anchoredPosition=new Vector2(pos.x,-pos.y-26);b.color=Fade(C("284b47"),alpha);}
  protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();}
  protected override void OnDestroy(){if(app!=null){app.NoteSounded-=Sounded;if(app.Challenge!=null)app.Challenge.Engine.Judged-=Judged;}base.OnDestroy();}
  #if UNITY_EDITOR
  // Rasterized into ordinary sprites during editor authoring, never rebuilt in a player.
  void V(Vector2 p,Color color){mesh.AddVert(new Vector3(p.x-640-elementOrigin.x,360-p.y-elementOrigin.y,0),color*elementTint,Vector2.zero);}
  void Quad(float x,float y,float w,float h,Color top,Color bottom){int n=mesh.currentVertCount;V(new Vector2(x,y),top);V(new Vector2(x+w,y),top);V(new Vector2(x+w,y+h),bottom);V(new Vector2(x,y+h),bottom);mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);}
  void Oval(float x,float y,float rx,float ry,Color center,Color edge,int count=20){if(!circles.TryGetValue(count,out var unit)){unit=new Vector2[count+1];for(int i=0;i<=count;i++){float a=i*Mathf.PI*2/count;unit[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));}circles.Add(count,unit);}int n=mesh.currentVertCount;V(new Vector2(x,y),center);for(int i=0;i<=count;i++){V(new Vector2(x+unit[i].x*rx,y+unit[i].y*ry),edge);if(i>0)mesh.AddTriangle(n,n+i,n+i+1);}}
  void Line(Vector2 a,Vector2 b,float width,Color c){var d=(b-a).normalized;var normal=new Vector2(-d.y,d.x)*width*.5f;int n=mesh.currentVertCount;V(a+normal,c);V(b+normal,c);V(b-normal,c);V(a-normal,c);mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);}
  void Tri(Vector2 a,Vector2 b,Vector2 c,Color color){int n=mesh.currentVertCount;V(a,color);V(b,color);V(c,color);mesh.AddTriangle(n,n+1,n+2);}
  public void PopulatePart(VertexHelper vh,DinoVisualPart part,int index,Vector2 origin,Color tint,Sprite artwork,Vector2 size){
   EnsurePreview();vh.Clear();if(app==null || !app.DinoTheme)return;mesh=vh;elementOrigin=origin;elementTint=tint;elementSprite=artwork;elementSize=size;double now=Application.isPlaying?app.PerformanceTime:0;
   if(part==DinoVisualPart.Lanes || part==DinoVisualPart.All){
   for(int i=0;i<7;i++){float cx=BloomData.KeyX(i);if(i==(app.Challenge.Active?app.Challenge.CueKey:HighlightedKey))Quad(cx-49,230,98,272,new Color(1,.83f,.34f,.02f),new Color(1,.83f,.34f,.21f));Color lane=new Color(.97f,1,.91f,.12f);Quad(cx-49,230,98,270,new Color(lane.r,lane.g,lane.b,0),lane);Quad(cx-38,499,76,4,C("d9e9ac"),C("d9e9ac"));}
   for(int i=1;i<views.Count;i++)if(views[i-1].Group==views[i].Group){var a=new Vector2(BloomData.KeyX(views[i-1].Key),views[i-1].Y);var b=new Vector2(BloomData.KeyX(views[i].Key),views[i].Y);if(Mathf.Abs(a.y-b.y)>25)for(int k=1;k<6;k++){var p=Vector2.Lerp(a,b,k/6f);Oval(p.x,p.y,1.4f,1.4f,new Color(1,1,1,.36f),new Color(1,1,1,.36f),8);}}
   // A visible landing ring explains where the falling cue reaches its musical beat.
   foreach(var v in views)if(v.Target){float pulse=1-Mathf.Clamp01((CatchY-v.Y)/(CatchY-SpawnY));Oval(BloomData.KeyX(v.Key),CatchY,27,7,new Color(1,.91f,.52f,.12f+pulse*.2f),new Color(1,.91f,.52f,0));Line(new Vector2(BloomData.KeyX(v.Key)-22,CatchY),new Vector2(BloomData.KeyX(v.Key)+22,CatchY),2,Fade(C("fff0ad"),.5f));}
   }
   if(part==DinoVisualPart.Avatar || part==DinoVisualPart.All)DrawDino(now);
   if(part==DinoVisualPart.Apple || part==DinoVisualPart.All){
    if(!Application.isPlaying && index>=0)DrawApple(new Vector2(BloomData.KeyX(index),320),1,false,index);
   foreach(var v in views)if(index<0 || v.Key==index)DrawApple(new Vector2(BloomData.KeyX(v.Key),v.Y),v.Alpha,v.Target,v.Group,true);
   for(int fi=Math.Max(0,flights.Count-1);fi<flights.Count;fi++){var f=flights[fi];if(index>=0 && f.Key!=index)continue;float p=Mathf.Clamp01((float)((now-f.At)/f.Duration));if(!f.Ate && now<f.At+f.Duration)DrawApple(FlightPosition(f,p,now),1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1,p)),false,0,false,1-.85f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,1,p)));if(f.Ate){float age=(float)(now-f.At-f.Duration)/.35f;for(int k=0;k<5;k++){float a=k*Mathf.PI*2/5;Vector2 q=f.Burst+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(6+age*19);float r=(1-age)*2.4f;Tri(q+Vector2.up*r,q+new Vector2(-r,r),q+new Vector2(r,r),Fade(C(k%2==0?"fff0c8":"f8b47b"),1-age));}}}
   }
   DynamicVertexCount=vh.currentVertCount;
  }
  void SpriteArt(Vector2 center,float alpha,float scale=1){
   var uv=UnityEngine.Sprites.DataUtility.GetOuterUV(elementSprite);var size=elementSize*scale;var min=new Vector2(center.x-640,360-center.y)-elementOrigin-size*.5f;
   int n=mesh.currentVertCount;Color tint=elementTint;tint.a*=alpha;
   mesh.AddVert(min,tint,new Vector2(uv.x,uv.y));mesh.AddVert(min+new Vector2(size.x,0),tint,new Vector2(uv.z,uv.y));mesh.AddVert(min+size,tint,new Vector2(uv.z,uv.w));mesh.AddVert(min+new Vector2(0,size.y),tint,new Vector2(uv.x,uv.w));
   mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
  }
  public void PopulateScenery(VertexHelper vh){vh.Clear();mesh=vh;elementOrigin=Vector2.zero;elementTint=backdrop!=null?backdrop.color:Color.white;
   Quad(0,0,1280,520,C("78c9df"),C("e9f4d5"));Oval(1095,208,100,100,new Color(1,.94f,.60f,.18f),new Color(1,.94f,.60f,0),64);Oval(1095,208,37,37,C("fff0ad"),C("fff0ad"));
   for(int i=0;i<3;i++){float cx=Mathf.Repeat(i*421,1500)-100,cy=207+i%3*44;Oval(cx,cy,53,17,Fade(Color.white,.65f),Fade(Color.white,.65f));Oval(cx-21,cy-10,26,24,Fade(Color.white,.65f),Fade(Color.white,.65f));Oval(cx+17,cy-14,31,28,Fade(Color.white,.65f),Fade(Color.white,.65f));}
   for(int i=0;i<6;i++){float cx=i*285-60;Oval(cx,526,250,180+i%2*45,C("b4d7ab"),C("b4d7ab"),64);Oval(cx+100,562,190,137,C("89c5a1"),C("89c5a1"),64);}
   Quad(0,510,1280,210,C("b98c61"),C("72594f"));for(int i=0;i<24;i++){float bx=i*56;Quad(bx+1,534+(i%2)*25,53,23,Fade(C("f3cb91"),.19f),Fade(C("ddb77e"),.12f));Quad(bx+23,614,32,20,Fade(C("edbc82"),.15f),Fade(C("c39a70"),.09f));}
   Quad(0,502,1280,12,C("568b5e"),C("568b5e"));Quad(0,502,1280,5,C("a6d278"),C("a6d278"));
   for(int i=0;i<16;i++){float px=i*83+12;Line(new Vector2(px,502),new Vector2(px+3,488),2,C("4c9565"));Oval(px-3,493,5,2.5f,C("b2d687"),C("b2d687"));}
  }
  void DrawDino(double now){
   if(elementSprite!=null){SpriteArt(new Vector2(x,477),1);return;}
   float gait=Moving?Mathf.Sin((float)now*28):0,hop=Mathf.Sin(Mathf.Clamp01((float)((now-lastCatch)/.3))*Mathf.PI)*5,bob=(Moving?Mathf.Abs(gait)*2:Mathf.Sin((float)now*2)*.7f)-hop;float px=x+(now<shakeUntil?Mathf.Sin((float)now*55)*3:0);Color outline=C("315f56"),green=now<shakeUntil?C("ef6570"):now<missUntil?C("9abac2"):C("72be90"),light=now<shakeUntil?C("ff98a0"):now<missUntil?C("b6d2d6"):C("9ad5a1");
   Oval(x,501,34,5,new Color(.12f,.28f,.21f,.16f),new Color(.12f,.28f,.21f,0));
   Tri(new Vector2(px-facing*19,470+bob),new Vector2(px-facing*56,459+bob),new Vector2(px-facing*34,491+bob),outline);Tri(new Vector2(px-facing*20,474+bob),new Vector2(px-facing*49,465+bob),new Vector2(px-facing*31,487+bob),green);
   for(int i=0;i<3;i++)Tri(new Vector2(px-facing*(10+i*11),451+i*7+bob),new Vector2(px-facing*(21+i*10),444+i*9+bob),new Vector2(px-facing*(23+i*9),463+i*7+bob),C("e8b975"));
   Oval(px,477+bob,29,25,outline,outline);Oval(px,476+bob,26,22,green,green);Oval(px+facing*6,482+bob,16,17,C("f3edbc"),C("f3edbc"));
   Oval(px+facing*17,444+bob,29,26,outline,outline);Oval(px+facing*17,443+bob,26,23,light,light);Oval(px+facing*35,455+bob,19,15,outline,outline);Oval(px+facing*35,453+bob,17,13,light,light);
   Oval(px+facing*27,438+bob,7,8,Color.white,Color.white);Oval(px+facing*30,439+bob,3.4f,4,C("29443e"),C("29443e"));Oval(px+facing*31,437+bob,1.2f,1.2f,Color.white,Color.white);Oval(px+facing*21,452+bob,5,3,Fade(C("edaa91"),.8f),Fade(C("edaa91"),.8f));
   bool biting=now<biteUntil;if(flights.Count>0){var active=flights[flights.Count-1];biting|=!active.Ate && now>active.At+active.Duration-.06 && Mathf.Abs(x-active.Destination.x)<85;}
   if(biting)Oval(px+facing*39,458+bob,9,5,C("29443e"),C("29443e"),12);
   Line(new Vector2(px+facing*35,459+bob),new Vector2(px+facing*45,457+bob),2,C("315f56"));Oval(px+facing*46,449+bob,1.7f,1.5f,C("315f56"),C("315f56"));
   Oval(px-12+gait*3,498+bob,11,6,outline,outline);Oval(px+13-gait*3,498+bob,11,6,outline,outline);Oval(px-12+gait*3,496+bob,9,4,green,green);Oval(px+13-gait*3,496+bob,9,4,green,green);
   Line(new Vector2(px+facing*17,471+bob),new Vector2(px+facing*26,479+bob),6,outline);Oval(px+facing*25,477+bob,5,4,light,light);
  }
  #endif
 }
}
