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

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using RevitLookup.Contracts.Updates.Installation;

namespace RevitLookup.Contracts.Tests.Updates.Installation;

internal sealed class PublisherTests
{
    [Test]
    [Arguments("CN=Lookup Foundation, O=Lookup Foundation, L=Warszawa, C=PL", "CN=Lookup Foundation, O=Lookup Foundation, L=Berlin, C=DE, SERIALNUMBER=2026", true)]
    [Arguments("CN=Lookup Foundation, O=Lookup Foundation", "CN=Lookup Foundation, O=Other", false)]
    [Arguments("CN=Lookup Foundation, O=Lookup Foundation", "CN=Other, O=Lookup Foundation", false)]
    public async Task FromCertificate_TwoCertificates_AreEqualByOrganizationAndCommonName(string installedSubject, string downloadedSubject, bool isSamePublisher)
    {
        // Arrange
        using var installedCertificate = CreateCertificate(installedSubject);
        using var downloadedCertificate = CreateCertificate(downloadedSubject);

        // Act
        var isEqual = Publisher.FromCertificate(installedCertificate) == Publisher.FromCertificate(downloadedCertificate);

        // Assert
        await Assert.That(isEqual).IsEqualTo(isSamePublisher);
    }

    [Test]
    [Arguments("CN=Lookup Foundation")]
    [Arguments("CN=Lookup Foundation, O=Lookup Foundation, O=Other")]
    public async Task FromCertificate_SubjectWithoutOneOrganization_IsIncomplete(string subject)
    {
        // Arrange
        using var certificate = CreateCertificate(subject);

        // Assert
        await Assert.That(Publisher.FromCertificate(certificate).IsComplete).IsFalse();
    }

    private static X509Certificate2 CreateCertificate(string subject)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256);
        var now = DateTimeOffset.UtcNow;

        return request.CreateSelfSigned(now, now.AddDays(1));
    }
}
