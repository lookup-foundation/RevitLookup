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

namespace RevitLookup.Descriptors.Actions;

/// <summary>
///     Represents a builder that registers the commands of types and creates an <see cref="ActionMap{TContext}" />.
/// </summary>
/// <typeparam name="TContext">The type of the context, for example a document.</typeparam>
internal sealed class ActionMapBuilder<TContext> where TContext : class
{
    private readonly List<DescriptorAction<TContext>> _actions = [];

    /// <summary>
    ///     Registers a command of the objects of a type.
    /// </summary>
    /// <typeparam name="T">The type whose objects have the command: a class, a structure, or an interface.</typeparam>
    /// <param name="action">The command.</param>
    /// <returns>The <see cref="ActionMapBuilder{TContext}" /> for chaining.</returns>
    /// <exception cref="ArgumentException">The builder already contains a command of the type with the same identifier.</exception>
    public ActionMapBuilder<TContext> Add<T>(DescriptorAction<T, TContext> action) where T : notnull
    {
        if (_actions.Exists(other => other.DescribedType == action.DescribedType && other.Id == action.Id))
        {
            throw new ArgumentException($"The set already contains the command '{action.Id}' of the type '{action.DescribedType}'. To replace a command of another set, combine both sets.", nameof(action));
        }

        _actions.Add(action);
        return this;
    }

    /// <summary>
    ///     Creates the set of the registered commands.
    /// </summary>
    /// <returns>An immutable <see cref="ActionMap{TContext}" /> with the commands in the order of their registration.</returns>
    public ActionMap<TContext> Build()
    {
        return new ActionMap<TContext>(_actions);
    }
}
