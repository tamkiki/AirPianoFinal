using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DesertBloom
{
    public sealed partial class BloomUI
    {
        readonly TMP_Text[] keyStatus=new TMP_Text[7];
        readonly TMP_Text[] keyShortcuts=new TMP_Text[7];
        readonly Image[] keyIcons=new Image[7];
        Sprite correctIcon,wrongIcon,missIcon;
        static readonly Color GrayKey=Color.white,GoldKey=new Color(242/255f,198/255f,109/255f,1),GreenKey=new Color(141/255f,189/255f,157/255f,1),RedKey=new Color(228/255f,154/255f,159/255f,1);
        public bool VerdictVisible => false;
        public string VerdictText => "";
        public Color KeyColor(int note)=>keys[note].color;
        int TargetNote() {
            if(app.Challenge.ResultsVisible || app.Replay)return -1;
            if(app.Challenge.Active)return app.Challenge.CueKey;
            if(GameModeSelected)return -1;
            if(app.DinoTheme && app.Dino!=null && !app.Dino.IdleCueReady)return -1;
            return app.Guide?app.SelectedSong.Notes[app.GuideStep]:-1;
        }
        public BloomKeyState KeyState(int note)=>app.Feedback.State(note,TargetNote(),app.Challenge.Active?app.Challenge.PresentationTime:AudioSettings.dspTime);
        void InitializeFeedbackUI() {
            if(Appearance!=null && Appearance.Correct!=null){correctIcon=Appearance.Correct;wrongIcon=Appearance.Wrong;missIcon=Appearance.Miss;}else{correctIcon=MakeVerdictIcon(0);wrongIcon=MakeVerdictIcon(1);missIcon=MakeVerdictIcon(2);}
            for(int i=0;i<7;i++){keyIcons[i].sprite=correctIcon;keyIcons[i].gameObject.SetActive(false);}
        }
        void RefreshKeyboard() {
            double now=app.Challenge.Active?app.Challenge.PresentationTime:AudioSettings.dspTime;int target=TargetNote();
            for(int i=0;i<7;i++) {
                var state=app.Feedback.State(i,target,now);Color c=Appearance!=null?Appearance.IdleKey:GrayKey;
                float beatFlash=app.Challenge.Active?Mathf.Exp(-Mathf.Pow((float)((now-app.Challenge.Engine.Due)/.09),2)):.25f;
                if(state==BloomKeyState.Target)c=Color.Lerp(Appearance!=null?Appearance.TargetKey:GoldKey,new Color(1,.91f,.68f,1),.06f+.12f*beatFlash);
                else if(state==BloomKeyState.Correct || state==BloomKeyState.Played)c=Appearance!=null?Appearance.CorrectKey:GreenKey;
                else if(state==BloomKeyState.Wrong || state==BloomKeyState.Miss)c=Appearance!=null?Appearance.WrongKey:RedKey;
                keys[i].color=c;hints[i].enabled=state==BloomKeyState.Target;
                if(state==BloomKeyState.Target){
                    float progress=app.Challenge.Active?Mathf.Clamp01(1+(float)((now-app.Challenge.Engine.Due)/app.Challenge.Chart.GoodWindow)):1;
                    hints[i].rectTransform.sizeDelta=new Vector2(93*progress,4);
                    hints[i].color=Color.Lerp(new Color(1,.83f,.36f,1),Color.white,beatFlash);
                }
                Color textColor=ReadableKeyInk(c);
                noteLabels[i].color=textColor;
                string status=state==BloomKeyState.Target?"Press":(state==BloomKeyState.Correct || state==BloomKeyState.Played)?"Correct":(state==BloomKeyState.Wrong || state==BloomKeyState.Miss)?"Miss":"";
                keyStatus[i].text=GameModeSelected?status:"";
                keyStatus[i].color=textColor;
                keyShortcuts[i].color=textColor;
                bool icon=!GameModeSelected && !app.Guide && (state==BloomKeyState.Correct || state==BloomKeyState.Wrong || state==BloomKeyState.Miss);
                keyIcons[i].gameObject.SetActive(icon);if(icon){keyIcons[i].sprite=state==BloomKeyState.Correct?correctIcon:state==BloomKeyState.Wrong?wrongIcon:missIcon;keyIcons[i].color=textColor;}
                string name=(i+1).ToString();if(noteLabels[i].text!=name)noteLabels[i].text=name;
            }
        }
        // Feedback colors are designer-editable. Keep numbers, shortcuts and symbols readable.
        static Color ReadableKeyInk(Color background){
            float luminance=.2126f*Mathf.GammaToLinearSpace(background.r)+.7152f*Mathf.GammaToLinearSpace(background.g)+.0722f*Mathf.GammaToLinearSpace(background.b);
            var dark=new Color(.04f,.06f,.08f,1);
            float darkLuminance=.2126f*Mathf.GammaToLinearSpace(dark.r)+.7152f*Mathf.GammaToLinearSpace(dark.g)+.0722f*Mathf.GammaToLinearSpace(dark.b);
            float lightContrast=1.05f/(luminance+.05f),darkContrast=(luminance+.05f)/(darkLuminance+.05f);
            if(lightContrast>=darkContrast)return Color.white;
            return darkContrast>=4.5f?dark:Color.black;
        }
        static float DistanceToSegment(Vector2 p,Vector2 a,Vector2 b){float t=Mathf.Clamp01(Vector2.Dot(p-a,b-a)/(b-a).sqrMagnitude);return Vector2.Distance(p,Vector2.Lerp(a,b,t));}
        static Sprite MakeVerdictIcon(int type) {
            const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++) {
                var p=new Vector2(x+.5f,y+.5f);float d;
                if(type==0)d=Mathf.Min(DistanceToSegment(p,new Vector2(24,62),new Vector2(51,36)),DistanceToSegment(p,new Vector2(51,36),new Vector2(105,96)));
                else if(type==1)d=Mathf.Min(DistanceToSegment(p,new Vector2(30,30),new Vector2(98,98)),DistanceToSegment(p,new Vector2(30,98),new Vector2(98,30)));
                else d=Mathf.Min(DistanceToSegment(p,new Vector2(64,50),new Vector2(64,100)),Vector2.Distance(p,new Vector2(64,28)));
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(6.5f-d));
            }
            texture.SetPixels(pixels);texture.Apply();return Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100);
        }
        static void DestroyIcon(Sprite icon){if(icon){Destroy(icon.texture);Destroy(icon);}}
    }
}
