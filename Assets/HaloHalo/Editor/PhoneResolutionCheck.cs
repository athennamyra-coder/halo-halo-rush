using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace HaloHaloRush.EditorTools
{
    /// <summary>
    /// Menu: Halo-Halo Rush > Phone > Game View Size. Switches the Game view to a fixed resolution so the
    /// phone banner, phone and Now Playing pill can be checked at 720p, 1080p and QHD.
    /// Unity has no public API for this, so it uses the Game view's internal size list.
    /// </summary>
    public static class PhoneResolutionCheck
    {
        [MenuItem("Halo-Halo Rush/Phone/Game View Size/1280 x 720", priority = 60)]
        static void Size720() => SetGameViewSize(1280, 720);

        [MenuItem("Halo-Halo Rush/Phone/Game View Size/1920 x 1080", priority = 61)]
        static void Size1080() => SetGameViewSize(1920, 1080);

        [MenuItem("Halo-Halo Rush/Phone/Game View Size/2560 x 1440", priority = 62)]
        static void Size1440() => SetGameViewSize(2560, 1440);

        /// <summary>Selects (adding it if needed) a fixed Game view resolution. Returns false if Unity's internals changed.</summary>
        public static bool SetGameViewSize(int width, int height)
        {
            try
            {
                var assembly = typeof(Editor).Assembly;
                var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
                var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var sizes = singleton.GetProperty("instance").GetValue(null);
                var groupType = sizesType.GetProperty("currentGroupType").GetValue(sizes);
                var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { groupType });
                var groupClass = group.GetType();
                int count = (int)groupClass.GetMethod("GetTotalCount").Invoke(group, null);
                var getSize = groupClass.GetMethod("GetGameViewSize");
                int index = -1;
                for (int i = 0; i < count; i++)
                {
                    var size = getSize.Invoke(group, new object[] { i });
                    var sizeClass = size.GetType();
                    bool fixedSize = sizeClass.GetProperty("sizeType").GetValue(size).ToString() == "FixedResolution";
                    if (fixedSize && (int)sizeClass.GetProperty("width").GetValue(size) == width && (int)sizeClass.GetProperty("height").GetValue(size) == height)
                    {
                        index = i;
                        break;
                    }
                }
                if (index < 0)
                {
                    var sizeType = assembly.GetType("UnityEditor.GameViewSize");
                    var kind = Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
                    var created = Activator.CreateInstance(sizeType, kind, width, height, width + "x" + height + " (Phone test)");
                    groupClass.GetMethod("AddCustomSize").Invoke(group, new[] { created });
                    index = count;
                }
                var gameViewType = assembly.GetType("UnityEditor.GameView");
                var window = EditorWindow.GetWindow(gameViewType, false, null, false);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var select = gameViewType.GetMethod("SizeSelectionCallback", flags);
                if (select != null) select.Invoke(window, new object[] { index, null });
                else gameViewType.GetProperty("selectedSizeIndex", flags).SetValue(window, index);
                window.Repaint();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Phone] Could not change the Game view size: " + e.Message);
                return false;
            }
        }
    }
}
