using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.ApplicationInstallationAndServicing;
using Windows.Win32.UI.WindowsAndMessaging;

namespace Installer.Msi.CustomActions.Session;

/// <summary>
///     Represents the Windows Installer session that runs a custom action.
/// </summary>
/// <param name="handle">The handle of the session that Windows Installer passes to the custom action.</param>
internal sealed class InstallerSession(MSIHANDLE handle)
{
    private const string MessageTemplate = "[1]";

    /// <summary>
    ///     Gets the value of the specified property.
    /// </summary>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value of the property, or an empty string if the property is not set.</returns>
    /// <exception cref="InvalidOperationException">Windows Installer cannot read the property.</exception>
    /// <remarks>A deferred custom action can read only the <c>CustomActionData</c> property.</remarks>
    public unsafe string GetProperty(string name)
    {
        uint length = 0;
        var empty = stackalloc char[1];
        fixed (char* propertyName = name)
        {
            PInvoke.MsiGetProperty(handle, propertyName, empty, &length);

            var buffer = new char[length + 1];
            length = (uint)buffer.Length;
            fixed (char* value = buffer)
            {
                var result = (WIN32_ERROR)PInvoke.MsiGetProperty(handle, propertyName, value, &length);
                if (result != WIN32_ERROR.ERROR_SUCCESS)
                {
                    throw new InvalidOperationException($"Cannot read the property '{name}' of the installation. Windows Installer returned {result}.");
                }
            }

            return new string(buffer, 0, (int)length);
        }
    }

    /// <summary>
    ///     Writes a diagnostic message to the installation log.
    /// </summary>
    /// <param name="message">The message to write.</param>
    public void Log(string message)
    {
        ProcessMessage(INSTALLMESSAGE.INSTALLMESSAGE_INFO, message);
    }

    /// <summary>
    ///     Reports the error that stops the installation.
    /// </summary>
    /// <param name="message">The message for the person who installs RevitLookup.</param>
    /// <remarks>Windows Installer shows the message in a dialog and writes it to the installation log. A quiet installation shows no dialog.</remarks>
    public void ReportError(string message)
    {
        const MESSAGEBOX_STYLE style = MESSAGEBOX_STYLE.MB_OK | MESSAGEBOX_STYLE.MB_ICONERROR;
        const INSTALLMESSAGE type = (INSTALLMESSAGE)((uint)INSTALLMESSAGE.INSTALLMESSAGE_ERROR | (uint)style);
        ProcessMessage(type, message);
    }

    /// <summary>
    ///     Sends a message to Windows Installer in the first field of a record.
    /// </summary>
    /// <remarks>Windows Installer formats only the template of the record. A path with brackets in the message is not a reference to a property.</remarks>
    private unsafe void ProcessMessage(INSTALLMESSAGE type, string message)
    {
        var record = PInvoke.MsiCreateRecord(1);
        try
        {
            fixed (char* template = MessageTemplate)
            fixed (char* text = message)
            {
                PInvoke.MsiRecordSetString(record, 0, template);
                PInvoke.MsiRecordSetString(record, 1, text);
            }

            PInvoke.MsiProcessMessage(handle, type, record);
        }
        finally
        {
            PInvoke.MsiCloseHandle(record);
        }
    }
}
