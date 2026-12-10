using JetBrains.DocumentModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;

namespace ReSharperPlugin.CleanArchTool.Warnings;

[StaticSeverityHighlighting(Severity.WARNING, typeof(HighlightingGroupIds.GutterMarks))]
public class ParameterDeclarationWarning : IHighlighting
{
    private readonly DocumentRange _documentRange;

    public ParameterDeclarationWarning(
        ICSharpParameterDeclaration parameterDeclaration,
        DocumentRange documentRange,
        string toolTipString
    )
    {
        ParameterDeclaration = parameterDeclaration;
        _documentRange = documentRange;
        ToolTip = toolTipString;
    }

    public ICSharpParameterDeclaration ParameterDeclaration { get; }

    public bool IsValid()
    {
        return ParameterDeclaration.IsValid();
    }

    public DocumentRange CalculateRange()
    {
        return _documentRange;
    }

    public string ToolTip { get; }
    public string ErrorStripeToolTip => ToolTip;
}
