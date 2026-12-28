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
///     Represents a command of the objects of a type.
/// </summary>
/// <typeparam name="TContext">The type of the context, for example a document.</typeparam>
/// <remarks><see cref="DescriptorAction{T,TContext}" /> is the base class of a command.</remarks>
internal abstract class DescriptorAction<TContext> where TContext : class
{
    /// <summary>
    ///     Gets the identifier of the command, which is unique for the type, for example <c>delete</c>.
    /// </summary>
    public abstract string Id { get; }

    /// <summary>
    ///     Gets the text of the command in a menu.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    ///     Gets the keys of the command, for example <c>F6</c>, or <see langword="null" /> if it has none.
    /// </summary>
    public virtual string? Shortcut => null;

    /// <summary>
    ///     Gets a value indicating whether the command changes the model.
    /// </summary>
    public virtual bool ChangesModel => false;

    /// <summary>
    ///     Gets the type whose objects have the command.
    /// </summary>
    public abstract Type DescribedType { get; }

    /// <summary>
    ///     Checks whether the command is available for an object at the time of the call.
    /// </summary>
    /// <param name="value">The object. Its type is <see cref="DescribedType" /> or a derived type.</param>
    /// <param name="context">The context of the object, or <see langword="null" /> if no document is open.</param>
    /// <returns><see langword="true" /> if <see cref="Execute(object,TContext)" /> can run; otherwise, <see langword="false" />.</returns>
    /// <remarks>The condition reads the model. Call the method for the object that a person selects, not for each row of a tree.</remarks>
    public abstract bool CanExecute(object value, TContext? context);

    /// <summary>
    ///     Runs the command.
    /// </summary>
    /// <param name="value">The object. Its type is <see cref="DescribedType" /> or a derived type.</param>
    /// <param name="context">The context of the object, or <see langword="null" /> if no document is open.</param>
    /// <returns>The objects that the command found, or an empty list.</returns>
    /// <remarks>The caller checks <see cref="CanExecute(object,TContext)" /> before the run.</remarks>
    public abstract IReadOnlyList<object> Execute(object value, TContext? context);
}

/// <summary>
///     Represents the base class of a command.
/// </summary>
/// <typeparam name="T">The type whose objects have the command. The objects of derived types have it too.</typeparam>
/// <typeparam name="TContext">The type of the context, for example a document.</typeparam>
internal abstract class DescriptorAction<T, TContext> : DescriptorAction<TContext> where T : notnull where TContext : class
{
    /// <inheritdoc />
    public sealed override Type DescribedType => typeof(T);

    /// <inheritdoc />
    public sealed override bool CanExecute(object value, TContext? context)
    {
        return CanExecute((T)value, context);
    }

    /// <inheritdoc />
    public sealed override IReadOnlyList<object> Execute(object value, TContext? context)
    {
        return Execute((T)value, context);
    }

    /// <inheritdoc cref="DescriptorAction{TContext}.CanExecute(object,TContext)" />
    protected abstract bool CanExecute(T value, TContext? context);

    /// <inheritdoc cref="DescriptorAction{TContext}.Execute(object,TContext)" />
    protected abstract IReadOnlyList<object> Execute(T value, TContext? context);
}
