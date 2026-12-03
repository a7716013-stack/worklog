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
public static class Phase4VApiChecks
{
    public static async Task Run(Action<bool,string> check)
    {
        var root=Path.Combine(Path.GetTempPath(),"WorkJournalPhase4VApi_"+Guid.NewGuid().ToString("N"));
        var input=Phase4VFixture.Create(new string('a',40),ResearchMath.Digest("API fixture"));
        input=input with{Plan=input.Plan with{Variants=[input.Plan.Variants[0]]}};
        var report=new ComponentResearchStore(root).Execute(input);
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["Research4V:Root"]=root}).Build();
        await using var app=ApiHost.Build(["--environment","Development","--StrategyCenter:Enabled","false","--RadarTracking:SchedulerEnabled","false","--InvestmentInsights:SchedulerEnabled","false"],b=>{
            b.WebHost.UseTestServer();b.Logging.ClearProviders();b.Services.AddSingleton(new ComponentResearchReadService(config));
            b.Services.AddAuthentication(o=>{o.DefaultAuthenticateScheme="phase4v";o.DefaultChallengeScheme="phase4v";o.DefaultForbidScheme="phase4v";}).AddScheme<AuthenticationSchemeOptions,TestAuth>("phase4v",_=>{});
        });
        await app.StartAsync();using var http=app.GetTestClient();http.BaseAddress=new Uri("https://localhost");
        const string path="/api/v1/research/component-runs";
        check((await http.GetAsync(path+"/overview")).StatusCode==HttpStatusCode.Unauthorized,"4V anonymous denied");
        http.DefaultRequestHeaders.Add("X-Test-User","alice");check((await http.GetAsync(path+"/overview")).StatusCode==HttpStatusCode.Forbidden,"4V member denied");
        http.DefaultRequestHeaders.Add("X-Test-Role","Administrator");
        var before=Directory.GetFiles(root,"*",SearchOption.AllDirectories).ToDictionary(p=>p,p=>ResearchMath.Digest(File.ReadAllText(p)));
        var overview=await http.GetAsync(path+"/overview");var text=await overview.Content.ReadAsStringAsync();
        check(overview.IsSuccessStatusCode&&overview.Headers.CacheControl?.NoStore==true&&text.Contains("SYNTHETIC_ENGINEERING_COMPLETED"),"4V actual stored result no-store");
        check(!text.Contains(root)&&!text.Contains("connectionString",StringComparison.OrdinalIgnoreCase),"4V private paths excluded");
        foreach(var route in new[]{"features","components","calibrations","sensitivity","correlations","candidates"}) {
            var data=JsonNode.Parse(await http.GetStringAsync($"{path}/{input.RunId}/{route}?pageSize=1"))!;
            check(data["items"]!.AsArray().Count==1&&data["totalCount"]!.GetValue<int>()>1,"4V bounded actual "+route);
        }
        var calibration=report.Attempts[0].Calibrations[0];
        check((await http.GetAsync($"{path}/{input.RunId}/calibrations/{calibration.CalibrationRunId}")).IsSuccessStatusCode,"4V frozen parameter detail");
        check((await http.GetAsync(path+"?pageSize=201")).StatusCode==HttpStatusCode.BadRequest,"4V page limit enforced");
        check((await http.GetAsync(path+"?page=0")).StatusCode==HttpStatusCode.BadRequest,"4V invalid page rejected");
        check((await http.GetAsync(path+"/invalid/features")).StatusCode==HttpStatusCode.BadRequest,"4V invalid ID rejected");
        check((await http.GetAsync(path+"/"+Guid.NewGuid()+"/features")).StatusCode==HttpStatusCode.NotFound,"4V absent run 404");
        check((await http.PostAsync(path,new StringContent("{}"))).StatusCode==HttpStatusCode.MethodNotAllowed,"4V HTTP cannot execute research");
        check(before.All(p=>ResearchMath.Digest(File.ReadAllText(p.Key))==p.Value)&&before.Count==Directory.GetFiles(root,"*",SearchOption.AllDirectories).Length,"4V GET does not mutate files");
        var file=Path.Combine(root,input.RunId.ToString("N"),"report.json");File.AppendAllText(file," ");
        var bad=await http.GetAsync(path+"/overview");var body=await bad.Content.ReadAsStringAsync();
        check(bad.StatusCode==HttpStatusCode.ServiceUnavailable&&body.Contains("DATA_NOT_READY")&&!body.Contains(root),"4V corrupt evidence sanitized 503");
        var spec=WorkJournal.Api.OpenApi.ApiDocument.Create();
        check(spec["paths"]?[path+"/{id}/features"]?["get"] is not null,"4V OpenAPI research routes documented");
        await app.StopAsync();
    }
}
