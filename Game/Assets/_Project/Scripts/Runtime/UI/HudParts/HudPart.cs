using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>Small helps for the parts of the HUD: an element is there or not, a bar is so full, a text changes only when it does.</summary>
    static class HudPart
    {
        public static void There(this VisualElement element, bool there)
        {
            element.style.display = there ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public static void Fill(this VisualElement bar, float share)
        {
            bar.style.width = Length.Percent(share * 100f);
        }

        public static void Write(this Label label, string text)
        {
            if (label.text != text)
            {
                label.text = text;
            }
        }

        /// <summary>A line that is there only while it says something.</summary>
        public static void Tell(this Label label, string text)
        {
            if (label.text == text)
            {
                return;
            }

            label.text = text;
            label.There(text.Length > 0);
        }

        public static VisualElement Dot(string look)
        {
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList(look);
            return dot;
        }
    }
}
