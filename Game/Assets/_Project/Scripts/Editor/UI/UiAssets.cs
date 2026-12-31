using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.Editor.UI
{
    /// <summary>Editor side of the game's UI Toolkit screens: the shared Panel Settings asset and putting a screen into a scene.</summary>
    public static class UiAssets
    {
        const string Folder = "Assets/_Project/UI";
        const string PanelPath = Folder + "/PanelSettings.asset";
        const string ThemePath = Folder + "/IdukkiTheme.tss";

        /// <summary>The one Panel Settings every screen shares (so focus and draw order are shared too). Created on first use and kept in the
        /// repository.</summary>
        public static PanelSettings Panel()
        {
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (!panel)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 0.5f;
            panel.sortingOrder = 10;
            Shaping(panel);
            EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssetIfDirty(panel);
            if (!panel.themeStyleSheet)
            {
                throw new System.InvalidOperationException("UI theme missing: " + ThemePath);
            }

            return panel;
        }

        // The setting lives in the user's own settings, which are not in the repository: a fresh machine must be told each time the Editor opens.
        [InitializeOnLoadMethod]
        static void SwitchOnShaping()
        {
            System.Reflection.PropertyInfo on = Settings?.GetProperty("enableAdvancedText", Any);
            if (on != null && !(bool)on.GetValue(null))
            {
                on.SetValue(null, true);
            }
        }

        const System.Reflection.BindingFlags Any =
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
        static System.Type Settings => Named("UnityEditor.UIElements.UIToolkitProjectSettings");

        static System.Type Named(string name)
        {
            foreach (System.Reflection.Assembly a in UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies())
            {
                if (a.GetType(name) is { } t)
                {
                    return t;
                }
            }

            return null;
        }

        /// <summary>
        /// Malayalam letters join and stack, which only Unity's advanced text generator does, and that needs its language data on the Panel Settings. The
        /// Editor puts it there when "Advanced Text" is on in
        /// Project Settings > UI Toolkit; there is no public way to switch that from code, so it is done by name, and said out loud if a new Unity has renamed
        /// it.
        /// </summary>
        static void Shaping(PanelSettings panel)
        {
            SwitchOnShaping();
            System.Type wiring = Named("UnityEditor.UIElements.EditorDelegateRegistration");
            System.Reflection.MethodInfo assign = wiring?.GetMethod("SetICUDataAsset", Any);
            if (assign != null && assign.GetParameters().Length == 1)
            {
                assign.Invoke(null, new object[] { panel });
            }

            var so = new SerializedObject(panel);
            if (so.FindProperty("m_ICUDataAsset")?.objectReferenceValue == null)
            {
                Debug.LogWarning(
                    "IDUKKI_UI Malayalam letters will not be joined: the text engine's language data is not on the Panel Settings"
                );
            }
        }

        /// <summary>Adds a GameObject showing a UXML screen with the shared panel, and the controller script that drives it. A higher sorting order draws on
        /// top.</summary>
        public static T AddScreen<T>(string objectName, string uxmlPath, int sortingOrder)
            where T : MonoBehaviour
        {
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(uxmlPath);
            if (!tree)
            {
                throw new System.InvalidOperationException("UI layout missing: " + uxmlPath);
            }

            var go = new GameObject(objectName);
            var doc = go.AddComponent<UIDocument>();
            doc.sortingOrder = sortingOrder;
            // Through SerializedObject: values set on the properties do not always reach the saved scene.
            var so = new SerializedObject(doc);
            so.FindProperty("m_PanelSettings").objectReferenceValue = Panel();
            so.FindProperty("sourceAsset").objectReferenceValue = tree;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go.AddComponent<T>();
        }
    }
}
