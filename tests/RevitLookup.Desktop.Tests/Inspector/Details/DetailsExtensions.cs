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
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

/// <summary>
///     Contains extension members for <see cref="LookupWindow" /> to read the pane at the right of the members.
/// </summary>
internal static class DetailsExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="LookupWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(LookupWindow window)
    {
        /// <summary>
        ///     Gets the pane.
        /// </summary>
        public DetailsView Details => window.FindVisible<DetailsView>().Single();

        /// <summary>
        ///     Gets the visible texts of the pane from top to bottom.
        /// </summary>
        public IReadOnlyList<string> DetailsTexts => window.Details.FindVisible<TextBlock>().Select(text => DetailsConverters.RemoveLineBreaks(text.VisibleText ?? string.Empty)).ToArray();

        /// <summary>
        ///     Gets the visible values of the pane with their names.
        /// </summary>
        public IReadOnlyDictionary<string, string> DetailsValues => window.Details.FindVisible<KeyValueItem>()
            .Where(static item => !item.IsLoading)
            .ToDictionary(static item => item.Key!, static item => DetailsConverters.RemoveLineBreaks(item.Value!));

        /// <summary>
        ///     Selects a member of the open object and waits until the pane describes it.
        /// </summary>
        /// <param name="name">The name in the list.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task ShowMemberAsync(string name, CancellationToken cancellationToken)
        {
            window.GetMember(name).Find();

            return window.WaitForDetailsAsync(cancellationToken);
        }

        /// <summary>
        ///     Waits until Revit returns the data of the pane.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitForDetailsAsync(CancellationToken cancellationToken)
        {
            var inspector = window.Inspector;

            return window.WaitAsync(() => inspector.Details is { Content: { } content, ReadCommand.IsRunning: false } details
                && details.Source == (inspector.CurrentStep!.SelectedRow is MemberRow or ItemRow or ComparedMemberRow ? inspector.CurrentStep.SelectedRow : (object)inspector.CurrentStep)
                && content.Picture is not PendingPicture
                && content.Values.Concat(content.Conversions).All(namedValue => namedValue.Text is not null)
                && (details.Source is not MemberRow { HasCutText: true, Member.Value: TextValue value } || content.Picture is TextPicture picture && picture.Text.Length == value.FullLength), cancellationToken);
        }
    }
}
