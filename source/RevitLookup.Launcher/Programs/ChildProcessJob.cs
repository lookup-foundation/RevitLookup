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

using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.JobObjects;

namespace RevitLookup.Launcher.Programs;

/// <summary>
///     Represents the <see href="https://learn.microsoft.com/windows/win32/procthread/job-objects">job object</see> that ends the program together with the launcher.
/// </summary>
/// <remarks>
///     Windows closes the only handle of the job when the launcher ends for any reason, and the job ends its process.
///     A process that the program starts is outside the job. The compiler of a script continues to run for the next script.
/// </remarks>
[SupportedOSPlatform("windows5.1.2600")]
internal sealed class ChildProcessJob : IDisposable
{
    private readonly SafeFileHandle _handle;

    private ChildProcessJob(SafeFileHandle handle)
    {
        _handle = handle;
    }

    /// <summary>
    ///     Creates a job with a started process.
    /// </summary>
    /// <param name="process">The process.</param>
    /// <returns>The job. If Windows rejects the process, the job is empty: a process that already ended can't join a job.</returns>
    public static unsafe ChildProcessJob Create(Process process)
    {
        var handle = PInvoke.CreateJobObject(lpJobAttributes: null, lpName: null);

        var information = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
        information.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT.JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE | JOB_OBJECT_LIMIT.JOB_OBJECT_LIMIT_SILENT_BREAKAWAY_OK;

        PInvoke.SetInformationJobObject((HANDLE)handle.DangerousGetHandle(), JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation, &information, (uint)sizeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
        PInvoke.AssignProcessToJobObject(handle, process.SafeHandle);

        return new ChildProcessJob(handle);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _handle.Dispose();
    }
}
