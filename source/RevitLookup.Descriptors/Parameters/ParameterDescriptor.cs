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

namespace RevitLookup.Descriptors.Parameters;

internal sealed class ParameterDescriptor : Descriptor, IDescriptorConfigurator
{
    /// <summary>
    ///     The names of each built-in parameter.
    /// </summary>
    /// <remarks>Several names of the enumeration have the same value, for example <c>ALL_MODEL_MARK</c> and <c>DOOR_NUMBER</c>.</remarks>
    private static readonly Lazy<ILookup<BuiltInParameter, string>> BuiltInParameterNames = new(static () => Enum.GetNames<BuiltInParameter>().ToLookup(static name => Enum.Parse<BuiltInParameter>(name)));

    private readonly Parameter _parameter;

    public ParameterDescriptor(Parameter parameter)
    {
        _parameter = parameter;
        Name = parameter.Definition.Name;
    }

    /// <inheritdoc />
    /// <remarks>The names are the names of the built-in parameter and the GUID of the shared parameter.</remarks>
    public override IReadOnlyList<string> Aliases
    {
        get
        {
            if (_parameter.IsShared)
            {
                return [_parameter.GUID.ToString()];
            }

            if (_parameter.Definition is InternalDefinition definition && definition.BuiltInParameter != BuiltInParameter.INVALID)
            {
                return BuiltInParameterNames.Value[definition.BuiltInParameter].ToArray();
            }

            return [];
        }
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Parameter.Dispose)).Disable();
        configuration.Member(nameof(Parameter.ClearValue)).Defer();
        configuration.Member(nameof(Parameter.HasValue)).Resolve(() => ReadElementValue(static parameter => parameter.HasValue));
        configuration.Member(nameof(Parameter.AsString)).Resolve(() => ReadElementValue(static parameter => parameter.AsString()));

        configuration.Extension("AsBool").Register(() => _parameter.AsInteger() == 1);
        configuration.Extension("AsColor").Register(ResolveAsColor);
        configuration.Extension(nameof(FamilyManager.GetAssociatedFamilyParameter)).Register(() => _parameter.Element?.Document.FamilyManager.GetAssociatedFamilyParameter(_parameter));
        return;

        Color ResolveAsColor()
        {
            // The lowest byte is red
            var value = _parameter.AsInteger();
            return new Color((byte)value, (byte)(value >> 8), (byte)(value >> 16));
        }
    }

    /// <summary>
    ///     Reads a value that Revit calculates from the element of the parameter.
    /// </summary>
    /// <remarks><see cref="Parameter.AsString" /> uses the pointer to the element without a check.</remarks>
    private TValue ReadElementValue<TValue>(Func<Parameter, TValue> read)
    {
        if (_parameter.Element is null)
        {
            throw new InvalidOperationException("Revit returns this value only for a parameter of an element.");
        }

        return read(_parameter);
    }
}
