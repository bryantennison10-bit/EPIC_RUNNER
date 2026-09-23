using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Watermelon
{
    [InitializeOnLoad]
    public static class EditorCustomHierarchy
    {
        public static Dictionary<int, Texture> hierarchyTextures;

        private static EditorData editorData;

        private static int dataLoadAttempt = 0;

        // Reflection-based access to obsolete hierarchyWindowItemOnGUI event in Unity 6
        private static readonly FieldInfo s_HierarchyWindowItemOnGUIField =
            typeof(EditorApplication).GetField("hierarchyWindowItemOnGUI",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        static EditorCustomHierarchy()
        {
            LoadEditorData();
        }

        private static void LoadEditorData()
        {
            if (editorData != null)
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += LoadEditorData;

                return;
            }

            editorData = EditorUtils.GetAsset<EditorData>();

            if (editorData != null)
            {
                hierarchyTextures = new Dictionary<int, Texture>();

                EditorData.HierarchyItem[] hierarchyIcons = editorData.HierarchyIcons;
                foreach (EditorData.HierarchyItem hierarchyIcon in hierarchyIcons)
                {
                    int hash = hierarchyIcon.Name.GetHashCode();
                    if (!hierarchyTextures.ContainsKey(hash))
                    {
                        hierarchyTextures.Add(hash, hierarchyIcon.Texture);
                    }
                }

                // Use reflection to subscribe to the event to avoid CS0619 compile error in Unity 6
                SubscribeToHierarchyWindowItemOnGUI(true);
                
                PrefabStage.prefabStageClosing += OnPrefabStageClosing;
            }
            else
            {
                dataLoadAttempt++;

                if (dataLoadAttempt <= 10)
                {
                    EditorApplication.delayCall += LoadEditorData;
                }
            }
        }

        private static void SubscribeToHierarchyWindowItemOnGUI(bool subscribe)
        {
            if (s_HierarchyWindowItemOnGUIField == null) return;

            try
            {
                var highlightMethod = typeof(EditorCustomHierarchy).GetMethod(
                    "HighlightItems", BindingFlags.Static | BindingFlags.NonPublic);
                if (highlightMethod == null) return;

                var currentDelegate = s_HierarchyWindowItemOnGUIField.GetValue(null) as Delegate;
                var newDelegate = Delegate.CreateDelegate(s_HierarchyWindowItemOnGUIField.FieldType, highlightMethod);

                // Remove first (to avoid double subscription)
                currentDelegate = Delegate.Remove(currentDelegate, newDelegate);
                if (subscribe)
                {
                    currentDelegate = Delegate.Combine(currentDelegate, newDelegate);
                }

                s_HierarchyWindowItemOnGUIField.SetValue(null, currentDelegate);
            }
            catch (Exception)
            {
                // Hierarchy icons not supported on this Unity version
            }
        }

        private static void OnPrefabStageClosing(PrefabStage stage)
        {
            Hierarchy.ClearHierarchies();
        }

        private static void HighlightItems(int instanceID, Rect selectionRect)
        {
            if (!CoreEditor.UseHierarchyIcons)
            {
                Hierarchy.ClearHierarchies();

                return;
            }

            Hierarchy hierarchy = Hierarchy.GetLastHierarchy();
            hierarchy.DrawElementGUI(instanceID, selectionRect);
        }

        public static Texture GetTexture(UnityEngine.Object hierarchyObject)
        {
            int instanceID = hierarchyObject.name.GetHashCode();

            if (hierarchyTextures.ContainsKey(instanceID))
            {
                return hierarchyTextures[instanceID];
            }

            return AssetPreview.GetMiniThumbnail(hierarchyObject);
        }
    }
}
