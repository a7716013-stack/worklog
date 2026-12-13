using System.Text.Json;
using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
public static class Phase4W2Commands
{
    public static int Run(string[] args)
    {
        using var cancellation=new CancellationTokenSource(TimeSpan.FromMinutes(30));
        ConsoleCancelEventHandler handler=(_,e)=>{e.Cancel=true;cancellation.Cancel();};Console.CancelKeyPress+=handler;
        try {
            TrustedResearchOperator Operator() {
                var path=Environment.GetEnvironmentVariable("WORKLOG_RESEARCH_TRUST");
                if(string.IsNullOrWhiteSpace(path))throw new InvalidOperationException("TRUSTED_HOST_CONFIGURATION_REQUIRED");
                return new(path,TimeProvider.System);
            }
            T Read<T>(string path)=>JsonSerializer.Deserialize<T>(File.ReadAllText(path))??throw new InvalidDataException("REQUEST_REQUIRED");
            void Save<T>(string path,T value){using var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);JsonSerializer.Serialize(stream,value);stream.Flush(true);}
            if(args.Length==4&&args[0]=="--phase4w2-reserve") {Save(args[3],Operator().Reserve(Read<HoldoutScope>(args[1]),Read<IndependentResearchGrant>(args[2]),cancellation.Token));return 0;}
            if(args.Length==3&&args[0]=="--phase4w2-replay") {Console.WriteLine(Operator().Replay(args[1],Guid.Parse(args[2]),cancellation.Token).Digest);return 0;}
            if(args.Length==6&&args[0]=="--phase4w2-freeze") {Save(args[5],Operator().Freeze(args[1],Guid.Parse(args[2]),args[3],Read<IndependentResearchGrant>(args[4])));return 0;}
            if(args.Length==4&&args[0]=="--phase4w2-oos") {Console.WriteLine(Operator().ExecuteOos(args[1],Read<ControlledModelFreeze>(args[2]),Read<IndependentResearchGrant>(args[3]),cancellation.Token).Digest);return 0;}
            if(args.Length==2&&args[0]=="--phase4w2-check-policy") {
                TradeSamplePolicyFloor.RequirePolicyFloor(JsonSerializer.Deserialize<TradeSamplePolicy>(File.ReadAllText(args[1]))??throw new InvalidDataException("POLICY_REQUIRED"));
                Console.WriteLine("POLICY_ACCEPTED_NOT_RESEARCH_VALIDATED");return 0;
            }
            if(args.Length==3&&args[0]=="--phase4w2-verify") {
                Console.WriteLine(new ControlledResearchStore(args[1]).Read(Guid.Parse(args[2])).Report.Digest);return 0;
            }
            if(args.Length==3&&args[0]=="--phase4w2-run") {
                var request=JsonSerializer.Deserialize<ControlledResearchRequest>(File.ReadAllText(args[1]))??throw new InvalidDataException("REQUEST_REQUIRED");
                TradeSamplePolicyFloor.RequirePolicyFloor(request.Protocol.Samples);
                var result=Operator().Execute(request,args[2],cancellation.Token);
                Console.WriteLine($"{result.RunId} {result.Status} {result.Digest}; CandidatePrimary=DENIED_NOT_PROMOTED");return 0;
            }
            Console.Error.WriteLine("--phase4w2-check-policy <policy> | --phase4w2-run <request> <root> | --phase4w2-verify/--phase4w2-replay <root> <run-id> | --phase4w2-reserve <scope> <review> <receipt> | --phase4w2-freeze <root> <run-id> <weight-id> <review> <receipt> | --phase4w2-oos <root> <freeze> <consent>");return 2;
        }catch(OperationCanceledException){Console.Error.WriteLine("CANCELLED_OR_30_MINUTE_TIMEOUT");return 130;}
        catch(Exception e)when(e is ArgumentException or IOException or InvalidDataException or InvalidOperationException or JsonException or System.Security.Cryptography.CryptographicException){Console.Error.WriteLine(e is IOException?"CONTROLLED_RESEARCH_IO_ERROR":e.Message);return 1;}
        finally{Console.CancelKeyPress-=handler;}
    }
}
