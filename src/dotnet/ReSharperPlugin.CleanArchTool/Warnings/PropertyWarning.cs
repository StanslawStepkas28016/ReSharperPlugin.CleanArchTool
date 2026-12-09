using JetBrains.DocumentModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;

namespace ReSharperPlugin.CleanArchTool.Warnings;

[StaticSeverityHighlighting(Severity.WARNING, typeof(HighlightingGroupIds.GutterMarks))]
public class PropertyWarning : IHighlighting
{
    private readonly DocumentRange _documentRange;

    public PropertyWarning(
        IReferenceExpression propertyReference,
        DocumentRange documentRange,
        string toolTipString
    )
    {
        PropertyReference = propertyReference;
        _documentRange = documentRange;
        ToolTip = toolTipString;
    }

    public IReferenceExpression PropertyReference { get; }

    public bool IsValid()
    {
        return PropertyReference.IsValid();
    }

    public DocumentRange CalculateRange()
    {
        return _documentRange;
    }

    public string ToolTip { get; }
    public string ErrorStripeToolTip => ToolTip;
}
