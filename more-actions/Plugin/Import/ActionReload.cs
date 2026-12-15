using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SFM.ModSettings;
using UnityEngine;
using Asset = UnityEngine.Object;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("SFM.VmdProbe")]

namespace SFM.Actions;

internal sealed record LoadedActionPack(string Key, ActionReloadFiles Files, string[] Manifests,
    ActionDefinition[] Definitions, Action Remove, Action Release, Func<bool> StillAbsent = null);

internal sealed record ActionReloadCandidate(string Key, ActionReloadFiles Files, string[] Manifests,
    Func<StagedActionPack, IEnumerator<bool>> Load, Exception Error = null, Func<bool> StillAbsent = null);

internal sealed class StagedActionPack
{
    readonly Dictionary<IntPtr, Asset> assets = new();
    internal readonly List<ActionAssets.Entry> Entries = new();
    internal readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal);
    internal Action Publish, Remove;

    internal void Retain(Asset value)
    {
        if (value != null) assets.TryAdd(value.Pointer, value);
    }
    internal void Release()
    {
        foreach (var value in assets.Values)
        {
            if (value == null) continue;
            var clip = value.TryCast<AnimationClip>();
            if (clip != null) NativeAnimationReplacements.Retire(clip);
            else if (value is GameObject) ActionAssets.ReleasePropAsset(value);
            else Asset.Destroy(value);
        }
        assets.Clear();
    }
    internal void Discard()
    {
        foreach (var entry in Entries) entry.Dispose();
        Release();
    }
}

internal static class ActionReload
{
    sealed record Provider(Func<bool> IsReady,
        Func<IReadOnlyList<LoadedActionPack>, IReadOnlyList<ActionReloadCandidate>> Scan);
    sealed record Change(LoadedActionPack Old, ActionReloadCandidate New);
    sealed record ScanResult(Change[] Changes, LoadedActionPack[] Unchanged, int Failed, int Retained);
    sealed record Prepared(Change Change, StagedActionPack Pack);

    static readonly List<Provider> providers = new();
    static readonly Dictionary<string, LoadedActionPack> loaded = new(StringComparer.OrdinalIgnoreCase);
    static readonly List<Prepared> prepared = new();
    static Task<ScanResult> scanning;
    static Queue<Change> pending;
    static Change current;
    static StagedActionPack staging;
    static IEnumerator<bool> iterator;
    static int failed, retained;
    internal static bool Busy => scanning != null || pending != null;
    internal static string Status { get; private set; }

    internal static void AddProvider(Func<bool> ready,
        Func<IReadOnlyList<LoadedActionPack>, IReadOnlyList<ActionReloadCandidate>> scan) =>
        providers.Add(new Provider(ready, scan));

    internal static void Track(LoadedActionPack pack)
    {
        loaded[pack.Key] = pack;
        pack.Files?.Warm();
    }

    internal static void Request()
    {
        if (Busy) return;
        if (providers.Any(provider => !provider.IsReady()))
        {
            Status = ActionNames.Text("初期読み込み中です","Initial action loading is still in progress",
                "动作还在首次加载","動作還在首次載入","동작을 처음 불러오는 중");
            ModOptions.Refresh();
            return;
        }
        Status = ActionNames.Text("変更を確認中","Checking for changes","正在检查动作文件","正在檢查動作檔案","변경 사항 확인 중");
        var readers = providers.ToArray();
        var previous = loaded.Values.ToArray();
        scanning = Task.Run(() => FindChanges(readers, previous));
        ModOptions.Refresh();
    }

    static ScanResult FindChanges(Provider[] readers, LoadedActionPack[] previous)
    {
        var existing = previous.ToDictionary(pack => pack.Key, StringComparer.OrdinalIgnoreCase);
        // Each reader enumerates a complete list, including invalid packs. A
        // failed enumeration aborts the scan so inaccessible paths aren't removed.
        var next = readers.SelectMany(reader => reader.Scan(previous)).ToArray();
        var changes = new List<Change>();
        var same = new List<LoadedActionPack>();
        int errors = 0;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pack in next)
        {
            if (!seen.Add(pack.Key)) throw new InvalidDataException("Duplicate pack source: " + pack.Key);
            existing.TryGetValue(pack.Key, out var old);
            try
            {
                if (pack.Error != null) throw pack.Error;
                if (pack.Files.DiffersFrom(old?.Files)) changes.Add(new Change(old, pack));
                else same.Add(old with { Files = pack.Files, Manifests = pack.Manifests });
            }
            catch (Exception error) { errors++; LogFailure(pack.Key, error); }
        }
        foreach (var pack in previous.Where(pack => !seen.Contains(pack.Key)))
            changes.Add(new Change(pack, null));
        return new ScanResult(changes.ToArray(), same.ToArray(), errors, same.Count);
    }

    internal static void Tick()
    {
        if (!Busy) return;
        try
        {
            if (scanning != null)
            {
                if (!scanning.IsCompleted) return;
                var result = scanning.GetAwaiter().GetResult();
                scanning = null;
                foreach (var pack in result.Unchanged) loaded[pack.Key] = pack;
                failed = result.Failed; retained = result.Retained;
                pending = new Queue<Change>(result.Changes);
                if (pending.Count != 0)
                {
                    Status = ActionNames.Text("変更を読み込み中","Loading changed action packs","正在加载变更的动作包","正在載入變更的動作包","변경된 동작 팩 불러오는 중");
                    ModOptions.Refresh();
                }
            }
            if (current == null && pending.Count != 0) current = pending.Dequeue();
            if (current != null)
            {
                try
                {
                    if (current.New == null) prepared.Add(new Prepared(current, null));
                    else
                    {
                        staging ??= new StagedActionPack();
                        iterator ??= current.New.Load(staging);
                        if (iterator.MoveNext()) return;
                        current.New.Files.VerifyUnchanged();
                        prepared.Add(new Prepared(current, staging));
                        staging = null;
                    }
                }
                catch (Exception error)
                {
                    failed++;
                    LogFailure(current.New?.Key ?? current.Old.Key, error);
                }
                CleanupStep();
                return;
            }
            Commit();
        }
        catch (Exception error)
        {
            failed++;
            Plugin.LogSource?.LogWarning("ACTION_RELOAD_FAILED " + error);
            Finish(0, 0, 0);
        }
    }

    static IEnumerable<ActionDefinition> Old(Prepared item) =>
        item.Change.Old?.Definitions ?? Array.Empty<ActionDefinition>();
    static IEnumerable<ActionDefinition> New(Prepared item) =>
        item.Pack?.Entries.Select(entry => entry.Definition) ?? Enumerable.Empty<ActionDefinition>();

    static void Commit()
    {
        // Files can change while another pack is being prepared. Recheck the
        // complete batch immediately before publishing any definitions.
        foreach (var item in prepared.ToArray())
        {
            try
            {
                if (item.Change.New != null) item.Change.New.Files.VerifyUnchanged();
                else if (item.Change.Old.StillAbsent?.Invoke() == false)
                    throw new IOException("Action pack reappeared while reloading");
            }
            catch (Exception error) { Reject(item, error); }
        }

        RejectConflicts();
        var driver = ActionDriver.Current;
        if (driver != null && prepared.SelectMany(Old).Any(definition => ReferenceEquals(driver.Definition, definition)))
        {
            // Stop runs onCancel and PlaybackChanged listeners. They can register
            // or unregister actions while the replacement assets are staged.
            driver.Stop("action pack reloaded");
            RejectConflicts();
        }
        PublishPrepared();
    }

    static void RejectConflicts()
    {
        var live = ActionRegistry.GetAll().ToDictionary(definition => definition.Id, StringComparer.Ordinal);
        // When a conflicting pack is rejected, its previous IDs become live
        // again. Recompute conflicts until every remaining swap can succeed.
        while (prepared.Count != 0)
        {
            var remove = prepared.SelectMany(Old).ToHashSet();
            var conflicts = prepared.SelectMany(item => New(item).Select(definition => (definition.Id, item)))
                .GroupBy(pair => pair.Id, StringComparer.Ordinal)
                .Where(group => group.Count() > 1 || (live.TryGetValue(group.Key, out var existing) && !remove.Contains(existing)))
                .SelectMany(group => group).ToArray();
            if (conflicts.Length == 0) break;
            foreach (var conflict in conflicts.DistinctBy(pair => pair.item))
                Reject(conflict.item, new ArgumentException("Duplicate action ID: " + conflict.Id));
        }
    }

    static void PublishPrepared()
    {
        var old = prepared.SelectMany(Old)
            .Where(definition => ReferenceEquals(ActionRegistry.Get(definition.Id), definition)).ToArray();
        var definitions = prepared.SelectMany(New).ToArray();
        var aliases = prepared.Where(item => item.Pack != null).SelectMany(item => item.Pack.Aliases).ToArray();
        var retired = new List<ActionAssets.Entry>();
        if (old.Length != 0 || definitions.Length != 0)
        {
            ActionRegistry.ReplaceLoadedPacks(old, definitions, aliases, () =>
            {
                foreach (var item in prepared) item.Change.Old?.Remove?.Invoke();
                foreach (var item in prepared)
                {
                    if (item.Pack == null) continue;
                    foreach (var entry in item.Pack.Entries)
                    {
                        var previous = ActionAssets.Accept(entry);
                        if (previous != null) retired.Add(previous);
                    }
                    item.Pack.Publish?.Invoke();
                }
            });
        }

        int added = 0, updated = 0, removed = 0;
        foreach (var item in prepared)
        {
            if (item.Change.New == null) { loaded.Remove(item.Change.Old.Key); removed++; }
            else
            {
                var descriptor = item.Change.New;
                Track(new LoadedActionPack(descriptor.Key, descriptor.Files, descriptor.Manifests, New(item).ToArray(),
                    item.Pack.Remove, item.Pack.Release, descriptor.StillAbsent));
                if (item.Change.Old == null) added++; else updated++;
            }
            SafeRelease(item.Change.Old?.Release);
        }
        foreach (var previous in retired) SafeRelease(previous.Dispose);
        prepared.Clear();
        Finish(added, updated, removed);
    }

    static void Reject(Prepared item, Exception error)
    {
        prepared.Remove(item);
        if (item.Pack != null) SafeRelease(item.Pack.Discard);
        failed++;
        LogFailure(item.Change.New?.Key ?? item.Change.Old.Key, error);
    }

    static void CleanupStep()
    {
        if (iterator != null) SafeRelease(iterator.Dispose);
        iterator = null;
        if (staging != null) SafeRelease(staging.Discard);
        staging = null;
        current = null;
    }

    static void Finish(int added, int updated, int removed)
    {
        CleanupStep();
        foreach (var item in prepared)
            if (item.Pack != null) SafeRelease(item.Pack.Discard);
        prepared.Clear();
        scanning = null;
        pending = null;
        Status = ActionNames.Text($"追加 {added}、更新 {updated}、削除 {removed}、失敗 {failed}",
            $"Added {added}, updated {updated}, removed {removed}, failed {failed}",
            $"新增 {added}，更新 {updated}，移除 {removed}，失败 {failed}",
            $"新增 {added}，更新 {updated}，移除 {removed}，失敗 {failed}",
            $"추가 {added}, 갱신 {updated}, 삭제 {removed}, 실패 {failed}");
        Plugin.LogSource?.LogInfo($"ACTION_RELOAD_COMPLETE added={added} updated={updated} removed={removed} retained={retained} failed={failed}");
        failed = retained = 0;
        ModOptions.Refresh();
    }

    static void LogFailure(string key, Exception error) =>
        Plugin.LogSource?.LogWarning($"ACTION_RELOAD_PACK_REJECTED source={key} reason={error.Message}");

    static void SafeRelease(Action release)
    {
        try { release?.Invoke(); }
        catch (Exception error) { Plugin.LogSource?.LogWarning("ACTION_RELOAD_CLEANUP_FAILED " + error); }
    }
}
