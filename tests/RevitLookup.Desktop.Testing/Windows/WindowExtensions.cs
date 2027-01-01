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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.Workspace;
using RevitLookup.Desktop.Windows;
using RevitLookup.Testing.Timing;
using TreeDataGrid.Controls.A.Primitives;

namespace RevitLookup.Desktop.Testing.Windows;

internal static class WindowExtensions
{
    extension(Control control)
    {
        public IEnumerable<TControl> FindVisible<TControl>() where TControl : Control
        {
            return control.GetVisualDescendants().OfType<TControl>().Where(descendant => descendant.IsEffectivelyVisible);
        }
    }

    extension(TextBlock textBlock)
    {
        public string? VisibleText => textBlock.Inlines is { Count: > 0 } parts ? parts.Text : textBlock.Text;
    }

    extension(LookupWindow window)
    {
        public LookupWindowViewModel ViewModel => (LookupWindowViewModel)window.DataContext!;

        public SectionLayout Layout => window.FindVisible<SectionLayout>().Single();

        public InspectorViewModel Inspector => ((WorkspaceViewModel)window.ViewModel.GetSection(window.ViewModel.Section)).Inspector;

        public Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
        {
            return Polling.WaitUntilAsync(() =>
            {
                ConnectedDesktop.RunJobs();

                return condition();
            }, cancellationToken);
        }

        public Rect GetBounds(Control control)
        {
            return new Rect(control.TranslatePoint(new Point(0, 0), window)!.Value, control.Bounds.Size);
        }

        public IEnumerable<TreeDataGridRow> FindTreeRows()
        {
            return window.FindVisible<TreeDataGridRow>().Where(static row => row.GetVisualParent() is TreeDataGridRowsPresenter rows && rows.Clip?.Bounds.Intersects(row.Bounds) != false);
        }

        public IEnumerable<TreeDataGridRow> FindStickyTreeRows()
        {
            return window.FindVisible<TreeDataGridRow>().Where(static row => row.GetVisualParent() is not TreeDataGridRowsPresenter).OrderBy(row => window.GetBounds(row).Y);
        }

        public void Open(Section section)
        {
            window.ViewModel.Section = section;
            ConnectedDesktop.RunJobs();
        }

        public void Resize(double width, double height)
        {
            window.Width = width;
            window.Height = height;
            ConnectedDesktop.RunJobs();
        }

        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.KeyPressQwerty(key, modifiers);
            window.KeyReleaseQwerty(key, modifiers);
            ConnectedDesktop.RunJobs();
        }

        public void Drag(Point start, Vector distance)
        {
            window.MouseMove(start);
            window.MouseDown(start, MouseButton.Left);
            window.MouseMove(start + distance, RawInputModifiers.LeftMouseButton);
            window.MouseUp(start + distance, MouseButton.Left);
            ConnectedDesktop.RunJobs();
        }

        public DataGridColumnHeader FindHeader(string text)
        {
            return window.FindVisible<DataGridColumnHeader>().Single(header => header.Content as string == text);
        }

        public void ClickHeader(string text, int count = 1)
        {
            for (var click = 0; click < count; click++)
            {
                window.Drag(window.GetBounds(window.FindHeader(text)).Center, default);
            }
        }

        public WindowDecorationsElementRole GetRole(Control control)
        {
            var target = (Visual)window.InputHitTest(window.GetBounds(control).Center)!;

            return target.GetSelfAndVisualAncestors().OfType<Control>().Select(WindowDecorationProperties.GetElementRole).FirstOrDefault(role => role is not WindowDecorationsElementRole.None);
        }
    }
}
