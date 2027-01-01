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

using RevitLookup.Playground.Revit.Model.Registries;

namespace Autodesk.Revit.DB
{
    /// <summary>A named identifier.</summary>
    public abstract class GuidEnum : IEquatable<GuidEnum>
    {
        internal readonly Guid m_proxy;

        private protected GuidEnum(Guid guid)
        {
            m_proxy = guid;
        }

        public Guid Guid => m_proxy;

        public bool Equals(GuidEnum? other)
        {
            return other?.GetType() == GetType() && other.Guid == Guid;
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as GuidEnum);
        }

        public override int GetHashCode()
        {
            return Guid.GetHashCode();
        }
    }

    /// <summary>The identifier of a rule of the performance adviser.</summary>
    public class PerformanceAdviserRuleId : GuidEnum
    {
        public PerformanceAdviserRuleId(Guid guid) : base(guid)
        {
        }
    }

    /// <summary>The rules that find the problems of a model.</summary>
    public class PerformanceAdviser
    {
        private PerformanceAdviser()
        {
        }

        public static PerformanceAdviser GetPerformanceAdviser()
        {
            return new PerformanceAdviser();
        }

        public IList<PerformanceAdviserRuleId> GetAllRuleIds()
        {
            return [.. SamplePerformanceRules.All.Select(static rule => new PerformanceAdviserRuleId(rule.Guid))];
        }

        public string GetRuleName(PerformanceAdviserRuleId id)
        {
            return SamplePerformanceRules.Get(id.Guid).Name;
        }

        public string GetRuleDescription(PerformanceAdviserRuleId id)
        {
            return SamplePerformanceRules.Get(id.Guid).Description;
        }

        public bool IsRuleEnabled(PerformanceAdviserRuleId id)
        {
            return SamplePerformanceRules.Get(id.Guid).IsEnabled;
        }

        public IList<FailureMessage> ExecuteAllRules(Document? document)
        {
            return ExecuteRules(document, [.. GetAllRuleIds().Where(IsRuleEnabled)]);
        }

        public IList<FailureMessage> ExecuteRules(Document? document, IList<PerformanceAdviserRuleId> rules)
        {
            return [.. rules.SelectMany(ruleId => SamplePerformanceRules.Get(ruleId.Guid).Check(document!.m_proxy))];
        }
    }

    /// <summary>The description of an updater.</summary>
    public class UpdaterInfo
    {
        internal readonly SampleUpdater m_proxy;

        internal UpdaterInfo(SampleUpdater updater)
        {
            m_proxy = updater;
        }

        public string UpdaterName => m_proxy.Name;
        public string ApplicationName => m_proxy.Application;
        public string AdditionalInformation => m_proxy.Information;
    }
}

namespace Autodesk.Revit.DB.ExternalService
{
    /// <summary>A service that the servers of the applications extend.</summary>
    public class ExternalService
    {
        internal readonly SampleService m_proxy;

        internal ExternalService(SampleService service)
        {
            m_proxy = service;
        }

        public string Name => m_proxy.Name;
        public string Description => m_proxy.Description;
        public int NumberOfServers => m_proxy.ServerCount;
    }
}
