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

using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Contains extension members for <see cref="Exception" />.
/// </summary>
internal static class ExceptionExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="Exception" />.
    /// </summary>
    /// <param name="exception">The exception.</param>
    extension(Exception exception)
    {
        /// <summary>
        ///     Converts the exception to the one of the contract.
        /// </summary>
        /// <returns>The full name of the class with the message.</returns>
        public MemberExceptionInfo ToMemberExceptionInfo()
        {
            return new MemberExceptionInfo
            {
                Type = exception.GetType().ToString(),
                Message = exception.Message
            };
        }
    }
}
