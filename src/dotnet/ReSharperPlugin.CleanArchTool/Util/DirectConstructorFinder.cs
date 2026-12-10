using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Parsing;
using JetBrains.ReSharper.Psi.CSharp.Tree;

namespace ReSharperPlugin.CleanArchTool;

/// <summary>
///     Responsible for providing a fix that lets the user create a constructor or use an already existing c-tor.
/// </summary>
public sealed class DirectConstructorFix
{
    public DirectConstructorFix(
        IReadOnlyList<ICSharpExpression> arguments,
        NewConstructorPlan newConstructor
    )
    {
        Arguments = arguments;
        NewConstructor = newConstructor;
    }

    public IReadOnlyList<ICSharpExpression> Arguments { get; }

    public NewConstructorPlan NewConstructor { get; }
}

public sealed class InitializedMember
{
    public InitializedMember(
        string name,
        IType type,
        ICSharpExpression expression
    )
    {
        Name = name;
        Type = type;
        Expression = expression;
        ParameterName = ToParameterName(name);
    }

    public string Name { get; }

    public IType Type { get; }

    public ICSharpExpression Expression { get; }

    public string ParameterName { get; }

    private static string ToParameterName(
        string memberName
    )
    {
        var parameterName = char.ToLowerInvariant(memberName[0]) + memberName.Substring(1);
        return CSharpLexer.IsKeyword(parameterName) ? "@" + parameterName : parameterName;
    }
}

public sealed class NewConstructorPlan
{
    public NewConstructorPlan(
        IClassLikeDeclaration classDeclaration,
        IReadOnlyList<InitializedMember> members,
        bool needsParameterlessConstructor
    )
    {
        ClassDeclaration = classDeclaration;
        Members = members;
        NeedsParameterlessConstructor = needsParameterlessConstructor;
    }

    public IClassLikeDeclaration ClassDeclaration { get; }

    public IReadOnlyList<InitializedMember> Members { get; }

    public bool NeedsParameterlessConstructor { get; }
}

/// <summary>
///     Finds a constructor that takes over everything an object initializer sets, so that
///     <c>new Foo { Name = "x", Age = 3 }</c> can become <c>new Foo("x", 3)</c>.
/// </summary>
public static class DirectConstructorFinder
{
    public static bool HasObjectInitializer(
        IObjectCreationExpression creation
    )
    {
        return creation.Initializer is IObjectInitializer { MemberInitializers.Count: > 0 };
    }

    public static DirectConstructorFix Analyze(
        IObjectCreationExpression creation
    )
    {
        var members = CollectMembers(creation);
        if (members == null) return null;

        if (creation.TypeReference?.Resolve()
                .DeclaredElement is not ITypeElement typeElement)
            return null;

        var membersByName = members.ToDictionary(member => member.Name, StringComparer.OrdinalIgnoreCase);

        var arguments = typeElement
            .Constructors
            .Where(constructor => !constructor.IsStatic && constructor.GetAccessRights() == AccessRights.PUBLIC)
            .OrderBy(constructor => constructor.Parameters.Count)
            .Select(constructor => TryMatch(constructor, membersByName))
            .FirstOrDefault(match => match != null);

        if (arguments != null) return new DirectConstructorFix(arguments, null);

        var plan = PlanNewConstructor(typeElement, members);

        return plan == null
            ? null
            : new DirectConstructorFix
            (
                members
                    .Select(member => member.Expression)
                    .ToList(),
                plan
            );
    }

    private static NewConstructorPlan PlanNewConstructor(
        ITypeElement typeElement,
        List<InitializedMember> members
    )
    {
        var declarations = typeElement
            .GetDeclarations()
            .OfType<IClassLikeDeclaration>()
            .ToList();

        if (declarations.Count == 0 || declarations.Any
                (declaration => declaration.PrimaryConstructorDeclaration != null))
            return null;

        var hasSameSignature = typeElement
            .Constructors
            .Where(constructor => !constructor.IsStatic)
            .Any
            (constructor => constructor.Parameters.Count == members.Count &&
                            constructor
                                .Parameters.Zip(members, (parameter, member) => parameter.Type.Equals(member.Type))
                                .All(isEqual => isEqual)
            );

        if (hasSameSignature) return null;

        var hasExplicitConstructor = declarations.Any
            (declaration => declaration.ConstructorDeclarations.Any(constructor => !constructor.IsStatic));

        return new NewConstructorPlan
        (
            declarations[0],
            members,
            typeElement is IClass && !hasExplicitConstructor
        );
    }

    private static List<InitializedMember> CollectMembers(
        IObjectCreationExpression creation
    )
    {
        if (creation.Initializer is not IObjectInitializer objectInitializer) return null;
        if (creation.ArgumentList is { Arguments.Count: > 0 }) return null;

        var memberInitializers = objectInitializer.MemberInitializers;
        if (memberInitializers.Count == 0) return null;

        var members = new List<InitializedMember>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var memberInitializer in memberInitializers)
        {
            if (memberInitializer.Expression == null || memberInitializer.Initializer != null) return null;

            var name = memberInitializer.Reference?.GetName();
            var memberType = (memberInitializer.Reference?.Resolve()
                .DeclaredElement as ITypeOwner)?.Type;
            if (string.IsNullOrEmpty(name) || memberType == null || !names.Add(name)) return null;

            members.Add(new InitializedMember(name, memberType, memberInitializer.Expression));
        }

        return members;
    }

    private static IReadOnlyList<ICSharpExpression> TryMatch(
        IConstructor constructor,
        IReadOnlyDictionary<string, InitializedMember> membersByName
    )
    {
        var arguments = new List<ICSharpExpression>();
        var skippedOptional = false;

        foreach (var parameter in constructor.Parameters)
        {
            if (membersByName.TryGetValue(parameter.ShortName, out var member))
            {
                if (skippedOptional || parameter.IsParams || !parameter.Type.Equals(member.Type)) return null;

                arguments.Add(member.Expression);
            }
            else if (parameter.IsOptional || parameter.IsParams)
            {
                skippedOptional = true;
            }
            else
            {
                return null;
            }
        }

        return arguments.Count == membersByName.Count ? arguments : null;
    }
}