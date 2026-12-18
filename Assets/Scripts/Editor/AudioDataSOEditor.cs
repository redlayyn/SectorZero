using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AudioDataSO))]
public class AudioDataSOEditor : Editor
{
    private SerializedProperty idProp;
    private SerializedProperty contentTypeProp;
    private SerializedProperty dangerousListProp;
    private SerializedProperty friendlyListProp;
    private SerializedProperty neutralListProp;
    private SerializedProperty descriptionTextProp;

    private bool showList = false;
    private bool showText = false;

    private void OnEnable()
    {
        idProp = serializedObject.FindProperty("id");
        contentTypeProp = serializedObject.FindProperty("contentType");
        dangerousListProp = serializedObject.FindProperty("dangerousList");
        friendlyListProp = serializedObject.FindProperty("friendlyList");
        neutralListProp = serializedObject.FindProperty("neutralList");
        descriptionTextProp = serializedObject.FindProperty("descriptionText");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(idProp, new GUIContent("Unique ID"));
        EditorGUILayout.Space(8);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Показать лист"))
        {
            showList = true;
            showText = false;
        }
        if (GUILayout.Button("Показать текст"))
        {
            showList = false;
            showText = true;
        }
        if (GUILayout.Button("Скрыть всё"))
        {
            showList = false;
            showText = false;
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(8);

        if (showList)
        {
            EditorGUILayout.PropertyField(contentTypeProp, new GUIContent("Тип аудиоконтента"));
            EditorGUILayout.Space(4);

            AudioContentType currentType = (AudioContentType)contentTypeProp.enumValueIndex;

            switch (currentType)
            {
                case AudioContentType.Dangerous:
                    EditorGUILayout.PropertyField(dangerousListProp, new GUIContent("Опасный лист"), true);
                    break;
                case AudioContentType.Friendly:
                    EditorGUILayout.PropertyField(friendlyListProp, new GUIContent("Дружелюбный лист"), true);
                    break;
                case AudioContentType.Neutral:
                    EditorGUILayout.PropertyField(neutralListProp, new GUIContent("Нейтральный лист"), true);
                    break;
            }
        }

        if (showText)
        {
            EditorGUILayout.PropertyField(descriptionTextProp, new GUIContent("Текст для панели"));
        }

        serializedObject.ApplyModifiedProperties();
    }
}
