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
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Security.WinTrust;

namespace RevitLookup.Updates.Signatures;

/// <summary>
///     Verifies the Authenticode signature of an installer against the signature of an installed program.
/// </summary>
/// <param name="installedPath">The path of the installed program.</param>
/// <param name="isProduction"><see langword="true" /> for a release, which has a signature; otherwise, <see langword="false" />.</param>
/// <param name="logger">The logger of the rejected signatures.</param>
/// <remarks>
///     <para>A file passes if Windows trusts its signature and the chain to a trusted root, and if both signatures name the same organization and the same common name.</para>
///     <para>The verification checks the revocation of every certificate of the chain except the root. If the revocation servers are unreachable, the Authenticode policy of Windows decides.</para>
///     <para>A development build has no signature. It accepts every installer, and the log contains a warning.</para>
/// </remarks>
public sealed partial class AuthenticodeSignature(string installedPath, bool isProduction, ILogger logger) : ISignatureVerifier
{
    private static readonly HWND NoWindow = new(-1);
    private static readonly Guid GenericVerifyV2Action = new("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

    /// <inheritdoc />
    /// <remarks>Only Windows verifies a signature. The method returns <see langword="false" /> on other operating systems.</remarks>
    public bool IsSignedByPublisher(string path)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
        {
            return false;
        }

        Publisher expectedPublisher;

        try
        {
            expectedPublisher = ReadPublisher(installedPath);
        }
        catch (Win32Exception exception) when (!isProduction)
        {
            LogSignatureSkipped(exception);

            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or CryptographicException)
        {
            LogSignatureRejected(Path.GetFileName(installedPath), exception);

            return false;
        }

        try
        {
            var publisher = ReadPublisher(path);
            if (expectedPublisher.IsComplete && publisher == expectedPublisher)
            {
                return true;
            }

            LogOtherPublisher(Path.GetFileName(path), publisher, expectedPublisher);
        }
        catch (Exception exception) when (exception is Win32Exception or CryptographicException)
        {
            LogSignatureRejected(Path.GetFileName(path), exception);
        }

        return false;
    }

    [SupportedOSPlatform("windows5.1.2600")]
    private static unsafe Publisher ReadPublisher(string path)
    {
        var action = GenericVerifyV2Action;
        fixed (char* filePath = path)
        {
            var file = new WINTRUST_FILE_INFO
            {
                cbStruct = (uint)sizeof(WINTRUST_FILE_INFO),
                pcwszFilePath = new PCWSTR(filePath)
            };

            var trust = new WINTRUST_DATA
            {
                cbStruct = (uint)sizeof(WINTRUST_DATA),
                dwUIChoice = WINTRUST_DATA_UICHOICE.WTD_UI_NONE,
                fdwRevocationChecks = WINTRUST_DATA_REVOCATION_CHECKS.WTD_REVOKE_WHOLECHAIN,
                dwProvFlags = WINTRUST_DATA_PROVIDER_FLAGS.WTD_REVOCATION_CHECK_CHAIN_EXCLUDE_ROOT,
                dwUnionChoice = WINTRUST_DATA_UNION_CHOICE.WTD_CHOICE_FILE,
                dwStateAction = WINTRUST_DATA_STATE_ACTION.WTD_STATEACTION_VERIFY,
                Anonymous = new WINTRUST_DATA._Anonymous_e__Union { pFile = &file }
            };

            try
            {
                var result = PInvoke.WinVerifyTrust(NoWindow, &action, &trust);
                if (result != 0)
                {
                    throw new Win32Exception(result);
                }

                using var certificate = ReadSignerCertificate(trust.hWVTStateData);

                return Publisher.FromCertificate(certificate);
            }
            finally
            {
                trust.dwStateAction = WINTRUST_DATA_STATE_ACTION.WTD_STATEACTION_CLOSE;
                PInvoke.WinVerifyTrust(NoWindow, &action, &trust);
            }
        }
    }

    [SupportedOSPlatform("windows5.1.2600")]
    private static unsafe X509Certificate2 ReadSignerCertificate(HANDLE stateData)
    {
        var provider = PInvoke.WTHelperProvDataFromStateData(stateData);
        if (provider is null || provider->csSigners == 0 || provider->pasSigners is null)
        {
            throw new CryptographicException("Windows returned no signer of the file.");
        }

        var signer = provider->pasSigners;
        if (signer->csCertChain == 0 || signer->pasCertChain is null || signer->pasCertChain->pCert is null)
        {
            throw new CryptographicException("The signature contains no certificate of a signer.");
        }

        var certificate = signer->pasCertChain->pCert;

        return X509CertificateLoader.LoadCertificate(new ReadOnlySpan<byte>(certificate->pbCertEncoded, checked((int)certificate->cbCertEncoded)));
    }

    [LoggerMessage(LogLevel.Warning, "Signature of the installed build could not be read; the update skips the comparison of the publishers")]
    private partial void LogSignatureSkipped(Exception exception);

    [LoggerMessage(LogLevel.Warning, "Signature of {FileName} could not be verified; the installer is rejected")]
    private partial void LogSignatureRejected(string fileName, Exception exception);

    [LoggerMessage(LogLevel.Warning, "Publisher {Publisher} of {FileName} differs from the publisher {ExpectedPublisher} of the installed RevitLookup; the installer is rejected")]
    private partial void LogOtherPublisher(string fileName, Publisher publisher, Publisher expectedPublisher);
}
