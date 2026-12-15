using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Micosmo.SensorToolkit;

namespace Micosmo.SensorToolkit.Editors {

    [CustomPropertyDrawer(typeof(NavMeshMaskAttribute))]
    public class NavMeshMaskDrawer : PropertyDrawer {
        public override void OnGUI(Rect position, SerializedProperty serializedProperty, GUIContent label) {

            using (new GUILayout.HorizontalScope()) {

                position = EditorGUI.PrefixLabel(position, label);

                EditorGUI.BeginChangeCheck();

                // NavMesh.GetAreaNames() only became public API in Unity 6; on 2022.3 the
                // editor-side GameObjectUtility.GetNavMeshAreaNames() returns the same list.
#if UNITY_6000_0_OR_NEWER
                string[] areaNames = UnityEngine.AI.NavMesh.GetAreaNames();
#else
                string[] areaNames = GameObjectUtility.GetNavMeshAreaNames();
#endif
                string[] completeAreaNames = new string[areaNames.Length];

                foreach (string name in areaNames) {
                    completeAreaNames[UnityEngine.AI.NavMesh.GetAreaFromName(name)] = name;
                }

                int mask = serializedProperty.intValue;

                mask = EditorGUI.MaskField(position, mask, completeAreaNames);
                if (EditorGUI.EndChangeCheck()) {
                    serializedProperty.intValue = mask;
                }
            }
        }
    }

}