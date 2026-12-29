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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.RevitApi;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Represents a running Revit and the objects that its API starts from.
/// </summary>
internal sealed class SampleSession
{
    private const string SessionType = "RevitLookup.Inspection.EntryPoints.RunningRevit";
    private const int MainWindowHandle = 1_312_466;
    private const string FileName = "Snowdon Towers Sample Architectural.rvt";

    private readonly List<SampleDocument> _documents = [];
    private readonly ModelSize _modelSize;
    private int _documentCount;

    /// <summary>
    ///     Initializes a new instance of the <see cref="SampleSession" /> class.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <param name="modelSize">The size of the document.</param>
    /// <param name="catalog">The Revit API of the version.</param>
    public SampleSession(int revitVersion, ModelSize modelSize, ApiCatalog catalog)
    {
        RevitVersion = revitVersion;
        _modelSize = modelSize;

        Application = new SampleObject("Autodesk.Revit.ApplicationServices.Application", "Application") { Key = "Application", Values = GetApplicationValue };
        UiApplication = new SampleObject("Autodesk.Revit.UI.UIApplication", "UIApplication") { Key = "UIApplication", Values = GetUiApplicationValue };
        UiControlledApplication = new SampleObject("Autodesk.Revit.UI.UIControlledApplication", "UIControlledApplication") { Key = "UIControlledApplication", Values = GetControlledApplicationValue };
        ComponentManager = new SampleObject("Autodesk.Windows.ComponentManager", "ComponentManager") { Key = "Ribbon", Alias = "ComponentManager", Values = GetComponentManagerValue };
        Ribbon = SampleRibbon.Create();
        Commands = SampleCommands.Create(catalog);
        PerformanceAdviser = new SampleObject("Autodesk.Revit.DB.PerformanceAdviser", "PerformanceAdviser") { Key = "PerformanceAdviser", Alias = "PerformanceAdviser", Values = GetPerformanceAdviserValue };
        PerformanceRules = SamplePerformanceRules.Create();
        Updaters = SampleRegistries.CreateUpdaters();
        Schemas = SampleRegistries.CreateSchemas(() => Document);
        ExternalServices = SampleRegistries.CreateExternalServices();
        Identifiers = new SampleIdentifiers(catalog);
        Root = CreateRoot();

        OpenDocument();
    }

    /// <summary>
    ///     Gets the year in the name of the version.
    /// </summary>
    public int RevitVersion { get; }

    /// <summary>
    ///     Gets the object with the starting points of the API.
    /// </summary>
    public SampleObject Root { get; }

    /// <summary>
    ///     Gets the application without its user interface.
    /// </summary>
    public SampleObject Application { get; }

    /// <summary>
    ///     Gets the application with its user interface.
    /// </summary>
    public SampleObject UiApplication { get; }

    /// <summary>
    ///     Gets the application that Revit passes to an add-in at the start.
    /// </summary>
    public SampleObject UiControlledApplication { get; }

    /// <summary>
    ///     Gets the object that contains the ribbon.
    /// </summary>
    public SampleObject ComponentManager { get; }

    /// <summary>
    ///     Gets the active document, or <see langword="null" /> if no document is open.
    /// </summary>
    public SampleDocument? Document { get; private set; }

    /// <summary>
    ///     Gets the new project that is open together with the document, or <see langword="null" /> if it isn't open.
    /// </summary>
    public SampleDocument? NewProject { get; private set; }

    /// <summary>
    ///     Gets the open documents in the order of their opening.
    /// </summary>
    public IReadOnlyList<SampleDocument> Documents => _documents;

    /// <summary>
    ///     Gets or sets the units of the documents.
    /// </summary>
    public ProjectUnits Units
    {
        get;
        set
        {
            field = value;
            _documents.ForEach(document => document.Units = value);
        }
    } = ProjectUnits.Metric;

    /// <summary>
    ///     Gets the tabs of the ribbon.
    /// </summary>
    public IReadOnlyList<SampleObject> Ribbon { get; }

    /// <summary>
    ///     Gets the commands of Revit.
    /// </summary>
    public IReadOnlyList<SampleObject> Commands { get; }

    /// <summary>
    ///     Gets the object that checks the model for slow parts.
    /// </summary>
    public SampleObject PerformanceAdviser { get; }

    /// <summary>
    ///     Gets the rules of the performance adviser.
    /// </summary>
    public IReadOnlyList<SampleObject> PerformanceRules { get; }

    /// <summary>
    ///     Gets the registered updaters.
    /// </summary>
    public IReadOnlyList<SampleObject> Updaters { get; }

    /// <summary>
    ///     Gets the schemas of Extensible Storage.
    /// </summary>
    public IReadOnlyList<SampleObject> Schemas { get; }

    /// <summary>
    ///     Gets the external services.
    /// </summary>
    public IReadOnlyList<SampleObject> ExternalServices { get; }

    /// <summary>
    ///     Gets the identifiers of the Revit API.
    /// </summary>
    public SampleIdentifiers Identifiers { get; }

    /// <summary>
    ///     Gets the objects that open by their key without a document.
    /// </summary>
    public IEnumerable<SampleObject> Roots => [Root, Application, UiApplication, UiControlledApplication, ComponentManager, .. Ribbon.SelectMany(SampleRibbon.GetComponents), .. Commands, PerformanceAdviser, .. PerformanceRules, .. Updaters, .. Schemas, .. ExternalServices];

    /// <summary>
    ///     Opens the document.
    /// </summary>
    public void OpenDocument()
    {
        Document = Open(_modelSize is ModelSize.Empty ? "Project1" : FileName, _modelSize);
    }

    /// <summary>
    ///     Closes the document.
    /// </summary>
    public void CloseDocument()
    {
        Close(Document);
        Document = null;
    }

    /// <summary>
    ///     Opens a new project with two levels. The active document remains the same.
    /// </summary>
    /// <remarks>Revit gives each project without a file the next number.</remarks>
    public void OpenNewProject()
    {
        NewProject = Open(_modelSize is ModelSize.Empty ? "Project2" : "Project1", ModelSize.Empty);
    }

    /// <summary>
    ///     Closes the new project.
    /// </summary>
    public void CloseNewProject()
    {
        Close(NewProject);
        NewProject = null;
    }

    /// <summary>
    ///     Finds an open document or a document that it links.
    /// </summary>
    /// <param name="id">The identifier of the document.</param>
    /// <returns>The document, or <see langword="null" /> if no open document has the identifier.</returns>
    public SampleDocument? FindDocument(string id)
    {
        return _documents.Select(document => document.FindDocument(id)).FirstOrDefault(static document => document is not null);
    }

    private SampleDocument Open(string name, ModelSize modelSize)
    {
        var document = new SampleDocument($"d:{++_documentCount}", name, modelSize, Application) { Units = Units };
        _documents.Add(document);

        return document;
    }

    private void Close(SampleDocument? document)
    {
        if (document is not null)
        {
            document.IsClosed = true;
            _documents.Remove(document);
        }
    }

    /// <summary>
    ///     Returns the active document as a value.
    /// </summary>
    /// <returns>The document, or the absent object.</returns>
    private SampleValue? GetDocument()
    {
        return Document is { } document ? document : NullObject;
    }

    private SampleObject CreateRoot()
    {
        return new SampleObject(SessionType, $"Autodesk Revit {RevitVersion}")
        {
            Key = "Revit",
            Definition = new ApiType
            {
                Name = SessionType,
                Members =
                [
                    CreateProperty("Application", "Autodesk.Revit.ApplicationServices.Application"),
                    CreateProperty("UIApplication", "Autodesk.Revit.UI.UIApplication"),
                    CreateProperty("UIControlledApplication", "Autodesk.Revit.UI.UIControlledApplication"),
                    CreateProperty("ActiveDocument", "Autodesk.Revit.DB.Document"),
                    CreateProperty("Ribbon", "Autodesk.Windows.RibbonTabCollection"),
                    CreateProperty("Commands", "System.Collections.Generic.IReadOnlyList`1[Autodesk.Revit.UI.RevitCommandId]"),
                    CreateProperty("PerformanceAdviser", "Autodesk.Revit.DB.PerformanceAdviser"),
                    CreateProperty("Updaters", "System.Collections.Generic.IList`1[Autodesk.Revit.DB.UpdaterInfo]"),
                    CreateProperty("Schemas", "System.Collections.Generic.IList`1[Autodesk.Revit.DB.ExtensibleStorage.Schema]"),
                    CreateProperty("ExternalServices", "System.Collections.Generic.IList`1[Autodesk.Revit.DB.ExternalService.ExternalService]")
                ]
            },
            Values = memberName => memberName switch
            {
                "Application" => Application,
                "UIApplication" => UiApplication,
                "UIControlledApplication" => UiControlledApplication,
                "ActiveDocument" => GetDocument(),
                "Ribbon" => Collection(Ribbon) with { Unit = "tabs" },
                "Commands" => Collection(Commands),
                "PerformanceAdviser" => PerformanceAdviser,
                "Updaters" => Collection(Updaters),
                "Schemas" => Collection(Schemas),
                "ExternalServices" => Collection(ExternalServices),
                _ => null
            }
        };

        static ApiMember CreateProperty(string name, string returnType)
        {
            return new ApiMember { Kind = MemberKind.Property, Name = name, ReturnType = returnType };
        }
    }

    private SampleValue? GetApplicationValue(string memberName)
    {
        return memberName switch
        {
            "VersionName" => $"Autodesk Revit {RevitVersion}",
            "VersionNumber" => $"{RevitVersion}",
            "Language" => Enumeration("English_USA"),
            "Product" => Enumeration("Revit"),
            "Username" => "architect",
            "IsValidObject" => true,
            "Documents" => Collection([.._documents]),
            "ShortCurveTolerance" => 0.00256026455729167,
            "VertexTolerance" => 0.0005233832795,
            "AngleTolerance" => 0.00174532925199433,
            "BackgroundColor" => Color("#FFFFFF"),
            "AllUsersAddinsLocation" => File($@"C:\ProgramData\Autodesk\Revit\Addins\{RevitVersion}"),
            "CurrentUserAddinsLocation" => File($@"C:\Users\architect\AppData\Roaming\Autodesk\Revit\Addins\{RevitVersion}"),
            "DefaultProjectTemplate" => File($@"C:\ProgramData\Autodesk\RVT {RevitVersion}\Templates\English\Default-Multi-discipline.rte"),
            "RecordingJournalFilename" => File($@"C:\Users\architect\AppData\Local\Autodesk\Revit\Autodesk Revit {RevitVersion}\Journals\journal.0187.txt"),
            "CurrentUsersDataFolderPath" => File($@"C:\Users\architect\AppData\Roaming\Autodesk\Revit\Autodesk Revit {RevitVersion}"),
            "FamilyTemplatePath" => File($@"C:\ProgramData\Autodesk\RVT {RevitVersion}\Family Templates\English"),
            "SharedParametersFilename" => "",
            _ => ApplicationValues.Find(RevitVersion, memberName)
        };
    }

    private SampleValue? GetUiApplicationValue(string memberName)
    {
        return memberName switch
        {
            "Application" => Application,
            "ActiveUIDocument" => Document is null ? NullObject : new SampleObject("Autodesk.Revit.UI.UIDocument", "UIDocument") { Values = GetUiDocumentValue },
            "ActiveAddInId" => NullObject,
            "MainWindowHandle" => MainWindowHandle,
            "IsValidObject" => true,
            _ => ApplicationValues.FindUserInterfaceValue(memberName)
        };
    }

    private SampleValue? GetUiDocumentValue(string memberName)
    {
        return memberName switch
        {
            "Document" => GetDocument(),
            "Application" => UiApplication,
            "ActiveView" or "ActiveGraphicalView" => Document?.ActiveView is { } view ? view : NullObject,
            "GetOpenUIViews" => Collection([.. Document?.GetElements("Views").Take(3).Select(static view => new SampleObject("Autodesk.Revit.UI.UIView", view.Name)) ?? []]),
            "Selection" => new SampleObject("Autodesk.Revit.UI.Selection.Selection", "Selection"),
            "IsValidObject" => true,
            _ => null
        };
    }

    private SampleValue? GetControlledApplicationValue(string memberName)
    {
        return memberName switch
        {
            "MainWindowHandle" => MainWindowHandle,
            "IsLateAddinLoading" or "IsViewerModeActive" => false,
            "getUIApplication" or "m_uiapplication" => UiApplication,
            _ => ApplicationValues.FindUserInterfaceValue(memberName)
        };
    }

    private SampleValue? GetComponentManagerValue(string memberName)
    {
        return memberName switch
        {
            "Ribbon" => new SampleObject("Autodesk.Windows.RibbonControl", "RibbonControl") { Values = GetRibbonValue },
            "ApplicationWindow" => MainWindowHandle,
            _ => null
        };
    }

    private SampleValue? GetRibbonValue(string memberName)
    {
        return memberName switch
        {
            "Tabs" => Collection(Ribbon) with { Unit = "tabs" },
            "ActiveTab" => Ribbon[0],
            "IsVisible" or "IsEnabled" => true,
            _ => SampleRibbon.FindControlValue(memberName)
        };
    }

    private SampleValue? GetPerformanceAdviserValue(string memberName)
    {
        return memberName switch
        {
            "GetNumberOfRules" => PerformanceRules.Count,
            "GetAllRuleIds" => Collection(PerformanceRules),
            _ => null
        };
    }
}
