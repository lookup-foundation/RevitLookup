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

namespace Autodesk.Revit.Exceptions;

/// <summary>The base class of the exceptions of Revit.</summary>
public class ApplicationException(string message) : Exception(message);

/// <summary>An argument is not valid.</summary>
public class ArgumentException(string message) : ApplicationException(message);

/// <summary>The state of an object doesn't allow the call.</summary>
public class InvalidOperationException(string message) : ApplicationException(message);

/// <summary>A read of a deleted object.</summary>
public class InvalidObjectException() : InvalidOperationException("The referenced object is not valid, possibly because it has been deleted from the database, or its creation was undone.");

/// <summary>A change of the model without an open transaction.</summary>
public class ModificationOutsideTransactionException(string message) : InvalidOperationException(message);

/// <summary>Revit or one of its applications failed.</summary>
public class InternalException(string message) : ApplicationException(message);

/// <summary>A person canceled an operation.</summary>
public class OperationCanceledException(string message) : ApplicationException(message);
