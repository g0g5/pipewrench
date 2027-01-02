using Pwmv.Core.Commands;
using Pwmv.Core.Session;

namespace Pwmv.Tests.Session;

public sealed class WorkerLaunchTests
{
    [Fact]
    public async Task OnlyAnOpenThatReachesTransportInvokesTheHostLauncher()
    {
        List<string> launches = [];
        var client = new SessionClient(id =>
        {
            launches.Add(id);
            throw new IOException("Simulated launch failure");
        });
        var state = await client.Run(new("state", "missing"), default);
        Assert.Equal("session_not_found", state.Data["code"]!.GetValue<string>());
        var open = new Command("open", Model: new("demo.mdl"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Run(open, new(true)));
        Assert.Empty(launches);

        var result = await client.Run(open, default);
        Assert.True(Registration.ValidId(Assert.Single(launches)));
        Assert.Equal("session_lost", result.Data["code"]!.GetValue<string>());
        Assert.Equal("connect", result.Data["stage"]!.GetValue<string>());
        Assert.Contains("Simulated launch failure", result.Data["error"]!.GetValue<string>());
    }
}
