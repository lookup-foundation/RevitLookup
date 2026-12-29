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

using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Session;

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
        public bool Equals(GuidEnum? other) => other?.GetType() == GetType() && other.Guid == Guid;
        public override bool Equals(object? obj) => Equals(obj as GuidEnum);
        public override int GetHashCode() => Guid.GetHashCode();
    }

    /// <summary>The identifier of a rule of the performance adviser.</summary>
    public class PerformanceAdviserRuleId : GuidEnum
    {
        public PerformanceAdviserRuleId(Guid guid) : base(guid)
        {
        }
    }

    /// <summary>The rules that find the problems of a model.</summary>
    public class PerformanceAdviser : IDisposable
    {
        private PerformanceAdviser()
        {
        }

        public static PerformanceAdviser GetPerformanceAdviser() => new();
        public int GetNumberOfRules() => SamplePerformanceRules.All.Count;
        public IList<PerformanceAdviserRuleId> GetAllRuleIds() => [.. SamplePerformanceRules.All.Select(static rule => new PerformanceAdviserRuleId(rule.Guid))];
        public string GetRuleName(PerformanceAdviserRuleId id) => SamplePerformanceRules.Get(id.Guid).Name;
        public string GetRuleDescription(PerformanceAdviserRuleId id) => SamplePerformanceRules.Get(id.Guid).Description;
        public bool IsRuleEnabled(PerformanceAdviserRuleId id) => SamplePerformanceRules.Get(id.Guid).IsEnabled;
        public IList<FailureMessage> ExecuteAllRules(Document? document) => ExecuteRules(document, [.. GetAllRuleIds().Where(IsRuleEnabled)]);
        public IList<FailureMessage> ExecuteRules(Document? document, IList<PerformanceAdviserRuleId> rules) => [.. rules.SelectMany(ruleId => SamplePerformanceRules.Get(ruleId.Guid).Check(document!.m_proxy))];
        public void Dispose() { }
    }

    /// <summary>The description of an updater.</summary>
    public class UpdaterInfo : IDisposable
    {
        internal readonly SampleUpdater m_proxy;

        internal UpdaterInfo(SampleUpdater updater)
        {
            m_proxy = updater;
        }

        public string UpdaterName => m_proxy.Name;
        public string ApplicationName => m_proxy.Application;
        public string AdditionalInformation => m_proxy.Information;
        public bool IsOptional => SampleRandom.Create($"Updaters/{m_proxy.Name}").Bool(0.4f);
        public bool IsValidObject => true;
        public void Dispose() { }
    }

    /// <summary>The updaters of the applications.</summary>
    public static class UpdaterRegistry
    {
        public static IList<UpdaterInfo> GetRegisteredUpdaterInfos() => [.. SampleRegistries.Updaters.Select(static updater => new UpdaterInfo(updater))];
    }
}

namespace Autodesk.Revit.DB.ExternalService
{
    /// <summary>The identifier of an external service.</summary>
    public class ExternalServiceId : GuidEnum
    {
        public ExternalServiceId(Guid guid) : base(guid)
        {
        }
    }

    /// <summary>A service that the servers of the applications extend.</summary>
    public class ExternalService : IDisposable
    {
        internal readonly SampleService m_proxy;

        internal ExternalService(SampleService service)
        {
            m_proxy = service;
        }

        public string Name => m_proxy.Name;
        public string Description => m_proxy.Description;
        public string VendorId => "ADSK";
        public ExternalServiceId ServiceId => new(Guid.Parse(StableHash.CreateGuid(m_proxy.Name)));
        public int NumberOfServers => m_proxy.Servers.Count;
        public bool IsSerializable => m_proxy.IsSerializable;
        public bool SupportActivation => NumberOfServers > 0;
        public Guid GetDefaultServerId() => m_proxy.Servers.FirstOrDefault()?.GetServerId() ?? Guid.Empty;
        public IList<Guid> GetRegisteredServerIds() => [.. m_proxy.Servers.Select(static server => server.GetServerId())];
        public IExternalServer? GetServer(Guid serverId) => m_proxy.Servers.FirstOrDefault(server => server.GetServerId() == serverId);
        public void Dispose() { }
    }

    /// <summary>A server of an external service.</summary>
    public interface IExternalServer
    {
        Guid GetServerId();
        string GetName();
        string GetVendorId();
        string GetDescription();
    }

    /// <summary>The external services of Revit.</summary>
    public static class ExternalServiceRegistry
    {
        public static IList<ExternalService> GetServices() => [.. SampleRegistries.Services.Select(static service => new ExternalService(service))];
    }
}
