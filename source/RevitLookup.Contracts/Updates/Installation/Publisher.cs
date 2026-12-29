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

using System.Security.Cryptography.X509Certificates;

namespace RevitLookup.Contracts.Updates.Installation;

/// <summary>
///     Represents the publisher that a certificate names.
/// </summary>
/// <param name="Organization">The organization (<c>O</c>) of the subject, or <see langword="null" /> if the subject names none or several.</param>
/// <param name="CommonName">The common name (<c>CN</c>) of the subject, or <see langword="null" /> if the subject names none or several.</param>
/// <remarks>A renewed certificate names the same publisher.</remarks>
internal readonly record struct Publisher(string? Organization, string? CommonName)
{
    private const string OrganizationOid = "2.5.4.10";
    private const string CommonNameOid = "2.5.4.3";

    /// <summary>
    ///     Gets a value indicating whether the certificate names the organization and the common name.
    /// </summary>
    public bool IsComplete => Organization is not null && CommonName is not null;

    /// <summary>
    ///     Reads the publisher from the subject of a certificate.
    /// </summary>
    /// <param name="certificate">The certificate of a signature.</param>
    /// <returns>The publisher.</returns>
    public static Publisher FromCertificate(X509Certificate2 certificate)
    {
        var attributes = certificate.SubjectName
            .EnumerateRelativeDistinguishedNames()
            .Where(static name => !name.HasMultipleElements)
            .Select(static name => (Oid: name.GetSingleElementType().Value, Value: name.GetSingleElementValue()))
            .ToArray();

        return new Publisher(FindSingle(attributes, OrganizationOid), FindSingle(attributes, CommonNameOid));
    }

    private static string? FindSingle((string? Oid, string? Value)[] attributes, string oid)
    {
        var values = attributes
            .Where(attribute => attribute.Oid == oid)
            .Select(static attribute => attribute.Value)
            .ToArray();

        return values is [var value] ? value : null;
    }
}
