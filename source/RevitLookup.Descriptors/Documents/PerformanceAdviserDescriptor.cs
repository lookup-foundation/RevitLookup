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

namespace RevitLookup.Descriptors.Documents;

internal sealed class PerformanceAdviserDescriptor(PerformanceAdviser adviser) : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(PerformanceAdviser.Dispose)).Disable();
        configuration.Member(nameof(PerformanceAdviser.GetRuleDescription)).When(HasOnlyIndex).Resolve(() => ForRules(adviser.GetRuleDescription));
        configuration.Member(nameof(PerformanceAdviser.GetRuleId)).When(HasOnlyIndex).Resolve(() => ForRules(adviser.GetRuleId));
        configuration.Member(nameof(PerformanceAdviser.GetRuleName)).When(HasOnlyIndex).Resolve(() => ForRules(adviser.GetRuleName));
        configuration.Member(nameof(PerformanceAdviser.IsRuleEnabled)).When(HasOnlyIndex).Resolve(() => ForRules(adviser.IsRuleEnabled));
        configuration.Member(nameof(PerformanceAdviser.WillRuleCheckElements)).When(HasOnlyIndex).Resolve(() => ForRules(adviser.WillRuleCheckElements));
        return;

        static bool HasOnlyIndex(ParameterInfo[] parameters)
        {
            return parameters.Length == 1 && parameters[0].ParameterType == typeof(int);
        }
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Member(nameof(PerformanceAdviser.GetElementFilterFromRule))
            .When(static parameters => parameters.Length == 2 && parameters[0].ParameterType == typeof(int))
            .Resolve(context => ForRules(index => adviser.GetElementFilterFromRule(index, context)));
        configuration.Member(nameof(PerformanceAdviser.ExecuteAllRules)).Defer(adviser.ExecuteAllRules);
    }

    private IVariant ForRules<TResult>(Func<int, TResult> resolve)
    {
        var count = adviser.GetNumberOfRules();
        var variants = Variants.Values<KeyValuePair<int, TResult>>(count);
        for (var index = 0; index < count; index++)
        {
            variants.Add(new KeyValuePair<int, TResult>(index, resolve(index)));
        }

        return variants;
    }
}
