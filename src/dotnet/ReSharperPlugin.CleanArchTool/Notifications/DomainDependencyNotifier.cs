using System;
using System.Linq;
using JetBrains.Application.Notifications;
using JetBrains.Application.Parts;
using JetBrains.Application.Threading;
using JetBrains.Lifetimes;
using JetBrains.ProjectModel;
using JetBrains.ProjectModel.Tasks;
using JetBrains.Util;
using ReSharperPlugin.CleanArchTool.Settings;

namespace ReSharperPlugin.CleanArchTool;

/// <summary>
///     Tells the user when the Domain layer project references external libraries.
///     Runs once the solution is loaded and again whenever the settings are saved.
/// </summary>
[SolutionComponent(Instantiation.ContainerAsyncAnyThreadSafe)]
public class DomainDependencyNotifier
{
    private static readonly ILogger Logger = JetBrains.Util.Logging.Logger.GetLogger<DomainDependencyNotifier>();

    private readonly Lifetime _lifetime;
    private readonly UserNotifications _notifications;
    private readonly IShellLocks _locks;
    private readonly ISolution _solution;
    private readonly CleanArchToolSettingsStore _settingsStore;

    public DomainDependencyNotifier(
        Lifetime lifetime,
        ISolution solution,
        IShellLocks locks,
        ISolutionLoadTasksScheduler scheduler,
        UserNotifications notifications,
        CleanArchToolSettingsStore settingsStore
    )
    {
        _lifetime = lifetime;
        _solution = solution;
        _locks = locks;
        _notifications = notifications;
        _settingsStore = settingsStore;

        scheduler.EnqueueTask
            (new SolutionLoadTask(typeof(DomainDependencyNotifier), SolutionLoadTaskKinds.Done, Check));
    }

    public void Check()
    {
        _locks.ExecuteWithReadLock(CheckUnderReadLock);
    }

    private void CheckUnderReadLock()
    {
        try
        {
            var settings = _settingsStore.GetSettings();
            if (!settings.PreventDomainExternalLibrariesEnabled) return;

            var domainProjectName = settings.DomainLayerProjectFileName;
            if (string.IsNullOrEmpty(domainProjectName)) return;

            var domainProject = _solution
                .GetAllProjects()
                .FirstOrDefault(project => project.Name == domainProjectName);
            if (domainProject == null) return;

            var libraries = DomainDependencyChecker.FindExternalLibraries(domainProject, settings);
            if (libraries.Count == 0) return;

            _notifications.CreateNotification
            (
                _lifetime,
                NotificationSeverity.WARNING,
                Resources.PluginName,
                string.Format
                    (Resources.DomainExternalLibrariesNotification, domainProjectName, string.Join(", ", libraries))
            );
        }
        catch (Exception e)
        {
            Logger.Warn($"Failed to check Domain dependencies: {e.Message}");
        }
    }
}