using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.Editor.UI
{
    /// <summary>Editor side of the game's UI Toolkit screens: the shared Panel Settings asset and putting a screen into a scene.</summary>
    public static class UiAssets
    {
        const string Folder = "Assets/_Project/UI", PanelPath = Folder + "/PanelSettings.asset", ThemePath = Folder + "/IdukkiTheme.tss";

        /// <summary>The one Panel Settings every screen shares (so focus and draw order are shared too). Created on first use and kept in the repository.</summary>
        public static PanelSettings Panel()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (!panel) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, PanelPath); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; panel.match = 0.5f; panel.sortingOrder = 10;
            EditorUtility.SetDirty(panel); AssetDatabase.SaveAssetIfDirty(panel);
            if (!panel.themeStyleSheet) throw new System.InvalidOperationException("UI theme missing: " + ThemePath);
            return panel;
        }

        /// <summary>Adds a GameObject showing a UXML screen with the shared panel, and the controller script that drives it. A higher sorting order draws on top.</summary>
        public static T AddScreen<T>(string objectName, string uxmlPath, int sortingOrder) where T : MonoBehaviour
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
            if (!tree) throw new System.InvalidOperationException("UI layout missing: " + uxmlPath);
            var go = new GameObject(objectName); var doc = go.AddComponent<UIDocument>(); doc.sortingOrder = sortingOrder;
            // Through SerializedObject: values set on the properties do not always reach the saved scene.
            var so = new SerializedObject(doc); so.FindProperty("m_PanelSettings").objectReferenceValue = Panel(); so.FindProperty("sourceAsset").objectReferenceValue = tree; so.ApplyModifiedPropertiesWithoutUndo();
            return go.AddComponent<T>();
        }
    }
}
