namespace Common.Tests;

/// <summary>
/// Base class of the xUnit test classes. Each project has a matching <c>&lt;Project&gt;.Tests</c> project.
/// <list type="bullet">
/// <item>One test class per component, named after its source file; <c>[Theory]</c> for parameterized cases.</item>
/// <item>Test names: <c>Component_Scenario_ExpectedOutcome</c>.</item>
/// <item>Each test project runs on its own: no fixtures that couple services together.</item>
/// <item>Event handlers: mock <c>IChannel</c>, use an in-memory database, no real RabbitMQ.</item>
/// </list>
/// </summary>
public abstract class TrangaTest
{
    // ReSharper disable once InconsistentNaming
    protected CancellationToken ct { get; init; } = Xunit.TestContext.Current.CancellationToken;
}