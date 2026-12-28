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

    private static readonly MethodInfo GetMethod = typeof(Entity).GetMethod(nameof(Entity.Get), [typeof(Field)])!;
    private static readonly MethodInfo GetWithUnitMethod = typeof(Entity).GetMethod(nameof(Entity.Get), [typeof(Field), typeof(ForgeTypeId)])!;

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
            var fields = entity.Schema.ListFields();
            var variants = Variants.Values<object>(fields.Count);

            foreach (var field in fields)
            {
                if (!FloatingPointTypes.Contains(field.ValueType))
                {
                    variants.Add(MakeGenericMethod(GetMethod, field).Invoke(entity, [field]), field.FieldName);
                }
            }

            return variants;
        }

        IVariant ResolveGetWithUnit()
        {
            using var accessScope = SchemaAccessScope.Open();
            var fields = entity.Schema.ListFields();
            var variants = Variants.Values<object>(fields.Count);

            foreach (var field in fields)
            {
                var unit = GetValidUnit(field.GetSpecTypeId());
                variants.Add(MakeGenericMethod(GetWithUnitMethod, field).Invoke(entity, [field, unit]), field.FieldName);
            }

            return variants;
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
    ///     Closes the generic method of <see cref="Entity" /> with the type that the field contains.
    /// </summary>
    private static MethodInfo MakeGenericMethod(MethodInfo method, Field field)
    {
        var type = field.ContainerType switch
        {
            ContainerType.Simple => field.ValueType,
            ContainerType.Array => typeof(IList<>).MakeGenericType(field.ValueType),
            ContainerType.Map => typeof(IDictionary<,>).MakeGenericType(field.KeyType, field.ValueType),
            _ => throw new NotSupportedException($"RevitLookup doesn't read a field with the container type '{field.ContainerType}'.")
        };

        return method.MakeGenericMethod(type);
    }
}
