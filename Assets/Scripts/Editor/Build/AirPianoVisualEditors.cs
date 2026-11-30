using UnityEditor;
using UnityEditor.UI;
using UnityEngine;
namespace DesertBloom.Editor {
    [CustomEditor(typeof(FlowerVisual)),CanEditMultipleObjects]
    public sealed class FlowerVisualEditor:ImageEditor {
        public override void OnInspectorGUI(){base.OnInspectorGUI();serializedObject.Update();EditorGUILayout.Space();EditorGUILayout.PropertyField(serializedObject.FindProperty("Controller"));EditorGUILayout.PropertyField(serializedObject.FindProperty("Part"));var note=serializedObject.FindProperty("Note");note.intValue=EditorGUILayout.Popup("Input key",note.intValue,new[]{"1 / A","2 / S","3 / D","4 / F","5 / G","6 / H","7 / J"});foreach(string property in new[]{"BloomGrowth","BloomCenterOffset","FeedbackTintStrength","TargetColor","CorrectColor","WrongColor"})EditorGUILayout.PropertyField(serializedObject.FindProperty(property));serializedObject.ApplyModifiedProperties();}
    }
    [CustomEditor(typeof(DinoSceneVisual)),CanEditMultipleObjects]
    public sealed class DinoSceneVisualEditor:ImageEditor {
        public override void OnInspectorGUI(){var visual=(DinoSceneVisual)target;if(!visual.AuthoredSpriteArt || visual.Part==DinoVisualPart.Lanes)base.OnInspectorGUI();else{EditorGUILayout.HelpBox("Edit artwork on the child Images. This component connects those saved objects to movement and note timing.",MessageType.Info);if(visual.Artwork!=null && GUILayout.Button("Select artwork Image"))Selection.activeGameObject=visual.Artwork.gameObject;}serializedObject.Update();EditorGUILayout.Space();EditorGUILayout.PropertyField(serializedObject.FindProperty("Controller"));EditorGUILayout.PropertyField(serializedObject.FindProperty("Part"));var note=serializedObject.FindProperty("Note");note.intValue=EditorGUILayout.Popup("Input key",note.intValue,new[]{"1 / A","2 / S","3 / D","4 / F","5 / G","6 / H","7 / J"});foreach(string property in new[]{"Artwork","CaughtApple","TargetMarker","CharacterAnimator","LaneMarkers"})EditorGUILayout.PropertyField(serializedObject.FindProperty(property),true);serializedObject.ApplyModifiedProperties();}
    }
}
