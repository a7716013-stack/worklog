using WorkJournal.Application.Research;
public static class Phase4W1Commands
{
    public static int Run(string[] args)
    {
        using var cancellation=new CancellationTokenSource(TimeSpan.FromMinutes(30));
        ConsoleCancelEventHandler handler=(_,e)=>{e.Cancel=true;cancellation.Cancel();};Console.CancelKeyPress+=handler;
        try {
            if(args.Length==6&&args[0]=="--phase4w1-run") {
                var report=new HardeningResearchStore(args[3]).Execute(args[1],args[2],Guid.Parse(args[4]),args[5],cancellation.Token);
                Console.WriteLine($"{report.RunId} {report.Digest} {report.Rebalance.Status}; original OOS read only");return 0;
            }
            if(args.Length==3&&args[0]=="--phase4w1-verify") {
                Console.WriteLine(new HardeningResearchStore(args[1]).Read(Guid.Parse(args[2])).Digest);return 0;
            }
            if(args.Length==5&&args[0]=="--phase4w1-replay") {
                Console.WriteLine("REPLAY_MATCH "+new HardeningResearchStore(args[3]).Replay(args[1],args[2],Guid.Parse(args[4]),cancellation.Token));return 0;
            }
            Console.Error.WriteLine("--phase4w1-run <source-root> <original-oos-root> <new-root> <run-id> <sha> | --phase4w1-verify <root> <run-id>");return 2;
        }catch(OperationCanceledException){Console.Error.WriteLine("CANCELLED_OR_30_MINUTE_TIMEOUT");return 130;}
        catch(Exception e)when(e is ArgumentException or IOException or InvalidDataException or InvalidOperationException or System.Text.Json.JsonException){Console.Error.WriteLine(e.Message);return 1;}
        finally{Console.CancelKeyPress-=handler;}
    }
}
