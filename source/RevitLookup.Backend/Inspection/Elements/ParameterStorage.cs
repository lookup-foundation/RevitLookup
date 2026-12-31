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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Determines the data that a parameter stores.
/// </summary>
internal enum ParameterStorage
{
    /// <summary>
    ///     The parameter stores no data.
    /// </summary>
    None,

    /// <summary>
    ///     The parameter stores a <see cref="string" />.
    /// </summary>
    Text,

    /// <summary>
    ///     The parameter stores a <see cref="double" />.
    /// </summary>
    Number,

    /// <summary>
    ///     The parameter stores an <see cref="int" />, which can be the number of an option.
    /// </summary>
    Integer,

    /// <summary>
    ///     The parameter stores the <see cref="int" /> 1 or 0 for Yes or No.
    /// </summary>
    YesNo,

    /// <summary>
    ///     The parameter stores the ID of an element.
    /// </summary>
    ElementId
}
