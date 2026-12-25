using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Services.Tasks.Tests.Helpers;
using Services.Tasks.TaskTypes;
using Services.Tasks.WorkerLogic;

namespace Services.Tasks.Tests.WorkerLogic;

public class TaskWorkerTests
{
    [Fact]
    public async Task RunAsync_PicksUpQueuedTask_AndUpdatesRuntimeState()
    {
        TaskQueue queue = new();
        TestRunOnceTask task = TestTask.Create<TestRunOnceTask>();
        await queue.AddTaskToQueue(task, CancellationToken.None);

        IServiceProvider services = new ServiceCollection().BuildServiceProvider();
        WorkerRuntimeState state = new(Guid.CreateVersion7());
        TaskWorker worker = new(Guid.CreateVersion7(), queue, services, state, AlwaysEnabledNoOpLogger.Instance);

        using CancellationTokenSource cts = new();
        Task runLoop = worker.RunAsync(cts.Token);

        await AsyncAssert.WaitUntil(() => task.Status == TaskState.Completed, TimeSpan.FromSeconds(5));

        Assert.Equal(TaskState.Completed, task.Status);
        Assert.Equal(WorkerStatus.Idle, state.Status);
        Assert.NotEmpty(task.LogEntries);

        cts.Cancel();
        await runLoop;
    }

    [Fact]
    public async Task RunAsync_RetireRequested_DoesNotAbortInFlightTask()
    {
        TaskQueue queue = new();
        SlowTestTask task = new();
        await queue.AddTaskToQueue(task, CancellationToken.None);

        IServiceProvider services = new ServiceCollection().BuildServiceProvider();
        WorkerRuntimeState state = new(Guid.CreateVersion7());
        TaskWorker worker = new(Guid.CreateVersion7(), queue, services, state, NoOpLogger.Instance);

        Task runLoop = worker.RunAsync(CancellationToken.None);

        await AsyncAssert.WaitUntil(() => task.Status == TaskState.Running, TimeSpan.FromSeconds(5));

        // Ask the worker to retire while it is still executing the Task - retirement must not abort it.
        worker.RetireRequested = true;

        await AsyncAssert.WaitUntil(() => task.Status == TaskState.Completed, TimeSpan.FromSeconds(5));
        await runLoop;

        Assert.Equal(TaskState.Completed, task.Status);
        Assert.Equal(WorkerStatus.Retiring, state.Status);
    }

    [Fact]
    public async Task RunAsync_TimeoutInTask_LogsItAndExtensionMessagesToTheTask_AndFreesTheWorker()
    {
        TaskQueue queue = new();
        TimingOutTestTask task = new();
        await queue.AddTaskToQueue(task, CancellationToken.None);

        IServiceProvider services = new ServiceCollection().BuildServiceProvider();
        WorkerRuntimeState state = new(Guid.CreateVersion7());
        TaskWorker worker = new(Guid.CreateVersion7(), queue, services, state, AlwaysEnabledNoOpLogger.Instance);

        using CancellationTokenSource cts = new();
        Task runLoop = worker.RunAsync(cts.Token);

        await AsyncAssert.WaitUntil(() => task.Status == TaskState.Failed && state.Status == WorkerStatus.Idle,
            TimeSpan.FromSeconds(5));

        Assert.Contains(task.LogEntries, e => e.Level == LogLevel.Warning && e.Message == "from an extension");
        Assert.Contains(task.LogEntries, e => e.Level == LogLevel.Error && e.Message.Contains("request timed out"));

        cts.Cancel();
        await runLoop;
    }

    private sealed class TimingOutTestTask() : RunOnceTask(Guid.CreateVersion7())
    {
        protected override Task RunAsync(IServiceScope scope, ILogger logger, CancellationToken stoppingToken)
        {
            global::Extensions.ExtensionLog.Logger.LogWarning("from an extension");
            // What HttpClient throws when its own timeout elapses.
            throw new TaskCanceledException("request timed out");
        }

        protected override void RefreshScope(IServiceScope scope)
        {
        }
    }

    private sealed class SlowTestTask() : RunOnceTask(Guid.CreateVersion7())
    {
        protected override async Task RunAsync(IServiceScope scope, ILogger logger, CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(300), stoppingToken);
        }

        protected override void RefreshScope(IServiceScope scope)
        {
        }
    }
}
