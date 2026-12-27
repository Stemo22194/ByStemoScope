using System;
using System.IO;

namespace ByStemo.Scope.UI;

public static class AppPaths
{
    /// <summary>
    /// Folder holding database, theme and logs. Set BYSTEMO_SCOPE_DATA to run the
    /// app against another folder, e.g. to try a build without touching real data.
    /// </summary>
    public static string DataFolder { get; } =
        Environment.GetEnvironmentVariable("BYSTEMO_SCOPE_DATA") is { Length: > 0 } folder
            ? Path.GetFullPath(folder)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ByStemo", "Scope");

    /// <summary>The document models, shared with ByStemo Check.</summary>
    public static string ModelsFolder { get; } =
        Environment.GetEnvironmentVariable("BYSTEMO_SCOPE_DATA") is { Length: > 0 }
            ? Path.Combine(DataFolder, "Modelli")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ByStemo", "Modelli");
}
