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
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

internal sealed record DetailsFrame(string Step, string Title, Type? Picture, string Texts)
{
    public static DetailsFrame Create(LookupWindow window)
    {
        var details = window.Inspector.Details;
        var texts = window.Details.FindVisible<TextBlock>().Where(static text => text.DataContext is NamedValue or MemberRow);

        return new DetailsFrame(
            window.Inspector.CurrentStep?.Target.Name ?? string.Empty,
            details.Content?.Title ?? string.Empty,
            details.Picture?.GetType(),
            string.Join("; ", texts.Select(text => text.Text)));
    }
}
