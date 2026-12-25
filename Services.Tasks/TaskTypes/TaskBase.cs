using System.Collections.Concurrent;
using System.Diagnostics;
using Extensions;

namespace Services.Tasks.TaskTypes;

/// <summary>
/// A single captured log line emitted while a <see cref="TaskBase"/> executed.
/// </summary>
internal sealed record TaskLogEntry(DateTimeOffset Timestamp, LogLevel Level, string Message);

/// <summary>
/// A Task
/// </summary>
/// <param name="t"><inheritdoc cref="Services.Tasks.TaskTypes.TaskType"/></param>
/// <param name="taskTypeId">A <b>unique</b> (across all <see cref="TaskBase"/>) that identifies what type of Task this is.</param>
internal abstract class TaskBase(TaskType t, Guid taskTypeId) : ITask
{
    /// <summary>
    /// Maximum number of <see cref="TaskLogEntry"/> retained per Task - older entries are dropped once exceeded,
    /// to bound memory growth for long-lived <see cref="PeriodicTask"/> instances that run repeatedly.
    /// </summary>
    internal const int MaxLogEntries = 200;

    public Guid TaskId { get; init; } = Guid.CreateVersion7();

    public int Priority { get; set; } = 0;

    public Guid TaskTypeId { get; init; } = taskTypeId;

    public TaskType TaskType { get; init; } = t;

    public DateTimeOffset? LastRun { get; set; } = null;

    public TaskState Status { get; set; } = TaskState.Pending;

    internal ConcurrentQueue<TaskLogEntry> LogEntries { get; } = new();

    internal void AppendLog(LogLevel level, string message)
    {
        LogEntries.Enqueue(new TaskLogEntry(DateTimeOffset.UtcNow, level, message));
        while (LogEntries.Count > MaxLogEntries)
            LogEntries.TryDequeue(out _);
    }

    /// <summary>
    /// <see cref="TaskTypeId"/>s of Tasks that must reach a terminal <see cref="TaskState"/> (<see cref="TaskState.Completed"/>
    /// or <see cref="TaskState.Failed"/>) for the same correlation key (see <see cref="Services.Tasks.WorkerLogic.TaskDependencyResolver"/>) before
    /// this Task is allowed to run.
    /// </summary>
    internal virtual IReadOnlyCollection<Guid> DependsOnTaskTypeIds { get; } = [];

    /// <summary>
    /// Set by <see cref="RunAsync"/> when it gave up, or left work undone, and has logged why. The Task then ends as
    /// <see cref="TaskState.Failed"/> without an exception.
    /// </summary>
    protected bool HasFailed { private get; set; }

    internal virtual async Task ExecuteAsync(IServiceScope scope, ILogger logger, CancellationToken stoppingToken)
    {
        Status = TaskState.Running;
        long started = Stopwatch.GetTimestamp();
        // Lets extensions report into this Task's log. Scoped to this async flow.
        ExtensionLog.Logger = logger;
        try
        {
            LastRun = DateTimeOffset.UtcNow;
            RefreshScope(scope);
            logger.LogDebug("Task running.");

            // TODO Publish a "TaskRunningEvent"

            HasFailed = false;
            await RunAsync(scope, logger, stoppingToken);
            Status = HasFailed ? TaskState.Failed : TaskState.Completed;
        }
        catch
        {
            Status = TaskState.Failed;
            throw;
        }
        finally
        {
            logger.LogDebug("Task finished with status {Status} after {ElapsedMs:F0} ms.",
                Status, Stopwatch.GetElapsedTime(started).TotalMilliseconds);

            // TODO Publish a "TaskFinishedEvent"
        }
    }

    protected abstract Task RunAsync(IServiceScope scope, ILogger logger, CancellationToken stoppingToken);

    /// <summary>
    /// Get all required Services from the scope.<br />
    /// RefreshScope is called automatically when the Task starts
    /// </summary>
    protected abstract void RefreshScope(IServiceScope scope);

    public override string ToString() => $"{GetType().Name} {TaskId} - {TaskType} {TaskTypeId} - Priority {Priority}";
}

/// <summary>
/// The type of the Task
/// </summary>
public enum TaskType : byte
{
    /// <summary>
    /// <inheritdoc cref="Services.Tasks.TaskTypes.PeriodicTask"/>
    /// </summary>
    PeriodicTask = 0,
    /// <summary>
    /// <inheritdoc cref="Services.Tasks.TaskTypes.RunOnceTask"/>
    /// </summary>
    RunOnceTask = 1
}

/// <summary>
/// The lifecycle state of a <see cref="TaskBase"/> instance.
/// </summary>
public enum TaskState : byte
{
    /// <summary>
    /// Not yet queued; either not due, or blocked on a dependency.
    /// </summary>
    Pending = 0,
    /// <summary>
    /// Due to run, but blocked on an unfinished dependency (see <see cref="TaskBase.DependsOnTaskTypeIds"/>).
    /// </summary>
    Blocked = 1,
    /// <summary>
    /// In the ready queue, waiting for a worker to pick it up.
    /// </summary>
    Queued = 2,
    /// <summary>
    /// Currently executing on a worker.
    /// </summary>
    Running = 3,
    /// <summary>
    /// Finished successfully.
    /// </summary>
    Completed = 4,
    /// <summary>
    /// Threw, or could not do (all of) its work; the Task's log says why.
    /// </summary>
    Failed = 5
}