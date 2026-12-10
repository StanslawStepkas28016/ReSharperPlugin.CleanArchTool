using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.ProjectModel;
using ReSharperPlugin.CleanArchTool.Settings;

namespace ReSharperPlugin.CleanArchTool;

/// <summary>
///     Responsible for finding the external libraries a project references, excluding framework libraries
///     and the libraries the user marked as shared.
/// </summary>
public static class DomainDependencyChecker
{
    private static readonly string[] FrameworkPrefixes = ["System", "Microsoft"];

    private static readonly string[] FrameworkFolders =
        ["dotnet/packs/", "dotnet/shared/", "/Reference Assemblies/Microsoft/Framework/", "/Microsoft.NET/Framework"];

    private static readonly char[] SharedLibrariesSeparators = [',', ';', '\n', '\r'];
    
    // Finds references to external libraries using ReSharper but also excludes transitive package names which
    // ReSharper lists for those external libraries.
    public static IReadOnlyList<string> FindExternalLibraries(
        IProject project,
        CleanArchToolSettings settings
    )
    {
        var sharedLibraries = ParseSharedLibraries(settings.SharedLibrariesPackageNames);

        return project
            .TargetFrameworkIds
            .SelectMany(project.GetModuleReferences)
            .OfType<IProjectToAssemblyReference>()
            .Where(reference => !IsFrameworkAssembly(reference))
            .Select(reference => (Library: GetLibraryName(reference), Assembly: reference.ReferenceTarget.AssemblyName.Name))
            .Where
            (
                names => !IsFrameworkLibrary(names.Library) &&
                         !sharedLibraries.Contains(names.Library) &&
                         !sharedLibraries.Contains(names.Assembly)
            )
            .Select(names => names.Library)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(library => library, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool IsFrameworkAssembly(
        IProjectToAssemblyReference reference
    )
    {
        var path = GetNormalizedPath(reference);
        return FrameworkFolders.Any(folder => path.Contains(folder, StringComparison.OrdinalIgnoreCase));
    }

    private static string GetNormalizedPath(
        IProjectToAssemblyReference reference
    )
    {
        return reference.ReferenceTarget.HintLocation!.FullPath.Replace('\\', '/');
    }

    // Returns NuGet package id when the assembly comes from the package cache, otherwise the assembly name.
    private static string GetLibraryName(
        IProjectToAssemblyReference reference
    )
    {
        var path = GetNormalizedPath(reference);

        const string packagesFolder = "/packages/";
        var packagesIndex = path.LastIndexOf(packagesFolder, StringComparison.OrdinalIgnoreCase);
        if (packagesIndex < 0) return reference.ReferenceTarget.AssemblyName.Name;

        var packageId = path
            .Substring(packagesIndex + packagesFolder.Length)
            .Split('/')[0];

        return packageId.Length > 0 ? packageId : reference.ReferenceTarget.AssemblyName.Name;
    }

    private static HashSet<string> ParseSharedLibraries(
        string sharedLibraryNames
    )
    {
        var names = (sharedLibraryNames ?? "")
            .Split(SharedLibrariesSeparators, StringSplitOptions.RemoveEmptyEntries)
            .Select(name => name.Trim())
            .Where(name => name.Length > 0);

        return new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsFrameworkLibrary(
        string library
    )
    {
        return FrameworkPrefixes.Any
        (
            prefix => library.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                      library.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase)
        );
    }
}
