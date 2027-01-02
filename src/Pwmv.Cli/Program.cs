using Pwmv.Cli;
using Pwmv.Core;

using var cancel = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancel.Cancel();
};
return CommandHost.Run(args, ViewerComposition.Create, cancel.Token);
