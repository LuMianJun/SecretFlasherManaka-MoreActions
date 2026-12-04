using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace SFM.Actions;

internal static class UnityActionIdentity
{
    internal static IEnumerable<string> FindManifests(string root) =>
        Directory.EnumerateFiles(root, "action.json", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(root, "*.action.json", SearchOption.AllDirectories));
    internal static string ResolvePackFile(string root, string relative)
    {
        if (Path.IsPathRooted(relative)) throw new ArgumentException("Pack files must use relative paths");
        var path = Path.GetFullPath(Path.Combine(root, relative));
        if (!path.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("File escapes its pack directory");
        if (!File.Exists(path)) throw new FileNotFoundException("Pack file missing", path);
        return path;
    }


    internal static string LegacyBundleId(string relative, string asset)
        => ("bundle:" + relative.Replace('\\', '/') + ":" + asset).Replace(',', '_');
    static string Part(string value)=>value.Replace("%","%25").Replace(",","%2C").Replace("/","%2F").Replace("\\","%5C");
    internal static string ClipKey(string asset)
    {
        var name=(asset??"").Replace('\\','/');name=name.Substring(name.LastIndexOf('/')+1);
        return name.EndsWith(".anim",StringComparison.OrdinalIgnoreCase)?name.Substring(0,name.Length-5):name;
    }
    internal static string ForClip(string root,string directory,string clip)
    {
        if(string.IsNullOrWhiteSpace(clip))throw new ArgumentException("Animation clip name is required");
        var folder=Path.GetRelativePath(Path.GetFullPath(root),Path.GetFullPath(directory)).Replace('\\','/');
        if(folder==".."||folder.StartsWith("../",StringComparison.Ordinal)||Path.IsPathRooted(folder))throw new ArgumentException("Action folder escapes the Actions directory");
        if(folder==".")folder=new DirectoryInfo(root).Name;
        return string.Join("/",Array.ConvertAll(folder.Split('/'),Part))+"/"+Part(clip);
    }
}
