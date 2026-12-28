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

namespace Build.Tests;

/// <summary>
///     Provides the isolation of the tested pipelines from the workflow that runs the tests.
/// </summary>
internal static class WorkflowEnvironment
{
    /// <summary>
    ///     Removes the token and the summary file of the workflow from the environment of the test process.
    /// </summary>
    /// <remarks>Parallel pipelines cannot append to the summary file at once.</remarks>
    [Before(TestSession)]
    public static void RemoveWorkflowVariables()
    {
        Environment.SetEnvironmentVariable("GITHUB_TOKEN", null);
        Environment.SetEnvironmentVariable("GITHUB_STEP_SUMMARY", null);
    }
}
