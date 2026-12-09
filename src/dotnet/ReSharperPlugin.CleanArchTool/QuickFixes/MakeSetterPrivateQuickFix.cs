using System;
using System.Linq;
using JetBrains.Application.Progress;
using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.QuickFixes;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.TextControl;
using JetBrains.Util;
using ReSharperPlugin.CleanArchTool.Warnings;

namespace ReSharperPlugin.CleanArchTool.QuickFixes;

/// <summary>
///     Responsible for making the setter of the assigned property private.
/// </summary>
[QuickFix]
public class MakeSetterPrivateQuickFix : QuickFixBase
{
    private readonly PropertyWarning _warning;

    public MakeSetterPrivateQuickFix(
        PropertyWarning warning
    )
    {
        _warning = warning;
    }

    public override string Text => $"{Resources.PluginName}: {Resources.MakeSetterPrivate}";

    public override bool IsAvailable(
        IUserDataHolder cache
    )
    {
        return _warning.IsValid() && FindSetter() != null;
    }

    protected override Action<ITextControl> ExecutePsiTransaction(
        ISolution solution,
        IProgressIndicator progress
    )
    {
        FindSetter()?.SetAccessRights(AccessRights.PRIVATE);

        return null;
    }

    private IAccessorDeclaration FindSetter()
    {
        if (_warning.PropertyReference.Reference.Resolve().DeclaredElement is not IProperty property) return null;

        return PropertySetterFinder
            .GetPropertyDeclaration(property)
            ?.AccessorDeclarations
            .FirstOrDefault(accessor => accessor.Kind == AccessorKind.SETTER);
    }
}
