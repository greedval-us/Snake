using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace SnakeWords.Editor
{
    public static class PortraitPreview
    {
        [MenuItem("Tools/Snake Words/Portrait Preview")]
        public static void Show()
        {
            SetResolution(540, 960, "Snake Words Portrait");
        }

        public static void SetResolution(int width, int height, string title)
        {
            // Unity keeps Game View size presets in internal editor types.
            Assembly assembly = typeof(UnityEditor.Editor).Assembly;
            Type sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            object sizes = sizesType.BaseType.GetProperty("instance").GetValue(null, null);
            object group = sizesType.GetProperty("currentGroup").GetValue(sizes, null);
            var labels = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
            int index = Array.FindIndex(labels, text => text.StartsWith(title, StringComparison.Ordinal));
            if (index < 0)
            {
                Type sizeType = assembly.GetType("UnityEditor.GameViewSize");
                Type kindType = assembly.GetType("UnityEditor.GameViewSizeType");
                object kind = Enum.Parse(kindType, "FixedResolution");
                object size = Activator.CreateInstance(sizeType, new object[] { kind, width, height, title });
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
                index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
            }
            Type viewType = assembly.GetType("UnityEditor.GameView");
            EditorWindow window = EditorWindow.GetWindow(viewType);
            viewType.GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(window, index, null);
            window.Show();
            window.Repaint();
        }
    }
}
