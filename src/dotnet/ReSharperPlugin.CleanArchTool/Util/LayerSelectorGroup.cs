using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.DataFlow;
using JetBrains.IDE.UI.Extensions;
using JetBrains.Lifetimes;
using JetBrains.Rider.Model.UIAutomation;

namespace ReSharperPlugin.CleanArchTool;

/// <summary>
///     Class responsible for managing clean architecture layer dropdown lists (selectors).
/// </summary>
public sealed class LayerSelectorGroup
{
    private readonly IReadOnlyList<string> _projectNames;
    private readonly List<LayerSelector> _selectors = [];

    public LayerSelectorGroup(
        IEnumerable<string> projectNames
    )
    {
        _projectNames = projectNames
            .Distinct()
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public LayerSelector Add(
        Lifetime lifetime,
        string layerName,
        string savedProjectName
    )
    {
        var selection = new Property<string>(layerName, savedProjectName ?? "");

        var options = new List<string> { "" };
        options.AddRange(_projectNames);

        if (!string.IsNullOrEmpty(selection.Value) &&
            !options.Contains(selection.Value))
        {
            options.Add(selection.Value);
        }

        var comboBox = selection.GetBeComboBox
        (
            lifetime,
            options,
            (_, projectName, _) => Present(projectName)
        );

        var selector = new LayerSelector(layerName, selection, comboBox);
        _selectors.Add(selector);

        return selector;
    }

    // TODO:
    // Project '' assigned to the Presentation layer was not found in the solution. Pick another project or choose (not set).
    public string FindProblem()
    {
        var selected =
            _selectors
                .Where(selector => !string.IsNullOrEmpty(selector.Selection.Value))
                .ToList();

        foreach (var selector in _selectors)
        {
            if (!_projectNames.Contains(selector.Selection.Value))
                return string.Format(Resources.LayerProjectNotFound, selector.Selection.Value, selector.LayerName);

            var duplicate = selected.FirstOrDefault
                (other => other != selector && other.Selection.Value == selector.Selection.Value);

            if (duplicate != null)
                return string.Format
                (
                    Resources.LayerProjectDuplicate,
                    selector.Selection.Value,
                    selector.LayerName,
                    duplicate.LayerName
                );
        }

        return null;
    }

    private string Present(
        string projectName
    )
    {
        if (string.IsNullOrEmpty(projectName)) return Resources.LayerNotSet;

        return _projectNames.Contains
            (projectName)
            ? projectName
            : $"{projectName} {Resources.LayerProjectMissingSuffix}";
    }
}

public sealed class LayerSelector
{
    public LayerSelector(
        string layerName,
        IProperty<string> selection,
        BeComboBox comboBox
    )
    {
        LayerName = layerName;
        Selection = selection;
        ComboBox = comboBox;
    }

    public string LayerName { get; }

    public IProperty<string> Selection { get; }

    public BeComboBox ComboBox { get; }
}