using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.HistoricalResearch;
public static class Phase4WCommands
{
    public static int Run(string[] args)
    {
        using var cancellation=new CancellationTokenSource(TimeSpan.FromMinutes(30));
        ConsoleCancelEventHandler handler=(_,e)=>{e.Cancel=true;cancellation.Cancel();};Console.CancelKeyPress+=handler;
        try {
            if(args.Length==4&&args[0]=="--phase4w-fixture") {
                Console.WriteLine("Generating synthetic OHLCV/flows; calculating locked Candidate-v1 components...");
                var input=Phase4WFixture.Create(args[2],args[3],cancellation.Token);
                var priorRoot=Path.Combine("artifacts","phase4v-runtime");
                if(Directory.Exists(priorRoot)) {
                    var prior=new ComponentResearchStore(priorRoot).Read(ComponentResearchEngine.Id("phase4v-synthetic-run"));
                    input=input with{Diagnostics=CalibrationDiagnostics.Read(prior.Report)};
                }
                Console.WriteLine($"Observations={input.Observations.Length}; executing registered searches and portfolios...");
                var report=new ModelResearchStore(args[1]).Execute(input,cancellationToken:cancellation.Token);
                Console.WriteLine($"{report.RunId} {report.OutputDigest} {report.EvidenceClass} folds={report.Folds.Length} candidates={report.Folds.Sum(f=>f.Candidates.Length)}");return 0;
            }
            if(args.Length==3&&args[0]=="--phase4w-run") {
                Console.WriteLine(new ModelResearchStore(args[2]).Execute(HistoricalDatasetStore.Read<ModelResearchInput>(args[1]),cancellationToken:cancellation.Token).OutputDigest);return 0;
            }
            if(args.Length==3&&args[0]=="--phase4w-replay") {
                Console.WriteLine("REPLAY_MATCH "+new ModelResearchStore(args[1]).Replay(Guid.Parse(args[2]),cancellationToken:cancellation.Token).OutputDigest);return 0;
            }
            if(args.Length==4&&args[0]=="--phase4w-synthetic-oos") {
                var saved=new ModelResearchStore(args[1]).Read(Guid.Parse(args[2]));
                if(saved.Input.EvidenceClass!="Synthetic")throw new InvalidOperationException("CLI_SYNTHETIC_ONLY");
                var winning=ModelResearchAnalysis.Compare(saved.Report).First(c=>c.Status=="COMPARABLE_ALL_FOLDS");
                var selected=saved.Report.Folds.SelectMany(f=>f.Candidates).First(c=>c.Weights.Id==winning.WeightSetId);
                var oosStart=saved.Report.Partitions.IndependentOos!.Start;
                var frozen=ModelRegistry.Freeze(saved.Input,saved.Report,selected.Id,new DateTimeOffset(oosStart.AddDays(-1).ToDateTime(TimeOnly.MinValue),TimeSpan.Zero),
                    "Synthetic rehearsal only: highest preregistered development quality; no real selection eligibility",true);
                var result=new IndependentOosService(args[3]).Execute(saved.Input,saved.Report,frozen,(i,f)=>{if(i.EvidenceClass!="Synthetic"||f.EvidenceClass!="Synthetic")throw new InvalidOperationException("SYNTHETIC_ONLY");});
                Console.WriteLine(result.Status+" "+result.Digest);return 0;
            }
            Console.Error.WriteLine("--phase4w-fixture <store> <code-sha> <tree-digest> | --phase4w-run <request.json> <store> | --phase4w-replay <store> <id> | --phase4w-synthetic-oos <store> <id> <oos-store>");return 2;
        }catch(OperationCanceledException){Console.Error.WriteLine("RESEARCH_CANCELLED_OR_30_MINUTE_TIMEOUT");return 130;}
        catch(Exception e)when(e is ArgumentException or IOException or InvalidOperationException or System.Text.Json.JsonException){Console.Error.WriteLine(e.Message);return 1;}
        finally{Console.CancelKeyPress-=handler;}
    }
}
