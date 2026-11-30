using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DesertBloom {
    public sealed partial class BloomUI {
        Texture2D ivoryTexture;Sprite ivorySprite;
        void StyleKeyboard(RectTransform keyboard){
            if(authoredDesign && Appearance!=null && Appearance.Key!=null){ivorySprite=Appearance.Key;return;}
            const int w=128,h=256;const float radius=14;
            ivoryTexture=new Texture2D(w,h,TextureFormat.RGBA32,false){name="Ivory key surface",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                float dx=Mathf.Max(Mathf.Abs(x+.5f-w*.5f)-(w*.5f-radius),0),dy=Mathf.Max(Mathf.Abs(y+.5f-h*.5f)-(h*.5f-radius),0);
                var c=Color.Lerp(new Color(.88f,.87f,.82f),new Color(1,.995f,.97f),Mathf.Pow(y/(h-1f),.42f));c.a=Mathf.Clamp01(radius+.5f-Mathf.Sqrt(dx*dx+dy*dy));pixels[y*w+x]=c;
            }
            ivoryTexture.SetPixels(pixels);ivoryTexture.Apply();
            ivorySprite=Sprite.Create(ivoryTexture,new Rect(0,0,w,h),new Vector2(.5f,.5f),200,0,SpriteMeshType.FullRect,new Vector4(16,16,16,16));
            keyboard.GetComponent<Image>().color=new Color(.07f,.105f,.135f,.96f);
            Image(keyboard,"Keyboard rail",8,2,768,2,new Color(1,.96f,.82f,.28f),false);
            for(int i=0;i<7;i++){
                Place(PianoKeys[i],9+i*(768f/7),7,107,112);
                var shadow=Image(PianoKeys[i].transform,"Key depth",0,4,107,112,new Color(.015f,.025f,.035f,.7f));shadow.transform.SetAsFirstSibling();
                Place(keys[i],0,0,107,112);keys[i].sprite=ivorySprite;keys[i].type=UnityEngine.UI.Image.Type.Sliced;
                Image(keys[i].transform,"Surface glint",9,4,89,1,new Color(1,1,1,.55f),false).transform.SetAsFirstSibling();
                Image(keys[i].transform,"Key bevel",9,105,89,2,new Color(1,1,1,.45f),false).transform.SetAsFirstSibling();
                var badge=Image(keys[i].transform,"Shortcut badge",38,78,31,23,new Color(.12f,.19f,.23f,.09f));badge.transform.SetSiblingIndex(2);
                Place(noteLabels[i],0,25,107,40);noteLabels[i].fontSize=32;noteLabels[i].fontStyle=FontStyles.Normal;
                Place(keyShortcuts[i],0,78,107,23);keyShortcuts[i].fontSize=14;keyShortcuts[i].fontStyle=FontStyles.Bold;
                Place(keyIcons[i],86,10,13,13);Place(hints[i],7,7,93,4);
                var glow=keys[i].transform.Find("Press glow");if(glow!=null)Place(glow.GetComponent<RectTransform>(),1,1,105,110);
            }
        }
        void DestroyKeyboardSkin(){if(ivorySprite)Destroy(ivorySprite);if(ivoryTexture)Destroy(ivoryTexture);}
    }
}
