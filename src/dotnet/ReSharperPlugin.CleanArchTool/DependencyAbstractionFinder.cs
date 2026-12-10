using System;
using System.Linq;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Util;

namespace ReSharperPlugin.CleanArchTool;

/// <summary>
///     Responsible for finding classes that are injected into controllers,
///     services and repositories, together with the interface that could be injected instead.
/// </summary>
public static class DependencyAbstractionFinder
{
    private static readonly string[] InjectionTargetSuffixes = ["Controller", "Service", "Repository"];

    public static bool IsInjectionTarget(
        IConstructorDeclaration constructor
    )
    {
        var className = constructor.GetContainingNode<IClassLikeDeclaration>()
            ?.DeclaredName;

        return className != null &&
               InjectionTargetSuffixes.Any(suffix => className.EndsWith(suffix, StringComparison.Ordinal));
    }

    // Gets a "concrete" class of a parameter passed so it can later be evaluated when trying to get its interface.
    public static IClass GetConcreteClass(
        ICSharpParameterDeclaration parameter
    )
    {
        if (parameter.DeclaredElement?.Type.GetTypeElement() is not IClass typeElement) return null;
        if (typeElement.IsAbstract || IsFrameworkType(typeElement)) return null;
        if (typeElement.Constructors.All(constructor => constructor.IsStatic)) return null;

        return typeElement;
    }

    // Looks for an interface that has a similar name, but with "I" added as a prefix,
    // if not found the methods looks for the first direct interface that the concrete class implements.
    // Omits FrameWorkType candidates - System or Microsoft.
    public static IInterface FindInterface(
        IClass concreteClass
    )
    {
        if (concreteClass.TypeParametersCount > 0) return null;

        var named = TypeFactory
            .CreateType(concreteClass)
            .GetAllSuperTypes()
            .Select(superType => superType.GetTypeElement())
            .OfType<IInterface>()
            .FirstOrDefault
            (candidate => candidate.ShortName == "I" + concreteClass.ShortName && candidate.TypeParametersCount == 0 &&
                          !IsFrameworkType(candidate)
            );

        if (named != null) return named;

        var direct = concreteClass
            .GetSuperTypes()
            .Select(superType => superType.GetTypeElement())
            .OfType<IInterface>()
            .Where(candidate => candidate.TypeParametersCount == 0 && !IsFrameworkType(candidate))
            .ToList();

        return direct.Count == 1 ? direct[0] : null;
    }

    private static bool IsFrameworkType(
        ITypeElement typeElement
    )
    {
        var namespaceName = typeElement.GetContainingNamespace()
            .QualifiedName;

        return namespaceName == "System" || namespaceName.StartsWith("System.", StringComparison.Ordinal) ||
               namespaceName == "Microsoft" || namespaceName.StartsWith("Microsoft.", StringComparison.Ordinal);
    }
}