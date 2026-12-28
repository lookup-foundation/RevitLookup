using System.Buffers;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Threading;

namespace Installer.Msi.CustomActions.Installation;

/// <summary>
///     Provides extension methods for <see cref="Process" /> to read the executable of a process.
/// </summary>
internal static class ProcessExtensions
{
    /// <summary>
    ///     The longest <see href="https://learn.microsoft.com/windows/win32/fileio/maximum-file-path-limitation">extended-length path</see> of Windows.
    /// </summary>
    private const int MaximumPathLength = 32767;

    /// <summary>
    ///     Defines extensions for <see cref="Process" />.
    /// </summary>
    /// <param name="process">The process to inspect.</param>
    extension(Process process)
    {
        /// <summary>
        ///     Gets the full path to the executable of the process.
        /// </summary>
        /// <returns>The full path, or <see langword="null" /> if the process ended or if it belongs to another account that denies the access.</returns>
        /// <exception cref="Win32Exception">Windows cannot read the path.</exception>
        /// <remarks>
        ///     The method requests less access than <see cref="Process.MainModule" />. A process of the same user with administrator rights grants it.
        ///     LocalSystem has access to the processes of all accounts.
        /// </remarks>
        public string? GetExecutablePath()
        {
            using var processHandle = PInvoke.OpenProcess_SafeHandle(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)process.Id);
            if (processHandle.IsInvalid)
            {
                var error = (WIN32_ERROR)Marshal.GetLastWin32Error();

                return error is WIN32_ERROR.ERROR_INVALID_PARAMETER or WIN32_ERROR.ERROR_ACCESS_DENIED ? null : throw new Win32Exception((int)error);
            }

            var buffer = ArrayPool<char>.Shared.Rent(MaximumPathLength);
            try
            {
                var length = (uint)buffer.Length;
                if (!PInvoke.QueryFullProcessImageName(processHandle, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buffer.AsSpan(), ref length))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }

                return new string(buffer, 0, (int)length);
            }
            finally
            {
                ArrayPool<char>.Shared.Return(buffer);
            }
        }
    }
}
