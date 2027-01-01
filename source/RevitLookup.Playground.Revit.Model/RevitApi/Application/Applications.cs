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

using System.Globalization;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Registries;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace Autodesk.Revit.ApplicationServices
{
    /// <summary>The running Revit without its user interface.</summary>
    public partial class Application
    {
        internal readonly SampleSession m_proxy;

        internal Application(SampleSession session)
        {
            m_proxy = session;
        }

        public string VersionName => $"Autodesk Revit {VersionNumber}";
        public string VersionNumber => m_proxy.RevitVersion.ToString(CultureInfo.InvariantCulture);
        public double ShortCurveTolerance => GeometryConverter.ShortCurveTolerance;
        public double VertexTolerance => GeometryConverter.VertexTolerance;
    }
}

namespace Autodesk.Revit.UI
{
    /// <summary>The running Revit with its user interface.</summary>
    public partial class UIApplication
    {
        internal readonly SampleSession m_proxy;

        internal UIApplication(SampleSession session)
        {
            m_proxy = session;
        }

        public ApplicationServices.Application Application => m_proxy.Application;
        public UIDocument? ActiveUIDocument => m_proxy.ActiveDocument is { } document ? new UIDocument(document.Object) : null;
    }

    /// <summary>The running Revit with its user interface during its start.</summary>
    public class UIControlledApplication
    {
        internal UIControlledApplication()
        {
        }

        public bool IsLateAddinLoading => false;
    }

    /// <summary>The active document in the user interface.</summary>
    public class UIDocument
    {
        internal readonly Document m_proxy;

        internal UIDocument(Document document)
        {
            m_proxy = document;
        }

        public Document Document => m_proxy;
    }

    /// <summary>The identifier of a command of Revit.</summary>
    public class RevitCommandId
    {
        internal readonly PostableCommand m_proxy;

        internal RevitCommandId(PostableCommand command)
        {
            m_proxy = command;
        }

        public string Name => SampleCommands.GetIdentifier(m_proxy);
    }
}
