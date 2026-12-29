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

using RevitLookup.Backend.Inspection.Objects;

namespace RevitLookup.Backend.Editing;

/// <summary>
///     Represents a new value of a parameter or a property before its transaction.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="Owner">The object with the member.</param>
/// <param name="Name">The name of the member.</param>
/// <param name="Write">The function that assigns the value.</param>
internal sealed record MemberAssignment<TDocument>(InspectedSource<TDocument> Owner, string Name, Action Write) where TDocument : class;
