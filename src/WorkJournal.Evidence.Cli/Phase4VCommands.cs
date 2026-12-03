using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.HistoricalResearch;
public static class Phase4VCommands
{
    public static int Run(string[] args) {
        try {
            if(args.Length==4&&args[0]=="--phase4v-fixture") {
                var input=Phase4VFixture.Create(args[2],args[3]);var report=new ComponentResearchStore(args[1]).Execute(input);
                Console.WriteLine($"{report.RunId} {report.OutputDigest} {report.EvidenceClass} attempts={report.Attempts.Length}");return 0;
            }
            if(args.Length==3&&args[0]=="--phase4v-run") {
                var input=HistoricalDatasetStore.Read<ComponentResearchRequest>(args[1]);
                // Real execution requires an in-process current ComponentResearchAuthorization; a JSON flag is never authority.
                Console.WriteLine(new ComponentResearchStore(args[2]).Execute(input).OutputDigest);return 0;
            }
            if(args.Length==3&&args[0]=="--phase4v-replay") {
                Console.WriteLine("REPLAY_MATCH "+new ComponentResearchStore(args[1]).Replay(Guid.Parse(args[2])).OutputDigest);return 0;
            }
            Console.Error.WriteLine("--phase4v-fixture <store> <code-sha> <tree-digest> | --phase4v-run <request.json> <store> | --phase4v-replay <store> <run-id>");return 2;
        } catch(Exception e) when(e is ArgumentException or IOException or InvalidOperationException or System.Text.Json.JsonException) {Console.Error.WriteLine(e.Message);return 1;}
    }
}
