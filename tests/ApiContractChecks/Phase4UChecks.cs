using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WorkJournal.Api;
using WorkJournal.Api.Services;
using WorkJournal.Application.Scoring;
using WorkJournal.Web.Services.Research;

public static class Phase4UApiChecks
{
    public static async Task Run(Action<bool,string> check)
    {
        var root=Path.Combine(Path.GetTempPath(),"WorkJournalPhase4UApi_"+Guid.NewGuid().ToString("N"));
        var fixture=Phase4USyntheticFixture.Create();var d=fixture.Build.Snapshots[0].Data;
        var source=ScoringDataset.Synthetic(d,fixture.Research.Parameters);
        var input=new ScoringRunInput(Guid.NewGuid(),DateTimeOffset.UtcNow,new string('a',40),ResearchMath.Digest("API synthetic source"),"Synthetic",d,fixture.Research.Parameters,"Shadow");
        var store=new ScoringRunStore(root);store.Execute(input,source,true,true);
        var readConfig=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["LocalGuest:Validated"]="true",["LocalGuest:ResearchPreview"]="true",["Scoring:ResearchEnabled"]="true",
            ["ConnectionStrings:JournalDatabase"]=@"Server=.\SQLEXPRESS;Database=WorkJournal_LocalGuest_333;Integrated Security=True",
            ["Scoring:SnapshotRoot"]=root
        }).Build();
        await using var app=ApiHost.Build(["--environment","Development","--StrategyCenter:Enabled","false","--RadarTracking:SchedulerEnabled","false","--InvestmentInsights:SchedulerEnabled","false","--Scoring:ResearchEnabled","true"],b=>{
            b.WebHost.UseTestServer();b.Logging.ClearProviders();
            b.Services.AddSingleton(new ScoringExecutionReadService(readConfig));
            b.Services.AddAuthentication(o=>{o.DefaultAuthenticateScheme="phase4u";o.DefaultChallengeScheme="phase4u";o.DefaultForbidScheme="phase4u";}).AddScheme<AuthenticationSchemeOptions,TestAuth>("phase4u",_=>{});
        });
        await app.StartAsync();using var http=app.GetTestClient();http.BaseAddress=new Uri("https://localhost");
        const string path="/api/v1/scoring/execution";
        check((await http.GetAsync(path+"/snapshots")).StatusCode==HttpStatusCode.Unauthorized,"4U anonymous read denied");
        http.DefaultRequestHeaders.Add("X-Test-User","alice");
        check((await http.GetAsync(path+"/snapshots")).StatusCode==HttpStatusCode.Forbidden,"4U member research denied");
        http.DefaultRequestHeaders.Add("X-Test-Role","Administrator");
        var before=Directory.GetFiles(root,"*",SearchOption.AllDirectories).ToDictionary(p=>p,p=>ResearchMath.Digest(File.ReadAllText(p)));
        var response=await http.GetAsync(path+"/snapshots?pageSize=1");var text=await response.Content.ReadAsStringAsync();var data=JsonNode.Parse(text)!;
        check(response.IsSuccessStatusCode&&response.Headers.CacheControl?.NoStore==true&&data["totalCount"]!.GetValue<int>()==1,"4U real controller reads computed immutable snapshot no-store");
        check(!text.Contains(root)&&!text.Contains("bodyBase64",StringComparison.OrdinalIgnoreCase)&&!text.Contains("connectionString",StringComparison.OrdinalIgnoreCase),"4U transport excludes raw/private data");
        var rows=JsonNode.Parse(await http.GetStringAsync(path+$"/comparisons/{input.RunId}?pageSize=2&page=2"))!;
        check(rows["items"]!.AsArray().Count==2&&rows["totalCount"]!.GetValue<int>()==12,"4U bounded comparison pagination");
        check(rows["items"]![0]!["scores"]!["candidate"]!["featureTrace"]!.AsArray().Count==19,"4U API contains actual 19-feature trace");
        check((await http.GetAsync(path+"/snapshots?pageSize=201")).StatusCode==HttpStatusCode.BadRequest,"4U excessive page size rejected");
        check((await http.GetAsync(path+"/snapshots?page=0")).StatusCode==HttpStatusCode.BadRequest,"4U invalid page rejected");
        check((await http.GetAsync(path+"/rankings/invalid")).StatusCode==HttpStatusCode.BadRequest,"4U malformed run ID rejected");
        check((await http.GetAsync(path+"/rankings/"+Guid.NewGuid())).StatusCode==HttpStatusCode.NotFound,"4U missing run sanitized 404");
        var actual=JsonNode.Parse(await http.GetStringAsync($"/api/v1/scoring/readiness?mode=Preview&runId={input.RunId}&instrumentId={d.UniverseMembers[0]}"))!;
        check(actual["candidate"]!["totalScore"] is not null&&actual["mode"]!.GetValue<string>()=="Preview","4U readiness reads actual selected score");
        check((await http.GetAsync($"/api/v1/scoring/readiness?mode=CandidatePrimary&runId={input.RunId}&instrumentId={d.UniverseMembers[0]}")).StatusCode==HttpStatusCode.Conflict,"4U selected run cannot activate CandidatePrimary");
        check((await http.PostAsync(path+"/snapshots",new StringContent("{}"))).StatusCode==HttpStatusCode.MethodNotAllowed,"4U no HTTP execution or approval writes");
        check(before.All(p=>File.Exists(p.Key)&&ResearchMath.Digest(File.ReadAllText(p.Key))==p.Value)&&before.Count==Directory.GetFiles(root,"*",SearchOption.AllDirectories).Length,"4U GET leaves all persisted files unchanged");
        var file=Path.Combine(root,input.RunId.ToString("N"),"snapshot.json");var original=File.ReadAllText(file);
        try {
            File.WriteAllText(file,original.Replace("3.3.3","3.3.4"));
            var bad=await http.GetAsync(path+"/snapshots");var body=await bad.Content.ReadAsStringAsync();
            check(bad.StatusCode==HttpStatusCode.ServiceUnavailable&&!body.Contains(root)&&body.Contains("DATA_NOT_READY"),"4U tampered archive fails closed sanitized 503");
        }finally{File.WriteAllText(file,original);}
        readConfig["Scoring:ResearchEnabled"]="false";
        check(JsonNode.Parse(await http.GetStringAsync(path+"/snapshots"))!["totalCount"]!.GetValue<int>()==0,"4U disabled research cannot expose saved scores");
        readConfig["Scoring:ResearchEnabled"]="true";
        app.Configuration["Api:RateLimits:ReadPolicy:PermitLimit"]="1";app.Configuration["Api:RateLimits:ReadPolicy:WindowSeconds"]="60";
        http.DefaultRequestHeaders.Remove("X-Test-User");http.DefaultRequestHeaders.Add("X-Test-User","rate-probe");
        await http.GetAsync(path+"/snapshots");
        check((await http.GetAsync(path+"/snapshots")).StatusCode==HttpStatusCode.TooManyRequests,"4U configured read limiter enforced");
        var spec=WorkJournal.Api.OpenApi.ApiDocument.Create();
        check(spec["paths"]?[path+"/comparisons/{runId}"]?["get"] is not null&&spec["components"]?["schemas"]?["RankingSummary"] is not null,"4U OpenAPI includes actual DTOs and routes");
        await app.StopAsync();
    }
}
