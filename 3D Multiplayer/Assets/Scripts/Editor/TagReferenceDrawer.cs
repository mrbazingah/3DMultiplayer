using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(TagReference))]
public class TagReferenceDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty tagName = property.FindPropertyRelative("tagName");

        EditorGUI.BeginProperty(position, label, property);
        tagName.stringValue = EditorGUI.TagField(position, label, tagName.stringValue);
        EditorGUI.EndProperty();
    }
}