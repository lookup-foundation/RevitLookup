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

using System.IO;
using Autodesk.Revit.ApplicationServices;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Sessions;

/// <summary>
///     Contains extension members for <see cref="ControlledApplication" />.
/// </summary>
internal static class ControlledApplicationExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="ControlledApplication" />.
    /// </summary>
    /// <param name="application">The application of this Revit.</param>
    extension(ControlledApplication application)
    {
        /// <summary>
        ///     Finds the files that contain the settings of the application.
        /// </summary>
        /// <returns>The paths.</returns>
        /// <remarks>Only the Revit thread calls the method.</remarks>
        public RevitConfiguration FindConfiguration()
        {
            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

            return new RevitConfiguration
            {
                Path = Path.Combine(application.CurrentUsersDataFolderPath, "Revit.ini"),
                DefaultPath = Path.Combine(programData, "Autodesk", $"RVT {application.VersionNumber}", "UserDataCache", "Revit.ini"),
                JournalPath = application.RecordingJournalFilename
            };
        }
    }
}
