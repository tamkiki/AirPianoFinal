using UnityEditor;
using UnityEngine;
namespace DesertBloom.Editor {
 [InitializeOnLoad]
 public static class BloomDisplaySetup {
  static BloomDisplaySetup(){EditorApplication.delayCall+=RestoreGameViews;EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode)RestoreGameViews();};}
  [MenuItem("AirPiano/Display/Apply Desktop Quality")]
  public static void ConfigureProject(){
   PlayerSettings.macRetinaSupport=true;
   PlayerSettings.resizableWindow=true;
   PlayerSettings.allowFullscreenSwitch=true;
   PlayerSettings.use32BitDisplayBuffer=true;
   #if UNITY_EDITOR_WIN
   PlayerSettings.useFlipModelSwapchain=true;
   #endif
   var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
   var native=settings.FindProperty("defaultIsNativeResolution");if(native!=null)native.boolValue=true;
   var scaling=settings.FindProperty("resolutionScalingMode");if(scaling!=null)scaling.intValue=0;
   settings.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.SaveAssets();
  }
  [MenuItem("AirPiano/Display/Restore Sharp Game View")]
  public static void RestoreGameViews(){
   var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");if(type==null)return;
   foreach(var obj in Resources.FindObjectsOfTypeAll(type)){
    var view=(EditorWindow)obj;var serialized=new SerializedObject(view);var low=serialized.FindProperty("m_LowResolutionForAspectRatios");
    if(low!=null){if(low.propertyType==SerializedPropertyType.Boolean)low.boolValue=false;else if(low.isArray)for(int i=0;i<low.arraySize;i++){var item=low.GetArrayElementAtIndex(i);if(item.propertyType==SerializedPropertyType.Boolean)item.boolValue=false;else if(item.propertyType==SerializedPropertyType.Integer)item.intValue=0;}}
    var zoom=serialized.FindProperty("m_ZoomArea.m_Scale");if(zoom!=null)zoom.vector2Value=Vector2.one;
    var scale=serialized.FindProperty("m_defaultScale");if(scale!=null)scale.floatValue=1;
    serialized.ApplyModifiedPropertiesWithoutUndo();view.Repaint();
   }
  }
 }
}
