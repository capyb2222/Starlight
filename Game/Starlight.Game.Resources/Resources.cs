using System.IO.Compression;
using Serilog;

namespace Starlight.Game.Resources;

/// <summary>
///     A helper for reading resources.
/// </summary>
public static class Resources
{
    public static IResourceLoader Loader { get; private set; } = null!;

    /// <summary>
    ///     Sets the resource base path.
    /// </summary>
    public static void Initialize(string path)
    {
        if (Resolve(path) is not {} resolved)
        {
            Log.Error("Resource path does not exist: {Path}", path);
            Environment.Exit(1);

            return;
        }

        Log.Information("Loading resources from {Path}", Path.GetFullPath(resolved));

        if (resolved.EndsWith(".zip"))
        {
            var archive = ZipFile.OpenRead(resolved);
            Loader = new ZipLoader(archive);
        } else
        {
            var resources = new DirectoryInfo(resolved);
            Loader = new FolderLoader(resources);
        }
    }

    /// <summary>
    ///     Resolves a configured resource path to the folder or archive to read, accepting a path
    ///     with no extension when only the matching <c>.zip</c> is present.
    /// </summary>
    public static string? Resolve(string path)
    {
        if (Directory.Exists(path) || File.Exists(path))
            return path;

        var archive = path + ".zip";

        return !path.EndsWith(".zip") && File.Exists(archive) ? archive : null;
    }
}

internal static class DataExtensions
{
    /// <summary>
    ///     Parses the `uint` ID of a resource.
    ///     This allows for overriding the serialized name of the ID property.
    /// </summary>
    public static uint GetId<T>(this T resource) where T : Data
    {
        if (resource.GetType().GetProperty("Id") is not {} id)
        {
            throw new Exception($"{typeof(T).Name} is missing an ID property.");
        }

        var value = id.GetValue(resource);

        return value is not uint idValue ?
            throw new Exception($"{typeof(T).Name} ID property is not of type uint.") :
            idValue;
    }
}
