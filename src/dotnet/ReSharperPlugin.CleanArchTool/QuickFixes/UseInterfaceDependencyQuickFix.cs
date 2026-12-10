using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Progress;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.QuickFixes;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.ExtensionsAPI.Tree;
using JetBrains.ReSharper.Psi.Tree;
using JetBrains.TextControl;
using JetBrains.Util;
using ReSharperPlugin.CleanArchTool.Warnings;

namespace ReSharperPlugin.CleanArchTool.QuickFixes;

/// <summary>
///     Responsible for injecting an interface of a concrete class.
/// </summary>
[QuickFix]
public class UseInterfaceDependencyQuickFix : QuickFixBase
{
    private readonly ParameterDeclarationWarning _warning;

    public UseInterfaceDependencyQuickFix(
        ParameterDeclarationWarning warning
    )
    {
        _warning = warning;
    }

    public override string Text => $"{Resources.PluginName}: {string.Format
    (
        Resources.UseInterfaceDependency,
        FindInterface()
            ?.ShortName
    )}";

    public override bool IsAvailable(
        IUserDataHolder cache
    )
    {
        return _warning.IsValid() && FindInterface() != null;
    }

    protected override Action<ITextControl> ExecutePsiTransaction(
        ISolution solution,
        IProgressIndicator progress
    )
    {
        var parameter = _warning.ParameterDeclaration;
        var interfaceElement = FindInterface();
        if (interfaceElement == null) return null;

        var typeUsages = new List<ITypeUsage> { parameter.TypeUsage };
        typeUsages.AddRange(FindAssignedFieldTypeUsages(parameter));

        foreach (var typeUsage in typeUsages) ReplaceType(typeUsage, interfaceElement);

        return null;
    }

    // Used for returning an interface of a concrete class.
    private IInterface FindInterface()
    {
        var concreteClass = DependencyAbstractionFinder.GetConcreteClass(_warning.ParameterDeclaration);

        return concreteClass == null ? null : DependencyAbstractionFinder.FindInterface(concreteClass);
    }

    // Used for finding fields assigned to a c-tor parameter.
    private static IEnumerable<ITypeUsage> FindAssignedFieldTypeUsages(
        ICSharpParameterDeclaration parameter
    )
    {
        var constructor = parameter.GetContainingNode<IConstructorDeclaration>();
        var parameterElement = parameter.DeclaredElement;
        if (constructor?.Body == null) yield break;

        var parameterType = parameterElement.Type;

        var assignments = new List<IAssignmentExpression>();
        foreach (var assignment in constructor.Body.Descendants<IAssignmentExpression>()) assignments.Add(assignment);

        foreach (var assignment in assignments)
        {
            if (assignment.Source is not IReferenceExpression source ||
                !parameterElement.Equals
                (
                    source.Reference.Resolve()
                        .DeclaredElement
                ))
                continue;

            if (assignment.Dest is not IReferenceExpression destination ||
                destination.Reference.Resolve()
                    .DeclaredElement is not ITypeOwner { } member ||
                member is not (IField or IProperty) || !member.Type.Equals(parameterType))
                continue;

            var typeUsage = member
                .GetDeclarations()
                .Select
                (declaration => declaration switch
                    {
                        IFieldDeclaration field => field.TypeUsage,
                        IPropertyDeclaration property => property.TypeUsage,
                        _ => null
                    }
                )
                .FirstOrDefault(usage => usage != null);

            if (typeUsage != null) yield return typeUsage;
        }
    }

    // Used for "replacing" (changing) the type of variable declaration associated with a c-tor parameter. 
    private static void ReplaceType(
        ITypeUsage typeUsage,
        IInterface interfaceElement
    )
    {
        var interfaceType = TypeFactory.CreateType(interfaceElement);
        var newTypeUsage = CSharpElementFactory
            .GetInstance(typeUsage)
            .CreateTypeUsage(interfaceType, typeUsage);

        if (newTypeUsage == null) return;
        var replaced = ModificationUtil.ReplaceChild(typeUsage, newTypeUsage);

        (replaced as IUserTypeUsage)?.ScalarTypeName?.Reference.BindTo(interfaceElement);
    }
}