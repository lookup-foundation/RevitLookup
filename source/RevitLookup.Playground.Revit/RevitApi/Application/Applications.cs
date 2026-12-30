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

using System.Collections;
using System.Globalization;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.UI.Events;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;

namespace Autodesk.Revit.DB
{
    /// <summary>The identifier of an add-in.</summary>
    public class AddInId;
}

namespace Autodesk.Revit.ApplicationServices
{
    /// <summary>The running Revit without its user interface.</summary>
    public partial class Application : IDisposable
    {
        internal readonly SampleSession m_proxy;

        internal Application(SampleSession session)
        {
            m_proxy = session;
        }

        public string VersionName => $"Autodesk Revit {VersionNumber}";
        public string VersionNumber => m_proxy.RevitVersion.ToString(CultureInfo.InvariantCulture);
        public string VersionBuild => ApplicationValues.CreateBuild(m_proxy.RevitVersion);
        public string Username => "architect";
        public string SharedParametersFilename => "";
        public string RecordingJournalFilename => $@"C:\Users\architect\AppData\Local\Autodesk\Revit\{VersionName}\Journals\journal.0187.txt";
        public LanguageType Language => LanguageType.English_USA;
        public ProductType Product => ProductType.Revit;
        public Color BackgroundColor { get => new(m_proxy.BackgroundColor); set => m_proxy.BackgroundColor = $"#{value.Red:X2}{value.Green:X2}{value.Blue:X2}"; }
        public DocumentSet Documents => new([.. m_proxy.Documents.Select(static document => document.Object)]);
        public double ShortCurveTolerance => 0.00256026455729167;
        public double VertexTolerance => 0.0005233832795;
        public double AngleTolerance => 0.00174532925199433;
        public bool IsValidObject => true;
        public bool IsJournalPlaying() => false;
        public DefinitionFile? OpenSharedParameterFile() => null;
        public IDictionary<string, string> GetLibraryPaths() => ApplicationValues.GetLibraryPaths(m_proxy.RevitVersion);
        public void Dispose() { }
    }

    /// <summary>The running Revit during its start.</summary>
    public class ControlledApplication
    {
        internal readonly SampleSession m_proxy;

        internal ControlledApplication(SampleSession session)
        {
            m_proxy = session;
        }

        public string VersionNumber => m_proxy.RevitVersion.ToString(CultureInfo.InvariantCulture);
        public LanguageType Language => LanguageType.English_USA;
        public bool IsLateAddinLoading => false;
        public event EventHandler<DocumentChangedEventArgs> DocumentChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
    }
}

namespace Autodesk.Revit.DB
{
    /// <summary>The open documents.</summary>
    public class DocumentSet(Document[] documents) : APIObject, IEnumerable
    {
        internal readonly Document[] m_proxy = documents;
        public int Size => m_proxy.Length;
        public bool IsEmpty => Size == 0;
        public IEnumerator GetEnumerator() => m_proxy.GetEnumerator();
    }

    /// <summary>A file with shared parameters.</summary>
    public class DefinitionFile;
}

namespace Autodesk.Revit.UI
{
    /// <summary>The running Revit with its user interface.</summary>
    public partial class UIApplication : IDisposable
    {
        internal readonly SampleSession m_proxy;

        internal UIApplication(SampleSession session)
        {
            m_proxy = session;
        }

        public ApplicationServices.Application Application => m_proxy.Application;
        public UIDocument? ActiveUIDocument => m_proxy.ActiveDocument is { } document ? new UIDocument(document.Object, this) : null;
        public AddInId? ActiveAddInId => null;
        public IntPtr MainWindowHandle => SampleSession.MainWindowHandle;
        public Rectangle MainWindowExtents => new(0, 0, 1920, 1040);
        public bool IsValidObject => true;
        public bool CanPostCommand(RevitCommandId commandId) => true;
        public void PostCommand(RevitCommandId commandId) => m_proxy.PostCommand();
        public UIDocument OpenAndActivateDocument(string fileName) => throw new InvalidOperationException("The active document can't be changed during an external event.");
        public void Dispose() { }
    }

    /// <summary>The running Revit with its user interface during its start.</summary>
    public class UIControlledApplication
    {
        internal readonly SampleSession m_proxy;

        internal UIControlledApplication(SampleSession session)
        {
            m_proxy = session;
        }

        public ApplicationServices.ControlledApplication ControlledApplication => new(m_proxy);
        public IntPtr MainWindowHandle => SampleSession.MainWindowHandle;
        public bool IsLateAddinLoading => false;
        public bool IsViewerModeActive => false;
        public event EventHandler<SelectionChangedEventArgs> SelectionChanged { add => m_proxy.Handlers.Add(value); remove => m_proxy.Handlers.Remove(value); }
    }

    /// <summary>The active document in the user interface.</summary>
    public class UIDocument : IDisposable
    {
        internal readonly (Document Document, UIApplication Application) m_proxy;

        internal UIDocument(Document document, UIApplication application)
        {
            m_proxy = (document, application);
        }

        public UIDocument(Document? document) : this(document!, document!.m_proxy.Session.UiApplication)
        {
        }

        public Document Document => m_proxy.Document;
        public UIApplication Application => m_proxy.Application;
        public View ActiveView => Document.ActiveView;
        public Selection.Selection Selection => new(Document.m_proxy);
        public bool IsValidObject => Document.IsValidObject;
        public void ShowElements(Element element) { }
        public void ShowElements(ElementId elementId) { }
        public void ShowElements(ICollection<ElementId> elementIds) { }
        public void UpdateAllOpenViews() => Document.m_proxy.Session.DrawShapes(Document);
        public void Dispose() { }
    }

    /// <summary>The identifier of a command of Revit.</summary>
    public class RevitCommandId
    {
        internal readonly PostableCommand m_proxy;

        private RevitCommandId(PostableCommand command)
        {
            m_proxy = command;
        }

        public string Name => SampleCommands.GetIdentifier(m_proxy);
        public uint Id => 32_768 + (uint)m_proxy;
        public bool CanHaveBinding => true;
        public bool HasBinding => false;
        public static RevitCommandId LookupPostableCommandId(PostableCommand postableCommand) => new(postableCommand);
        public void Dispose() { }
    }
}

namespace Autodesk.Revit.DB
{
    /// <summary>A rectangle on the screen.</summary>
    public class Rectangle(int left, int top, int right, int bottom)
    {
        internal readonly (int Left, int Top, int Right, int Bottom) m_proxy = (left, top, right, bottom);
        public int Left => m_proxy.Left;
        public int Top => m_proxy.Top;
        public int Right => m_proxy.Right;
        public int Bottom => m_proxy.Bottom;
    }
}

namespace Autodesk.Revit.UI.Selection
{
    /// <summary>The kind of an object that a person picks.</summary>
    public enum ObjectType { Nothing, Element, PointOnElement, Edge, Face, LinkedElement, Subelement }

    /// <summary>The selected objects of a document.</summary>
    public class Selection : IDisposable
    {
        internal readonly SampleDocument m_proxy;

        internal Selection(SampleDocument document)
        {
            m_proxy = document;
        }

        public ICollection<ElementId> GetElementIds() => [.. GetReferences().Select(static reference => reference.ElementId).Distinct()];
        public IList<Reference> GetReferences() => m_proxy == m_proxy.Session.Selection.Document ? [.. m_proxy.Session.Selection.References] : [];
        public Reference PickObject(ObjectType objectType, string statusPrompt) => m_proxy.Session.PickObject(objectType) ?? throw new Exceptions.OperationCanceledException("The user aborted the pick operation.");
        public void SetElementIds(ICollection<ElementId> elementIds) => SetReferences([.. elementIds.Select(id => new Reference(m_proxy.FindElement(id.Value)!.Object))]);
        public void SetReferences(IList<Reference> references) => m_proxy.Session.Select(m_proxy, [.. references]);
        public void Dispose() { }
    }
}
