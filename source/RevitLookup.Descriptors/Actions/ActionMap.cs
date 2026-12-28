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
///     Represents an immutable set of commands that finds the commands of an object by its type.
/// </summary>
/// <typeparam name="TContext">The type of the context, for example a document.</typeparam>
/// <remarks>
///     An object has the commands of its class, its base classes, and its interfaces.
///     Several sets can contain commands of one type.
/// </remarks>
internal sealed class ActionMap<TContext> where TContext : class
{
    private readonly DescriptorAction<TContext>[] _actions;

    internal ActionMap(IEnumerable<DescriptorAction<TContext>> actions)
    {
        _actions = [.. actions];
    }

    /// <summary>
    ///     Merges several sets into one.
    /// </summary>
    /// <param name="maps">The sets to merge.</param>
    /// <returns>An <see cref="ActionMap{TContext}" /> that contains the commands of all sets in their order.</returns>
    /// <remarks>If several sets contain a command with the same type and the same identifier, the result contains only the command of the last set, at the position of the first one.</remarks>
    public static ActionMap<TContext> Combine(params ActionMap<TContext>[] maps)
    {
        var actions = new List<DescriptorAction<TContext>>();
        foreach (var action in maps.SelectMany(static map => map._actions))
        {
            var index = actions.FindIndex(other => other.DescribedType == action.DescribedType && other.Id == action.Id);
            if (index < 0)
            {
                actions.Add(action);
            }
            else
            {
                actions[index] = action;
            }
        }

        return new ActionMap<TContext>(actions);
    }

    /// <summary>
    ///     Returns the commands of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The commands of the type of the object, then the commands of each base type from the nearest one, and then the commands of its interfaces.</returns>
    /// <remarks>If several types have a command with the same identifier, the list contains the command of the nearest type.</remarks>
    [Pure]
    public IReadOnlyList<DescriptorAction<TContext>> GetActions(object value)
    {
        var type = value.GetType();
        return _actions
            .Where(action => action.DescribedType.IsAssignableFrom(type))
            .OrderBy(action => GetDistance(type, action.DescribedType))
            .GroupBy(static action => action.Id)
            .Select(static actions => actions.First())
            .ToArray();
    }

    /// <summary>
    ///     Returns the number of the inheritance steps from a type to its base type. An interface is farther than every base type.
    /// </summary>
    private static int GetDistance(Type type, Type describedType)
    {
        if (describedType.IsInterface)
        {
            return int.MaxValue;
        }

        var distance = 0;
        for (var baseType = type; baseType is not null && baseType != describedType; baseType = baseType.BaseType)
        {
            distance++;
        }

        return distance;
    }
}
