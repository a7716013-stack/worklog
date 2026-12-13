using System.Net;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WorkJournal.Api;
using WorkJournal.Api.Services;
using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.Research;
using WorkJournal.Web.Services.HistoricalResearch;
public static class Phase4W1ApiChecks
{
    public static async Task Run(Action<bool,string> check)
    {
        var root=Path.Combine(Path.GetTempPath(),"Phase4W1Api_"+Guid.NewGuid().ToString("N"));var input=Scenario.Create();
        var report=new ModelResearchStore(root).Execute(input);var oosRoot=root+"-oos";var newRoot=root+"-hardening";
        var candidate=report.Folds.SelectMany(f=>f.Candidates).First();
        var frozen=ModelRegistry.Freeze(input,report,candidate.Id,new DateTimeOffset(report.Partitions.IndependentOos!.Start.AddDays(-1).ToDateTime(TimeOnly.MinValue),TimeSpan.Zero),"Synthetic API transport fixture",true);
        var oos=new IndependentOosService(oosRoot).Execute(input,report,frozen,(_,_)=>{});
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Research4W:Root"]=root,["Research4W:OosRoot"]=oosRoot,["Research4W1:Root"]=newRoot}).Build();
        var original=new ModelResearchReadService(config);
        await using var app=ApiHost.Build(["--environment","Development","--StrategyCenter:Enabled","false","--RadarTracking:SchedulerEnabled","false","--InvestmentInsights:SchedulerEnabled","false"],b=>{
            b.WebHost.UseTestServer();b.Logging.ClearProviders();b.Services.AddSingleton(original);b.Services.AddSingleton(new HardeningReadService(config,original));
            b.Services.AddSingleton(new ControlledResearchReadService(config,original,new HardeningReadService(config,original)));
            b.Services.AddAuthentication(o=>{o.DefaultAuthenticateScheme="phase4w1";o.DefaultChallengeScheme="phase4w1";o.DefaultForbidScheme="phase4w1";})
                .AddScheme<AuthenticationSchemeOptions,TestAuth>("phase4w1",_=>{});
        });
        await app.StartAsync();using var http=app.GetTestClient();http.BaseAddress=new Uri("https://localhost");
        string prefix="/api/v1/research/model-runs/"+input.RunId+"/";
        var routes=new[]{"execution-funnel","score-distribution","rejections","weight-stability","boundary-sensitivity","rebalance","risk-exposure","cost-stress","corporate-actions","champion-challenger","promotion-readiness"};
        foreach(var route in routes)check((await http.GetAsync(prefix+route)).StatusCode==HttpStatusCode.Unauthorized,"4W1 anonymous denied "+route);
        http.DefaultRequestHeaders.Add("X-Test-User","alice");
        foreach(var route in routes)check((await http.GetAsync(prefix+route)).StatusCode==HttpStatusCode.Forbidden,"4W1 member denied "+route);
        http.DefaultRequestHeaders.Add("X-Test-Role","Administrator");
        var unavailable=JsonNode.Parse(await http.GetStringAsync(prefix+"hardening"))!;
        check(unavailable["status"]!.GetValue<string>()=="NOT_AVAILABLE","4W1 historical missing extension explicit");
        check((await http.GetAsync(prefix+"rebalance")).StatusCode==HttpStatusCode.NotFound,"4W1 missing extension no fabricated results");
        var protocol=new HardeningProtocol("API-fixture",DateTimeOffset.UnixEpoch,DateTimeOffset.UnixEpoch.AddDays(1),new(),new(),new(),new(),[.5m,1,1.5m,2,3]);
        var sessions=input.Sessions.Take(70).ToArray();var signals=input.Observations.Where(r=>sessions.Contains(r.Date)).Select(r=>new ModelSignal(r.Date,r.Instrument,90,1,true,r.AvailableAt)).ToArray();
        var sectors=input.Bars.Select(b=>b.Instrument).Distinct().Select((s,i)=>new InstrumentSector(s,"sector"+(i%4),input.Sessions[0],input.Sessions[^1],DateTimeOffset.UnixEpoch)).ToArray();
        var archive=CorporateActionValidation.Create("Synthetic",[]);
        var portfolio=ResearchPortfolio.Run(input.Strategy,input.Costs,sessions,input.Bars,signals,protocol,archive,sectors);
        var funnel=ExecutionFunnel.DiagnoseV2("API-fixture",input.DatasetSnapshotId,signals,portfolio,70,false);
        var value=new HardeningReport(input.RunId,"3.3.6",input.CodeCommitSha,"Synthetic",report.OutputDigest,oos.Digest,protocol,funnel,new([],[],[],[],"fixture"),portfolio,[],[],[],archive,
            [new("ProviderRights","BLOCKED","Synthetic API fixture only",input.SourceDigest)],"DENIED_NOT_PROMOTED","LOCKED","");
        value=value with{DataReadiness=HardeningDataReadiness.Create(input.CodeCommitSha,DateTimeOffset.UtcNow)};
        value=value with{Digest=ResearchMath.Digest(value)};
        var folder=Path.Combine(newRoot,input.RunId.ToString("N"));Directory.CreateDirectory(folder);
        HistoricalDatasetStore.WriteNew(Path.Combine(folder,"registration.json"),protocol);HistoricalDatasetStore.WriteNew(Path.Combine(folder,"report.json"),value);
        HistoricalDatasetStore.WriteNew(Path.Combine(folder,"manifest.json"),new[]{"registration.json","report.json"}.ToDictionary(f=>f,f=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder,f))))));
        var before=Directory.GetFiles(folder).ToDictionary(p=>p,p=>SHA256.HashData(File.ReadAllBytes(p)));
        foreach(var route in routes) {
            var response=await http.GetAsync(prefix+route+"?pageSize=1");var content=await response.Content.ReadAsStringAsync();var data=JsonNode.Parse(content)!;
            check(response.IsSuccessStatusCode&&data["items"]!.AsArray().Count<=1&&data["pageSize"]!.GetValue<int>()==1,"4W1 paged "+route);
            check(response.Headers.CacheControl?.NoStore==true&&!content.Contains(root),"4W1 no-store sanitized "+route);
        }
        var summary=JsonNode.Parse(await http.GetStringAsync(prefix+"hardening"))!;
        check(summary["candidatePrimary"]!.GetValue<string>()=="DENIED_NOT_PROMOTED"&&summary["phase5"]!.GetValue<string>()=="LOCKED","4W1 no promotion from engineering results");
        check((await http.GetAsync(prefix+"accounting?pageSize=1")).IsSuccessStatusCode,"4W1 daily accounting endpoint");
        var readiness=JsonNode.Parse(await http.GetStringAsync(prefix+"data-readiness"))!;
        check(readiness["rights"]!.AsArray().Count==12&&!readiness["proposal"]!["executionConsent"]!.GetValue<bool>(),"4W1 rights and review proposal no approval");
        check((await http.GetAsync(prefix+"rebalance?pageSize=201")).StatusCode==HttpStatusCode.BadRequest,"4W1 paging bound");
        check((await http.GetAsync("/api/v1/research/model-runs/invalid/rebalance")).StatusCode==HttpStatusCode.BadRequest,"4W1 malformed id");
        check((await http.PostAsync(prefix+"rebalance",new StringContent("{}"))).StatusCode==HttpStatusCode.MethodNotAllowed,"4W1 no HTTP execution or approval");
        check(before.All(p=>p.Value.SequenceEqual(SHA256.HashData(File.ReadAllBytes(p.Key)))),"4W1 GET preserves immutable evidence");
        var controlledRoutes=new[]{"controlled-readiness","source-lineage","rights-evaluation","real-baseline","trade-sample-validity","holdout-governance"};
        foreach(var route in controlledRoutes) {
            var response=await http.GetAsync(prefix+route);var body=await response.Content.ReadAsStringAsync();
            check(response.IsSuccessStatusCode&&response.Headers.CacheControl?.NoStore==true&&!body.Contains(root),"4W2 actual HTTP sanitized no-store "+route);
            check((await http.PostAsync(prefix+route,new StringContent("{}"))).StatusCode==HttpStatusCode.MethodNotAllowed,"4W2 read-only "+route);
            check((await http.GetAsync("/api/v1/research/model-runs/"+Guid.NewGuid()+"/"+route)).StatusCode==HttpStatusCode.NotFound,"4W2 unknown run "+route);
        }
        var controlled=JsonNode.Parse(await http.GetStringAsync(prefix+"controlled-readiness"))!;
        check(controlled["realBaseline"]!.GetValue<string>()=="NOT_RUN"&&controlled["realOos"]!.GetValue<string>()=="NOT_RUN"&&controlled["phase5"]!.GetValue<string>()=="LOCKED","4W2 missing real evidence explicit");
        check(!controlled["limitations"]!["brokerFillValidated"]!.GetValue<bool>()&&!controlled["limitations"]!["fullCovarianceValidated"]!.GetValue<bool>(),"4W2 model limitations transported");
        var rights=JsonNode.Parse(await http.GetStringAsync(prefix+"rights-evaluation"))!["items"]!.AsArray();
        check(rights.Count==4&&rights.All(r=>r!["status"]!.GetValue<string>()=="BLOCKED"),"4W2 four independent current rights dimensions");
        check(JsonNode.Parse(await http.GetStringAsync(prefix+"real-baseline"))!["totalCount"]!.GetValue<int>()==0,"4W2 no fabricated real baseline");
        check((await http.GetAsync(prefix+"trade-sample-validity?pageSize=201")).StatusCode==HttpStatusCode.BadRequest,"4W2 pagination bound");
        http.DefaultRequestHeaders.Remove("X-Test-Role");
        foreach(var route in controlledRoutes)check((await http.GetAsync(prefix+route)).StatusCode==HttpStatusCode.Forbidden,"4W2 member denied "+route);
        http.DefaultRequestHeaders.Remove("X-Test-User");
        foreach(var route in controlledRoutes)check((await http.GetAsync(prefix+route)).StatusCode==HttpStatusCode.Unauthorized,"4W2 anonymous denied "+route);
        http.DefaultRequestHeaders.Add("X-Test-User","alice");http.DefaultRequestHeaders.Add("X-Test-Role","Administrator");
        File.AppendAllText(Path.Combine(folder,"report.json")," ");var bad=await http.GetAsync(prefix+"rebalance");var error=await bad.Content.ReadAsStringAsync();
        check(bad.StatusCode==HttpStatusCode.ServiceUnavailable&&error.Contains("DATA_NOT_READY")&&!error.Contains(root),"4W1 corrupted evidence sanitized fail closed");
        var spec=WorkJournal.Api.OpenApi.ApiDocument.Create();
        foreach(var route in controlledRoutes)check(spec["paths"]?["/api/v1/research/model-runs/{id}/"+route]?["get"] is not null,"4W2 OpenAPI "+route);
        foreach(var route in routes)check(spec["paths"]?["/api/v1/research/model-runs/{id}/"+route]?["get"] is not null,"4W1 OpenAPI "+route);
        check(spec["components"]?["schemas"]?["RebalanceRow"]?["properties"]?["targetShares"]?["format"]?.GetValue<string>()=="int64","4W1 shares int64 schema");
        check(spec["components"]?["schemas"]?["DailyRisk"]?["properties"]?["sectors"]?["additionalProperties"] is not null,"4W1 sector metric dictionary schema");
        await app.StopAsync();
    }
}
