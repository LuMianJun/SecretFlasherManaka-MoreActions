using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace SFM.Actions;

internal sealed class ActionReloadFiles
{
    sealed class FileStamp
    {
        internal readonly bool Exists;
        readonly long size, modified;
        byte[] digest;
        internal FileStamp(string path)
        {
            var info = new FileInfo(path);
            // FileInfo.Exists hides access errors. Check attributes first so an
            // inaccessible pack retains its old state instead of looking deleted.
            try { _ = File.GetAttributes(path); }
            catch (FileNotFoundException) { return; }
            catch (DirectoryNotFoundException) { return; }
            Exists = true;
            size = info.Length;
            modified = info.LastWriteTimeUtc.Ticks;
        }
        internal bool SameMetadata(FileStamp other) =>
            Exists == other.Exists && size == other.size && modified == other.modified;
        internal byte[] Hash(string path)
        {
            if (digest != null || !Exists) return digest;
            using var stream = File.OpenRead(path);
            using var algorithm = SHA256.Create();
            var result = algorithm.ComputeHash(stream);
            if (!SameMetadata(new FileStamp(path))) throw new IOException("File changed while reading: " + path);
            return digest = result;
        }
        internal bool HasHash => digest != null;
        internal void ReuseHash(FileStamp other) => digest ??= other.digest;
    }

    readonly Dictionary<string, FileStamp> stamps = new(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> smallFiles = new(StringComparer.OrdinalIgnoreCase);
    internal static ActionReloadFiles Capture(IEnumerable<string> config, IEnumerable<string> assets)
    {
        var result = new ActionReloadFiles();
        foreach (string path in config.Concat(assets).Where(path => !string.IsNullOrEmpty(path)))
        {
            var full = Path.GetFullPath(path);
            if (!result.stamps.ContainsKey(full)) result.stamps.Add(full, new FileStamp(full));
        }
        foreach (string path in config.Where(path => !string.IsNullOrEmpty(path)))
        {
            string full = Path.GetFullPath(path);
            result.smallFiles.Add(full);
            result.stamps[full].Hash(full);
        }
        return result;
    }

    // Baseline resources are read once in the background. An update arriving
    // before its baseline hash is available must conservatively be reloaded.
    static readonly object hashGate = new();
    static readonly Queue<ActionReloadFiles> warmQueue = new();
    static bool warming;
    internal void Warm()
    {
        lock (hashGate)
        {
            warmQueue.Enqueue(this);
            if (warming) return;
            warming = true;
            _ = Task.Run(WarmNext);
        }
    }

    static void WarmNext()
    {
        while (true)
        {
            ActionReloadFiles files;
            lock (hashGate)
            {
                if (warmQueue.Count == 0) { warming = false; return; }
                files = warmQueue.Dequeue();
            }
            foreach (var (path, stamp) in files.stamps)
            {
                try { if (stamp.SameMetadata(new FileStamp(path))) stamp.Hash(path); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    internal bool DiffersFrom(ActionReloadFiles old)
    {
        if (old == null || stamps.Count != old.stamps.Count) return true;
        bool changed = false;
        foreach (var (path, current) in stamps)
        {
            if (!old.stamps.TryGetValue(path, out var previous) || current.Exists != previous.Exists)
            {
                changed = true;
                continue;
            }
            if (!current.Exists) continue;
            if (smallFiles.Contains(path) || !current.SameMetadata(previous))
            {
                var hash = current.Hash(path);
                if (!previous.HasHash || !hash.AsSpan().SequenceEqual(previous.Hash(path))) changed = true;
            }
            else current.ReuseHash(previous);
        }
        return changed;
    }

    internal void VerifyUnchanged()
    {
        foreach (var (path, stamp) in stamps)
        {
            var current = new FileStamp(path);
            if (!stamp.SameMetadata(current) || (stamp.Exists && smallFiles.Contains(path) &&
                !stamp.Hash(path).AsSpan().SequenceEqual(current.Hash(path))))
                throw new IOException("Action pack changed while loading: " + path);
        }
    }

    internal static IEnumerable<string> Expression(string directory, ActionDefinition action)
    {
        if (action.WriteFaceMorphs && action.ExpressionFile != "")
        {
            string file = action.ExpressionFile ?? "expression.json";
            if (file != Path.GetFileName(file)) throw new ArgumentException("expressionFile must be relative to the action folder");
            yield return Relative(directory, file);
        }
    }

    internal static string Relative(string directory, string file)
    {
        var root = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        if (string.IsNullOrWhiteSpace(file) || Path.IsPathRooted(file))
            throw new ArgumentException("Action pack paths must be relative");
        var full = Path.GetFullPath(Path.Combine(root, file));
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("File escapes its action pack: " + file);
        return full;
    }
}
