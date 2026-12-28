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

using System.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Defines a contract that represents the search of a tree.
/// </summary>
internal interface ITreeSearch : INotifyPropertyChanged
{
    /// <summary>
    ///     Gets or sets the text of the search. An empty text shows the whole tree.
    /// </summary>
    string SearchText { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the search covers the header.
    /// </summary>
    bool IsSearchOpen { get; set; }

    /// <summary>
    ///     Gets the text of the empty search, which names what the search finds.
    /// </summary>
    string SearchPrompt { get; }

    /// <summary>
    ///     Gets the command that opens the only match.
    /// </summary>
    IRelayCommand OpenMatchCommand { get; }
}
