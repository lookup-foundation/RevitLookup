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

using System.Reflection;
using Autodesk.Revit.DB.ExtensibleStorage;

namespace RevitLookup.Descriptors.Storage;

internal sealed class EntityDescriptor(Entity entity) : Descriptor, IDescriptorConfigurator
{
    /// <summary>
    ///     The floating-point types of the extensible storage.
    /// </summary>
    /// <remarks>Revit returns a value of these types only for a specified unit.</remarks>
    private static readonly Type[] FloatingPointTypes = [typeof(double), typeof(float), typeof(XYZ), typeof(UV)];

    private static readonly MethodInfo GetValueMethod = typeof(EntityDescriptor).GetMethod(nameof(GetValue), BindingFlags.NonPublic | BindingFlags.Static)!;

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Entity.Dispose)).Disable();
        configuration.Member(nameof(Entity.Get))
            .When(static parameters => parameters.Length == 1 && parameters[0].ParameterType == typeof(string))
            .Resolve(ResolveGet);

        configuration.Member(nameof(Entity.Get))
            .When(static parameters => parameters.Length == 2 && parameters[0].ParameterType == typeof(string) && parameters[1].ParameterType == typeof(ForgeTypeId))
            .Resolve(ResolveGetWithUnit);

        return;

        IVariant ResolveGet()
        {
            using var accessScope = SchemaAccessScope.Open();
            var fields = entity.Schema.ListFields().Where(static field => !FloatingPointTypes.Contains(field.ValueType)).ToArray();

            return Variants.ForEach(fields, static field => field.FieldName, field => CreateReader(field).Invoke(entity, field, null));
        }

        IVariant ResolveGetWithUnit()
        {
            using var accessScope = SchemaAccessScope.Open();
            var fields = entity.Schema.ListFields().ToArray();

            return Variants.ForEach(fields, static field => field.FieldName, field => CreateReader(field).Invoke(entity, field, GetValidUnit(field.GetSpecTypeId())));
        }
    }

    private static ForgeTypeId GetValidUnit(ForgeTypeId specTypeId)
    {
#if REVIT2022_OR_GREATER
        return UnitUtils.IsMeasurableSpec(specTypeId) ? UnitUtils.GetValidUnits(specTypeId).First() : UnitTypeId.Custom;
#else
        return UnitUtils.IsSpec(specTypeId) ? UnitUtils.GetValidUnits(specTypeId).First() : UnitTypeId.Custom;
#endif
    }

    /// <summary>
    ///     Creates a function that reads a value with the type that the field contains.
    /// </summary>
    /// <remarks>The delegate throws the exception of Revit. <see cref="MethodBase.Invoke(object, object[])" /> replaces it with a <see cref="TargetInvocationException" />.</remarks>
    private static Func<Entity, Field, ForgeTypeId?, object?> CreateReader(Field field)
    {
        var type = field.ContainerType switch
        {
            ContainerType.Simple => field.ValueType,
            ContainerType.Array => typeof(IList<>).MakeGenericType(field.ValueType),
            ContainerType.Map => typeof(IDictionary<,>).MakeGenericType(field.KeyType, field.ValueType),
            _ => throw new NotSupportedException($"RevitLookup doesn't read a field with the container type '{field.ContainerType}'.")
        };

        return (Func<Entity, Field, ForgeTypeId?, object?>)GetValueMethod.MakeGenericMethod(type).CreateDelegate(typeof(Func<Entity, Field, ForgeTypeId?, object?>));
    }

    private static object? GetValue<T>(Entity entity, Field field, ForgeTypeId? unitTypeId)
    {
        return unitTypeId is null ? entity.Get<T>(field) : entity.Get<T>(field, unitTypeId);
    }
}
