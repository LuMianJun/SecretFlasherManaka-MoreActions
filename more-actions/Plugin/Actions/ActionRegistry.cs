using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace SFM.Actions;

public static class ActionRegistry
{
    static Dictionary<string, ActionDefinition> entries = new(StringComparer.Ordinal);
    static Dictionary<string, string> aliases = new(StringComparer.Ordinal);
    public static int Revision { get; private set; }
    public static IReadOnlyList<ActionDefinition> GetAll() => entries.Values.ToArray();
    public static ActionDefinition Get(string id)
    {
        if(id==null)return null;
        if(entries.TryGetValue(id,out var value))return value;
        return aliases.TryGetValue(id,out var target)&&entries.TryGetValue(target,out value)?value:null;
    }
    internal static void RegisterAlias(string alias,string id)
    {
        if(alias==id||entries.ContainsKey(alias)||!entries.ContainsKey(id))return;
        aliases[alias]=id;Revision++;Notify();
    }
    public static event Action Changed;
    internal static void SetRingVisibility(string id,bool visible)
    {
        if(!entries.TryGetValue(id,out var definition)||definition.ShowInRing==visible)return;
        definition.ShowInRing=visible;Revision++;Notify();
    }

    public static void Register(ActionDefinition definition, string packDirectory, string providerId)
        => RegisterCore(definition, packDirectory, providerId, null);

    public static void RegisterRuntime(ActionDefinition definition, IActionSource source, string packDirectory, string providerId)
    {
        if (source == null || !float.IsFinite(source.Duration) || source.Duration <= 0) throw new ArgumentException("Runtime source requires a positive finite duration");
        RegisterCore(definition, packDirectory, providerId, source);
    }

    static void RegisterCore(ActionDefinition definition, string packDirectory, string providerId, IActionSource source)
    {
        var owned = PrepareDefinition(definition, packDirectory, providerId, source);
        if (entries.ContainsKey(owned.Id)) throw new ArgumentException("Duplicate action ID: " + owned.Id);
        entries.Add(owned.Id, owned); Revision++; Notify();
    }

    internal static ActionDefinition PrepareDefinition(ActionDefinition definition, string packDirectory,
        string providerId, IActionSource source, bool strictExpression = false)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (source != null && (!float.IsFinite(source.Duration) || source.Duration <= 0))
            throw new ArgumentException("Runtime source requires a positive finite duration");
        var files=ActionDefinitionValidation.Validate(definition,packDirectory,source);
        // Own a snapshot so a provider cannot mutate a running action's rules.
        var owned = JsonSerializer.Deserialize<ActionDefinition>(JsonSerializer.Serialize(definition));
        owned.BundlePath = files.Bundle; owned.AudioPath = files.Audio; owned.ProviderId = providerId ?? ""; owned.RuntimeSource = source;
        owned.ResolvedIkuClipAsset = definition.ResolvedIkuClipAsset;
        owned.ExpressionWeights = strictExpression
            ? ActionExpressionFile.LoadStrict(owned, packDirectory)
            : ActionExpressionFile.Load(owned, packDirectory);
        return owned;
    }

    internal static void ReplaceLoadedPacks(IReadOnlyList<ActionDefinition> previous,
        IReadOnlyList<ActionDefinition> next, IEnumerable<KeyValuePair<string, string>> newAliases, Action publish)
    {
        // Validate the complete swap against the latest registry before
        // touching live definitions, resource ownership or provider metadata.
        var nextEntries = new Dictionary<string, ActionDefinition>(entries, StringComparer.Ordinal);
        foreach (var definition in previous)
            if (nextEntries.TryGetValue(definition.Id, out var current) && ReferenceEquals(current, definition))
                nextEntries.Remove(definition.Id);
        foreach (var definition in next)
            if (!nextEntries.TryAdd(definition.Id, definition))
                throw new ArgumentException("Duplicate action ID: " + definition.Id);

        var nextAliases = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (alias, id) in aliases)
            if (!nextEntries.ContainsKey(alias) && nextEntries.ContainsKey(id)) nextAliases.Add(alias, id);
        foreach (var (alias, id) in newAliases)
            if (alias != id && !nextEntries.ContainsKey(alias) && nextEntries.ContainsKey(id)) nextAliases[alias] = id;

        publish();
        entries = nextEntries;
        aliases = nextAliases;
        Revision++;
        Notify();
    }

    public static int LoadPacks(string directory, string providerId)
        => ActionPackLoader.Load(directory, providerId);

    public static void UnregisterProvider(string providerId)
    {
        var ids = entries.Values.Where(d => d.ProviderId == providerId).Select(d => d.Id).ToArray();
        foreach (var id in ids) entries.Remove(id);
        foreach(var alias in aliases.Where(p=>!entries.ContainsKey(p.Value)).Select(p=>p.Key).ToArray())aliases.Remove(alias);
        if (ids.Length > 0) { Revision++; Notify(); }
    }

    static void Notify()
    {
        if (Changed == null) return;
        foreach (Action listener in Changed.GetInvocationList()) try { listener(); } catch (Exception e) { Plugin.LogSource?.LogWarning("ACTION_REGISTRY_LISTENER_FAILED " + e.Message); }
    }
}
