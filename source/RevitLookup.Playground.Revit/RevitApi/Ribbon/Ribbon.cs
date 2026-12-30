// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Bogus;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Session;

namespace Autodesk.Windows
{
    /// <summary>The user interface of Revit.</summary>
    public static class ComponentManager
    {
        public static RibbonControl Ribbon { get; } = new();
        public static IntPtr ApplicationWindow => SampleSession.MainWindowHandle;
    }

    /// <summary>The ribbon of the main window.</summary>
    public class RibbonControl
    {
        internal readonly ReadOnlyCollection<RibbonTab> m_proxy = SampleRibbon.CreateTabs();
        public IList<RibbonTab> Tabs => m_proxy;
        public RibbonTab ActiveTab => m_proxy[0];
    }

    /// <summary>A tab of the ribbon.</summary>
    public class RibbonTab
    {
        internal readonly (string Title, RibbonPanel[] Panels) m_proxy;

        internal RibbonTab(string title, RibbonPanel[] panels)
        {
            m_proxy = (title, panels);
        }

        public string Title => m_proxy.Title;
        public string Id => SampleRibbon.CreateIdentifier(Title);
        public string KeyTip => SampleRibbon.CreateKeyTip(Title);
        public string? Description => null;
        public bool IsVisible => true;
        public bool IsContextualTab => Title == "Modify";
        public IList<RibbonPanel> Panels => m_proxy.Panels;
    }

    /// <summary>A panel of a tab.</summary>
    public class RibbonPanel
    {
        internal readonly RibbonPanelSource m_proxy;

        internal RibbonPanel(RibbonPanelSource source)
        {
            m_proxy = source;
        }

        public string? UID => SampleRibbon.CreateIdentifier(m_proxy.Title).OrNull(SampleRandom.Create($"Ribbon/{m_proxy.Title}/{nameof(UID)}").Faker, 0.75f);
        public RibbonPanelSource Source => m_proxy;
        public RibbonResizeStyles ResizeStyle => SampleRibbon.GetResizeStyle(m_proxy.Title);
        public bool IsEnabled => true;
        public bool IsFloating => false;
    }

    /// <summary>The content of a panel.</summary>
    public class RibbonPanelSource
    {
        internal readonly (string Title, RibbonItem[] Items) m_proxy;

        internal RibbonPanelSource(string title, RibbonItem[] items)
        {
            m_proxy = (title, items);
        }

        public string Title => m_proxy.Title;
        public string AutomationName => m_proxy.Title;
        public string Id => SampleRibbon.CreateIdentifier(Title);
        public IList<RibbonItem> Items => m_proxy.Items;
    }

    /// <summary>A component of a panel.</summary>
    public abstract class RibbonItem
    {
        internal readonly (string Title, bool IsLarge) m_proxy;

        private protected RibbonItem(string title, bool isLarge)
        {
            m_proxy = (title, isLarge);
        }

        public string Text => m_proxy.Title;
        public string TextOverride => m_proxy.Title;
        public string Id => SampleRibbon.CreateIdentifier(Text);
        public string? Description => null;
        public string KeyTip => SampleRibbon.CreateKeyTip(Text);
        public RibbonItemSize Size => m_proxy.IsLarge ? RibbonItemSize.Large : RibbonItemSize.Standard;
        public bool ShowText => m_proxy.IsLarge;
        public bool IsVisible => true;
        public double Width => m_proxy.IsLarge ? 32 : 16;
        public double MaxHeight => double.PositiveInfinity;
        public double MinHeight => double.NaN;
        public ImageSource Image => new BitmapImage(new SampleImage(16, 16));
        public ImageSource LargeImage => new BitmapImage(new SampleImage(32, 32));
        public object ToolTip => new RibbonToolTip(this);
    }

    /// <summary>A button that starts a command.</summary>
    public class RibbonButton : RibbonItem
    {
        internal RibbonButton(string title, bool isLarge) : base(title, isLarge)
        {
        }
    }

    /// <summary>A row of buttons.</summary>
    public class RibbonRowPanel : RibbonItem
    {
        internal new readonly RibbonItem[] m_proxy;

        internal RibbonRowPanel(RibbonItem[] items) : base("", isLarge: false)
        {
            m_proxy = items;
        }

        public IList<RibbonItem> Items => m_proxy;
    }

    /// <summary>A line between two buttons.</summary>
    public class RibbonSeparator() : RibbonItem("", isLarge: false);

    /// <summary>The start of the next row of buttons.</summary>
    public class RibbonRowBreak() : RibbonItem("", isLarge: false);

    /// <summary>The start of the hidden part of a panel.</summary>
    public class RibbonPanelBreak() : RibbonItem("", isLarge: false);

    /// <summary>The text of a hint.</summary>
    public abstract class RibbonToolTipBase
    {
        internal readonly RibbonItem m_proxy;

        private protected RibbonToolTipBase(RibbonItem item)
        {
            m_proxy = item;
        }

        public string Title => m_proxy.Text;
        public object Content => $"Starts the command {m_proxy.Text}.";
    }

    /// <summary>The hint of a button.</summary>
    public class RibbonToolTip : RibbonToolTipBase
    {
        internal RibbonToolTip(RibbonItem item) : base(item)
        {
        }

        public string Command => m_proxy.Id;
        public string? Shortcut => SampleRibbon.FindShortcut(m_proxy.Text);
        public bool IsProgressive => false;
    }

    /// <summary>The size of a button.</summary>
    public enum RibbonItemSize { Standard, Large }

    /// <summary>The parts of a panel that ignore the width of the window.</summary>
    public enum RibbonResizeStyles
    {
        None = 0,
        NeverResizeItemWidth = 2,
        NeverHideText = 4,
        NeverChangeImageSize = 8,
        NeverCollapsePanel = 16,
        NeverTrimTitle = 32,
        NeverCollapseItem = 64
    }
}

namespace Autodesk.Revit.UI
{
    /// <summary>A panel that an add-in created.</summary>
    public class RibbonPanel
    {
        internal readonly string m_proxy;

        internal RibbonPanel(string name)
        {
            m_proxy = name;
        }

        public string Name => m_proxy;
    }

    /// <summary>A button that an add-in created.</summary>
    public class RibbonItem
    {
        internal readonly string m_proxy;

        internal RibbonItem(string text)
        {
            m_proxy = text;
        }

        public string ItemText => m_proxy;
    }
}

namespace UIFrameworkServices
{
    /// <summary>The keyboard shortcuts of the commands.</summary>
    public static class KeyboardShortcutService
    {
        public static string? getShortcutRep(string commandId) => SampleCommands.FindShortcut(commandId);
    }
}

namespace System.Windows.Media
{
    /// <summary>An image of the user interface.</summary>
    public abstract class ImageSource;

    /// <summary>A color with transparency.</summary>
    public struct Color
    {
        public byte A { get; set; }
        public byte R { get; set; }
        public byte G { get; set; }
        public byte B { get; set; }
        public static Color FromArgb(byte a, byte r, byte g, byte b) => new() { A = a, R = r, G = g, B = b };
        public override string ToString() => $"#{A:X2}{R:X2}{G:X2}{B:X2}";
    }

    /// <summary>A fill of the user interface.</summary>
    public abstract class Brush
    {
        public double Opacity { get; set; } = 1;
        public bool IsFrozen { get; private set; }
        public void Freeze() => IsFrozen = true;
        public bool CheckAccess() => true;
    }

    /// <summary>A fill with one color.</summary>
    public sealed class SolidColorBrush(Color color) : Brush
    {
        public Color Color { get; set; } = color;
        public override string ToString() => $"{Color}";
    }

    /// <summary>A fill with a transition between two colors.</summary>
    public sealed class LinearGradientBrush(Color startColor, Color endColor, double angle) : Brush
    {
        public Color StartColor => startColor;
        public Color EndColor => endColor;
        public double Angle => angle;
    }
}

namespace System.Windows.Media.Imaging
{
    /// <summary>An image that consists of pixels.</summary>
    public abstract class BitmapSource : ImageSource
    {
        internal readonly SampleImage m_proxy;

        private protected BitmapSource(SampleImage image)
        {
            m_proxy = image;
        }

        public int PixelWidth => m_proxy.Width;
        public int PixelHeight => m_proxy.Height;
        public double DpiX => 96;
    }

    /// <summary>An image from a file.</summary>
    public sealed class BitmapImage : BitmapSource
    {
        internal BitmapImage(SampleImage image) : base(image)
        {
        }

        public Uri? UriSource => null;
    }
}
