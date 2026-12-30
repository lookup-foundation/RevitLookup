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

using Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Controls;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Provides extension methods for the views of <see cref="InspectorStep" /> to show bars in place of the content.
/// </summary>
internal static class PendingContentExtensions
{
    /// <summary>
    ///     The key of the resource with the time between a <see cref="Skeleton" /> and its bar.
    /// </summary>
    private const string DelayKey = "SkeletonDelay";

    /// <summary>
    ///     Defines extensions for <see cref="Control" />.
    /// </summary>
    /// <param name="view">The view of a step.</param>
    extension(Control view)
    {
        /// <summary>
        ///     Shows the bars while the content of a step is unknown.
        /// </summary>
        /// <param name="step">The step, or <see langword="null" />.</param>
        /// <param name="bars">The control with the bars.</param>
        /// <remarks>The bars appear at once if the previous content was visible during their delay.</remarks>
        public void ShowBars(InspectorStep? step, Control bars)
        {
            // A bar reads its delay when it becomes visible
            if (step is { IsDelayed: true })
            {
                view.Resources[DelayKey] = TimeSpan.Zero;
            }
            else
            {
                view.Resources.Remove(DelayKey);
            }

            bars.IsVisible = step is { IsPending: true };
        }
    }
}
