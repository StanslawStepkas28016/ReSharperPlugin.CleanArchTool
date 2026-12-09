using JetBrains.DocumentModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;

namespace ReSharperPlugin.CleanArchTool.Warnings;

[StaticSeverityHighlighting(Severity.WARNING, typeof(HighlightingGroupIds.GutterMarks))]
public class ConstructorInitializerWarning : IHighlighting
{
    private readonly DocumentRange _documentRange;

    public ConstructorInitializerWarning(
        IObjectCreationExpression objectCreationExpression,
        DocumentRange documentRange,
        string toolTipString
    )
    {
        ObjectCreationExpression = objectCreationExpression;
        _documentRange = documentRange;
        ToolTip = toolTipString;
    }

    public IObjectCreationExpression ObjectCreationExpression { get; }

    public bool IsValid()
    {
        return ObjectCreationExpression.IsValid();
    }

    public DocumentRange CalculateRange()
    {
        return _documentRange;
    }

    public string ToolTip { get; }
    public string ErrorStripeToolTip => ToolTip;
}