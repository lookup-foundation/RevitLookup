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

using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;

namespace Autodesk.Revit.DB;

/// <summary>The checks of a document.</summary>
public static class DocumentValidation
{
    public static bool CanDeleteElement(Document document, ElementId elementId) => document.m_proxy.FindElement(elementId.Value) is { CanBeDeleted: true };
}

/// <summary>The joints of the geometry.</summary>
public static class JoinGeometryUtils
{
    public static ICollection<ElementId> GetJoinedElements(Document document, Element element) => element.m_proxy.Wait(() => ElementValues.FindJoinedElements(element.m_proxy).Select(static joinedElement => joinedElement.ObjectId).ToList());
}

/// <summary>The work of several people in one model.</summary>
public static class WorksharingUtils
{
    public static CheckoutStatus GetCheckoutStatus(Document document, ElementId elementId) => CheckoutStatus.NotOwned;
}
