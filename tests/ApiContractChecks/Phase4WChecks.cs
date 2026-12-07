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
using WorkJournal.Application.Research;
using WorkJournal.Web.Services.Research;
public static class Phase4WApiChecks
{
    public static async Task Run(Action<bool,string> check)
    {
        var root=Path.Combine(Path.GetTempPath(),"Phase4WApi_"+Guid.NewGuid().ToString("N"));var input=Scenario.Create();
        new ModelResearchStore(root).Execute(input);
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Research4W:Root"]=root}).Build();
        await using var app=ApiHost.Build(["--environment","Development","--StrategyCenter:Enabled","false","--RadarTracking:SchedulerEnabled","false","--InvestmentInsights:SchedulerEnabled","false"],b=>{
            b.WebHost.UseTestServer();b.Logging.ClearProviders();b.Services.AddSingleton(new ModelResearchReadService(config));
            b.Services.AddAuthentication(o=>{o.DefaultAuthenticateScheme="phase4w";o.DefaultChallengeScheme="phase4w";o.DefaultForbidScheme="phase4w";})
                .AddScheme<AuthenticationSchemeOptions,TestAuth>("phase4w",_=>{});
        });
        await app.StartAsync();using var http=app.GetTestClient();http.BaseAddress=new Uri("https://localhost");
        const string path="/api/v1/research/model-runs";
        check((await http.GetAsync(path+"/overview")).StatusCode==HttpStatusCode.Unauthorized,"4W anonymous denied");
        http.DefaultRequestHeaders.Add("X-Test-User","alice");check((await http.GetAsync(path+"/overview")).StatusCode==HttpStatusCode.Forbidden,"4W ordinary member denied");
        http.DefaultRequestHeaders.Add("X-Test-Role","Administrator");
        var before=Directory.GetFiles(root,"*",SearchOption.AllDirectories).ToDictionary(p=>p,p=>ResearchMath.Digest(File.ReadAllText(p)));
        var overview=await http.GetAsync(path+"/overview");check(overview.IsSuccessStatusCode&&overview.Headers.CacheControl?.NoStore==true,"4W no-store administrator overview");
        foreach(var route in new[]{"diagnostics","weights","backtests","equity","trades","folds","regimes","thresholds","comparison"}) {
            var response=await http.GetAsync($"{path}/{input.RunId}/{route}?pageSize=1");var content=await response.Content.ReadAsStringAsync();
            var data=JsonNode.Parse(content)!;
            check(response.IsSuccessStatusCode&&data["items"]!.AsArray().Count<=1&&data["pageSize"]!.GetValue<int>()==1,"4W bounded stored "+route);
            check(!content.Contains(root),"4W no internal path "+route);
        }
        check((await http.GetAsync($"{path}/{input.RunId}/oos")).IsSuccessStatusCode,"4W OOS read without execution");
        check((await http.GetAsync($"{path}/{input.RunId}/selection")).IsSuccessStatusCode,"4W selection read");
        check((await http.GetAsync(path+"?pageSize=201")).StatusCode==HttpStatusCode.BadRequest,"4W page size bound");
        check((await http.GetAsync(path+"?page=0")).StatusCode==HttpStatusCode.BadRequest,"4W page lower bound");
        check((await http.GetAsync(path+"/invalid/weights")).StatusCode==HttpStatusCode.BadRequest,"4W malformed id");
        check((await http.GetAsync(path+"/"+Guid.NewGuid()+"/weights")).StatusCode==HttpStatusCode.NotFound,"4W missing id");
        check((await http.PostAsync(path,new StringContent("{}"))).StatusCode==HttpStatusCode.MethodNotAllowed,"4W no execute HTTP");
        check(before.Count==Directory.GetFiles(root,"*",SearchOption.AllDirectories).Length&&before.All(p=>ResearchMath.Digest(File.ReadAllText(p.Key))==p.Value),"4W all GETs leave evidence unchanged");
        File.AppendAllText(Path.Combine(root,input.RunId.ToString("N"),"report.json")," ");
        var bad=await http.GetAsync(path+"/overview");var body=await bad.Content.ReadAsStringAsync();
        check(bad.StatusCode==HttpStatusCode.ServiceUnavailable&&body.Contains("DATA_NOT_READY")&&!body.Contains(root),"4W sanitized corruption response");
        var spec=WorkJournal.Api.OpenApi.ApiDocument.Create();
        check(spec["paths"]?[path+"/{id}/weights"]?["get"] is not null,"4W OpenAPI additive routes");
        check(spec["components"]?["schemas"]?["PerformanceReport"]?["properties"]?["metrics"]?["additionalProperties"] is not null,"4W OpenAPI metric map");
        check(spec["components"]?["schemas"]?["TradeLedgerEntry"]?["properties"]?["filledShares"]?["format"]?.GetValue<string>()=="int64","4W OpenAPI shares numeric");
        await app.StopAsync();
    }
}
