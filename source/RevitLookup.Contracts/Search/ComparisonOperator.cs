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

namespace RevitLookup.Contracts.Search;

/// <summary>
///     Determines how a condition compares the value of a parameter.
/// </summary>
internal enum ComparisonOperator
{
    /// <summary>
    ///     The values are equal.
    /// </summary>
    Equal,

    /// <summary>
    ///     The values are different.
    /// </summary>
    NotEqual,

    /// <summary>
    ///     The value of the parameter is less than the value of the condition.
    /// </summary>
    Less,

    /// <summary>
    ///     The value of the parameter is less than the value of the condition or equal to it.
    /// </summary>
    LessOrEqual,

    /// <summary>
    ///     The value of the parameter is greater than the value of the condition.
    /// </summary>
    Greater,

    /// <summary>
    ///     The value of the parameter is greater than the value of the condition or equal to it.
    /// </summary>
    GreaterOrEqual
}
