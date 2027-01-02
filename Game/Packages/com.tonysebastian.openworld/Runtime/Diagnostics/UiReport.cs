using System.Collections.Generic;
using System.Globalization;
using System.Text;
using OpenWorld.Core;
using OpenWorld.Rules.Diagnostics;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpenWorld.Diagnostics
{
    /// <summary>
    /// Writes down what is on the screen: every UI document with its panel, its scale and its style sheets, then every named panel
    /// and every text that is drawn, with where it lies and how large it is, and the names of the panels that are hidden. A report
    /// of a broken screen read beside one of a good screen shows what differs. It only reads; it changes nothing.
    /// </summary>
    public static partial class UiReport
    {
        const string Area = "ui";
        const int MostLines = 400; // a screen has far fewer; a fault that draws thousands of things must not fill the disk

        [AutoStaticsCleanup]
        static readonly List<string> Hidden = new List<string>();

        [AutoStaticsCleanup]
        static readonly List<StyleSheet> Sheets = new List<StyleSheet>();

        [AutoStaticsCleanup]
        static readonly StringBuilder Line = new StringBuilder();

        [AutoStaticsCleanup]
        static int _lines;

        /// <summary>The whole report. <paramref name="why"/> says what asked for it: the start, the menu, a new window size, F8.</summary>
        public static void Write(string why)
        {
            UIDocument[] documents = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include);
            GameLog.Say(
                Area,
                "report (" + why + "): screen " + Screen.width + "x" + Screen.height + ", " + documents.Length + " documents"
            );
            foreach (UIDocument document in documents)
            {
                Document(document);
            }
        }

        static void Document(UIDocument document)
        {
            VisualElement root = document.rootVisualElement;
            GameLog.Say(
                Area,
                "document '"
                    + document.name
                    + "' "
                    + (document.isActiveAndEnabled ? "on" : "OFF")
                    + ", order "
                    + document.sortingOrder
                    + ", layout "
                    + (document.visualTreeAsset ? document.visualTreeAsset.name : "NONE")
                    + ", "
                    + Panel(document.panelSettings)
                    + (
                        root == null
                            ? ", NO ROOT"
                            : ", root " + Box(root.worldBound) + ", pixels per point " + LogLine.Number(PixelsPerPoint(root))
                    )
            );
            if (root == null)
            {
                return;
            }

            Hidden.Clear();
            Sheets.Clear();
            _lines = 0;
            Element(root, 0);
            if (_lines >= MostLines)
            {
                GameLog.Say(Area, "  ... more than " + MostLines + " things drawn; the rest left out");
            }

            GameLog.Say(Area, "  hidden: " + (Hidden.Count == 0 ? "nothing" : string.Join(", ", Hidden)));
            GameLog.Say(Area, "  style sheets: " + (Sheets.Count == 0 ? "NONE" : SheetNames()));
        }

        static string Panel(PanelSettings panel)
        {
            if (!panel)
            {
                return "NO PANEL SETTINGS";
            }

            return "panel '"
                + panel.name
                + "' "
                + panel.scaleMode
                + " for "
                + panel.referenceResolution.x
                + "x"
                + panel.referenceResolution.y
                + " "
                + panel.screenMatchMode
                + " match "
                + LogLine.Number(panel.match)
                + " scale "
                + LogLine.Number(panel.scale)
                + ", theme "
                + (panel.themeStyleSheet ? panel.themeStyleSheet.name : "NONE")
                + (panel.targetTexture ? ", drawn into a texture" : "");
        }

        static float PixelsPerPoint(VisualElement root) => root.panel != null ? root.panel.scaledPixelsPerPoint : 0f;

        // One element and what is inside it. A hidden one is named once and not entered: nothing inside it is drawn.
        static void Element(VisualElement element, int depth)
        {
            Remember(element.styleSheets);
            if (!Drawn(element))
            {
                if (!string.IsNullOrEmpty(element.name))
                {
                    Hidden.Add(element.name);
                }

                return;
            }
            string text = element is TextElement words ? words.text : null;
            bool worthALine = !string.IsNullOrEmpty(element.name) || !string.IsNullOrEmpty(text);
            if (worthALine && _lines < MostLines)
            {
                Describe(element, text, depth);
            }

            for (int i = 0; i < element.childCount; i++)
            {
                Element(element[i], depth + 1);
            }
        }

        static bool Drawn(VisualElement element)
        {
            IResolvedStyle style = element.resolvedStyle;
            return style.display != DisplayStyle.None && style.visibility == Visibility.Visible && style.opacity > 0.01f;
        }

        static void Describe(VisualElement element, string text, int depth)
        {
            _lines++;
            Line.Clear();
            Line.Append(' ', 2 + 2 * depth).Append(element.GetType().Name);
            if (!string.IsNullOrEmpty(element.name))
            {
                Line.Append('#').Append(element.name);
            }

            foreach (string name in element.GetClasses())
            {
                Line.Append('.').Append(name);
            }

            Line.Append(' ').Append(Box(element.worldBound));
            if (text != null)
            {
                Line.Append(" size ")
                    .Append(LogLine.Number(element.resolvedStyle.fontSize))
                    .Append(" \"")
                    .Append(LogLine.Short(text))
                    .Append('"');
            }

            if (element.worldBound.width <= 0f || element.worldBound.height <= 0f)
            {
                Line.Append(" (no area)");
            }

            GameLog.Say(Area, Line.ToString());
        }

        static void Remember(VisualElementStyleSheetSet sheets)
        {
            for (int i = 0; i < sheets.count; i++)
            {
                if (!Sheets.Contains(sheets[i]))
                {
                    Sheets.Add(sheets[i]);
                }
            }
        }

        static string SheetNames()
        {
            Line.Clear();
            foreach (StyleSheet sheet in Sheets)
            {
                if (Line.Length > 0)
                {
                    Line.Append(", ");
                }

                if (!sheet)
                {
                    Line.Append("MISSING");
                    continue;
                }
                Line.Append(sheet.name)
                    .Append(
                        sheet.importedWithErrors ? " WITH ERRORS"
                        : sheet.importedWithWarnings ? " with warnings"
                        : " ok"
                    )
                    .Append(" #")
                    .Append(sheet.contentHash);
            }

            return Line.ToString();
        }

        // Left, top, then width x height, in the panel's own units (the 1920x1080 the screens are designed for).
        static string Box(Rect box) =>
            "["
            + box.x.ToString("0", CultureInfo.InvariantCulture)
            + ","
            + box.y.ToString("0", CultureInfo.InvariantCulture)
            + " "
            + box.width.ToString("0", CultureInfo.InvariantCulture)
            + "x"
            + box.height.ToString("0", CultureInfo.InvariantCulture)
            + "]";
    }
}
