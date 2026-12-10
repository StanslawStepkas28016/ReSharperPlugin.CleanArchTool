using JetBrains.ProjectModel;
using JetBrains.ReSharper.Feature.Services.Daemon;
using JetBrains.ReSharper.Psi.CSharp.Tree;
using JetBrains.ReSharper.Psi.Tree;
using ReSharperPlugin.CleanArchTool.Settings;
using ReSharperPlugin.CleanArchTool.Warnings;

namespace ReSharperPlugin.CleanArchTool.Analyzers;

/// <summary>
///     Responsible for finding concrete classes that are injected into controllers, services and repositories.
/// </summary>
[ElementProblemAnalyzer
(
    typeof(IConstructorDeclaration),
    HighlightingTypes =
        [typeof(ParameterDeclarationWarning)]
)]
public class PreventConcreteDependencyAnalyzer : ElementProblemAnalyzer<IConstructorDeclaration>
{
    protected override void Run(
        IConstructorDeclaration constructorDeclaration,
        ElementProblemAnalyzerData data,
        IHighlightingConsumer consumer
    )
    {
        var settings = constructorDeclaration
            .GetSolution()
            .GetComponent<CleanArchToolSettingsStore>()
            .GetSettings();

        if (!settings.PreventConcreteDependencyEnabled) return;

        if (constructorDeclaration.IsStatic || !DependencyAbstractionFinder.IsInjectionTarget(constructorDeclaration))
            return;

        foreach (var parameter in constructorDeclaration.ParameterDeclarations)
        {
            var concreteClass = DependencyAbstractionFinder.GetConcreteClass(parameter);
            if (concreteClass == null) continue;

            var range = parameter.TypeUsage?.GetDocumentRange();
            if (range == null || !range.Value.IsValid()) continue;

            consumer.AddHighlighting
            (
                new ParameterDeclarationWarning
                (
                    parameter,
                    range.Value,
                    $"{Resources.PluginName}: {Resources.ConcreteDependencyWarning}"
                )
            );
        }
    }
}
