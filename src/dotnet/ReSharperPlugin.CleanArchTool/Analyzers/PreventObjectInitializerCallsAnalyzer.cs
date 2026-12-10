using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;
using ReSharperPlugin.CleanArchTool.Settings;
using ReSharperPlugin.CleanArchTool.Warnings;

namespace ReSharperPlugin.CleanArchTool.Analyzers;

/// <summary>
///     Responsible for finding object creations that use an object initializer.
/// </summary>
[ElementProblemAnalyzer
(
    typeof(IObjectCreationExpression),
    HighlightingTypes =
        [typeof(ConstructorInitializerWarning)]
)]
public class PreventObjectInitializerCallsAnalyzer : ElementProblemAnalyzer<IObjectCreationExpression>
{
    protected override void Run(
        IObjectCreationExpression objectCreationExpression,
        ElementProblemAnalyzerData data,
        IHighlightingConsumer consumer
    )
    {
        var settings = objectCreationExpression
            .GetSolution()
            .GetComponent<CleanArchToolSettingsStore>()
            .GetSettings();

        if (!settings.PreventObjectInitializerCallsEnabled) return;

        if (!DirectConstructorFinder.HasObjectInitializer(objectCreationExpression)) return;

        var typeRange = objectCreationExpression.TypeUsage?.GetDocumentRange();
        if (typeRange == null || !typeRange.Value.IsValid()) return;

        consumer.AddHighlighting
        (
            new ConstructorInitializerWarning
            (
                objectCreationExpression,
                typeRange.Value,
                $"{Resources.PluginName}: {Resources.ConstructorInitializerListWarning}"
            )
        );
    }
}