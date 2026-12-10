using JetBrains.ProjectModel;
using JetBrains.ReSharper.Psi;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;
using ReSharperPlugin.CleanArchTool.Settings;
using ReSharperPlugin.CleanArchTool.Warnings;

namespace ReSharperPlugin.CleanArchTool.Analyzers;

/// <summary>
///     Responsible for finding assignments to properties that have a non-private setter.
/// </summary>
[ElementProblemAnalyzer
(
    typeof(IAssignmentExpression),
    HighlightingTypes =
        [typeof(PropertyWarning)]
)]
public class PreventPublicPropertySetterAnalyzer : ElementProblemAnalyzer<IAssignmentExpression>
{
    protected override void Run(
        IAssignmentExpression assignmentExpression,
        ElementProblemAnalyzerData data,
        IHighlightingConsumer consumer
    )
    {
        var settings = assignmentExpression
            .GetSolution()
            .GetComponent<CleanArchToolSettingsStore>()
            .GetSettings();

        if (!settings.PreventPublicPropertySetterEnabled) return;

        // Only objects of the domain layer are analyzed - without a configured domain project there is nothing to check.
        var domainProjectName = settings.DomainLayerProjectFileName;
        if (string.IsNullOrEmpty(domainProjectName)) return;

        var property = PropertySetterFinder.FindAssignedPropertyWithOpenSetter(assignmentExpression);
        if (property == null) return;

        var isInDomainProject = property
            .GetSourceFiles()
            .Any(sourceFile => sourceFile.GetProject()?.Name == domainProjectName);

        if (!isInDomainProject) return;

        if (assignmentExpression.Dest is not IReferenceExpression reference) return;

        var range = reference.GetDocumentRange();
        if (!range.IsValid()) return;

        consumer.AddHighlighting
        (
            new PropertyWarning
            (
                reference,
                range,
                $"{Resources.PluginName}: {Resources.PublicPropertySetterWarning}"
            )
        );
    }
}