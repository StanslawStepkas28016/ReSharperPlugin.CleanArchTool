using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Application.Progress;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.QuickFixes;
using JetBrains.ReSharper.Psi.CSharp;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.ExtensionsAPI.Tree;
using JetBrains.TextControl;
using JetBrains.Util;
using ReSharperPlugin.CleanArchTool.Warnings;

namespace ReSharperPlugin.CleanArchTool.QuickFixes;

/// <summary>
///     Responsible for replacing an object initializer with a constructor call, 
/// </summary>
[QuickFix]
public class UseDirectConstructorQuickFix : QuickFixBase
{
    private readonly ConstructorInitializerWarning _warning;

    public UseDirectConstructorQuickFix(
        ConstructorInitializerWarning warning
    )
    {
        _warning = warning;
    }

    public override string Text
    {
        get
        {
            var plan = DirectConstructorFinder.Analyze(_warning.ObjectCreationExpression)?.NewConstructor;

            return plan == null
                ? $"{Resources.PluginName}: {Resources.UseDirectConstructor}"
                : $"{Resources.PluginName}: {string.Format(Resources.CreateConstructorInClass, plan.ClassDeclaration.DeclaredName)}";
        }
    }

    public override bool IsAvailable(
        IUserDataHolder cache
    )
    {
        var creation = _warning.ObjectCreationExpression;

        return creation.IsValid() && DirectConstructorFinder.Analyze(creation) != null;
    }

    protected override Action<ITextControl> ExecutePsiTransaction(
        ISolution solution,
        IProgressIndicator progress
    )
    {
        var creation = _warning.ObjectCreationExpression;

        var fix = DirectConstructorFinder.Analyze(creation);
        if (fix == null) return null;

        if (fix.NewConstructor != null) AddConstructor(fix.NewConstructor);

        ReplaceWithConstructorCall(creation, fix.Arguments);

        return null;
    }

    private static void AddConstructor(
        NewConstructorPlan plan
    )
    {
        var classDeclaration = plan.ClassDeclaration;
        var factory = CSharpElementFactory.GetInstance(classDeclaration);
        var className = classDeclaration.DeclaredName;

        var parameters = string.Join
            (", ", plan.Members.Select((member, index) => $"${index} {member.ParameterName}"));
        var assignments = string.Join(" ", plan.Members.Select(member => $"{member.Name} = {member.ParameterName};"));

        var constructor = (IClassMemberDeclaration)factory.CreateTypeMemberDeclaration
        (
            $"public {className}({parameters}) {{ {assignments} }}",
            plan.Members.Select(member => (object)member.Type).ToArray()
        );

        var anchor = classDeclaration
            .ClassMemberDeclarations
            .LastOrDefault(member => member is IFieldDeclaration or IConstructorDeclaration);

        if (plan.NeedsParameterlessConstructor)
        {
            var parameterlessConstructor = (IClassMemberDeclaration)factory.CreateTypeMemberDeclaration
                ($"public {className}() {{ }}");

            anchor = Add(classDeclaration, parameterlessConstructor, anchor);
        }

        Add(classDeclaration, constructor, anchor);
    }

    private static IClassMemberDeclaration Add(
        IClassLikeDeclaration classDeclaration,
        IClassMemberDeclaration member,
        IClassMemberDeclaration anchor
    )
    {
        if (anchor != null) return classDeclaration.AddClassMemberDeclarationAfter(member, anchor);

        var firstMember = classDeclaration.ClassMemberDeclarations.FirstOrDefault();

        return firstMember != null
            ? classDeclaration.AddClassMemberDeclarationBefore(member, firstMember)
            : classDeclaration.AddClassMemberDeclaration(member);
    }

    private static void ReplaceWithConstructorCall(
        IObjectCreationExpression creation,
        IReadOnlyList<ICSharpExpression> arguments
    )
    {
        var argumentPlaceholders = string.Join
            (", ", Enumerable.Range(1, arguments.Count).Select(index => $"${index}"));

        var replacements = new List<object> { creation.TypeUsage };
        replacements.AddRange(arguments);

        var newExpression = CSharpElementFactory
            .GetInstance(creation)
            .CreateExpression($"new $0({argumentPlaceholders})", replacements.ToArray());

        ModificationUtil.ReplaceChild(creation, newExpression);
    }
}
