using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using WorkJournal.Application.Scoring;
using WorkJournal.Application.Research;
using WorkJournal.Domain.Scoring;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
public static class Phase4TChecks
{
    public static async Task Run(HttpClient http,Action<bool,string> check)
    {
        var parent=HistoricalDatasetStore.Read<Phase4RReport>("docs/phase4r/OperationsReport-Phase4R.json");
        var sha=new string('a',40);var now=new DateTimeOffset(2026,11,29,0,0,0,TimeSpan.Zero);
        var report=ModelAcceptanceProjection.Create(parent,sha,now);
        check(report.Version=="3.3.2"&&report.SpecificationVersion=="3.3.2"&&report.Digest==ResearchMath.Digest(report with{Digest=""}),"4T delivery version and evidence digest");
        var catalog=CandidateFeatureCatalog.Create(Guid.Empty);
        check(report.Coverage.Length==catalog.Length&&catalog.Length==19&&report.Coverage.Select(x=>x.Feature).SequenceEqual(catalog.Select(x=>x.Code)),"4T feature identity derives from the canonical catalog");
        check(report.Coverage.Select(x=>x.RequiredLookback).SequenceEqual(catalog.Select(x=>x.LookbackDefinition)),"4T horizons are canonical definitions, not invented calibration");
        check(report.Research.Select(x=>x.Weight).SequenceEqual(new[]{25,15,15,20,15,10})&&report.Research.All(x=>x.AvailableWeight==0&&x.Coverage is null),"4T unknown coverage is distinct from zero available weight");
        check(report.Coverage.All(x=>x.ApprovedDatasetReference is null&&x.DatasetStatus=="BLOCKED_BY_DATA"&&x.PitStatus=="BLOCKED"),"4T missing evidence never Available");
        check(report.Coverage.Single(x=>x.Feature=="Risk.ATR").RequiredFields.Contains("High")&&report.Coverage.Single(x=>x.Feature=="RelativeStrength.ExcessReturn").RequiredFields.Contains("BenchmarkClose"),"4T ATR and benchmark dataset requirements");
        check(report.Research.All(x=>x.BaselineStatus=="NOT_RUN"&&x.OosStatus=="NOT_RUN"&&x.PromotionStatus=="NOT_PROMOTED"),"4T six components have no fabricated research");
        check(report.Acceptance.Length==8&&report.Acceptance.Count(x=>x.Status=="VERIFIED")==1&&report.CandidatePrimary=="DENIED_NOT_PROMOTED", "4T formula integrity cannot unlock model acceptance");
        check(report.ProductionEtlGates.SequenceEqual(parent.Production)&&report.SamplePolicy==parent.SamplePolicy&&report.SamplePolicy==SamplePolicy.Phase4I,"4T production eight gates and TrendSample retained");
        check(report.Activation.WindowStatus=="NOT_STARTED"&&!report.Activation.ReplacesExpiredProposal,"4T current candidate window not yet started");
        var expired=ModelAcceptanceProjection.Window(parent.Proposal.Scope,sha,new(2026,12,9,0,0,0,TimeSpan.Zero));
        check(expired.ReplacesExpiredProposal&&expired.CandidateScope.Id!=report.Activation.CandidateScope.Id&&expired.CandidateScope.RightsDigests.Length==0,"4T expired scope produces new unapproved identity");
        check(expired.CandidateScope.Instruments.Length==10&&expired.CandidateScope.Requests.Length==30&&expired.CandidateScope.MaxRequests==90&&expired.CandidateScope.Requests.Select(x=>x.RequestDate).Distinct().Count()==3,"4T expiry does not expand pilot");
        check(parent.Proposal.Scope.ExpiresAt==new DateTimeOffset(2026,12,8,0,0,0,TimeSpan.Zero),"4T old scope is immutable");
        check(report.Rights.Select(x=>x.Purpose).Order().SequenceEqual(new[]{"ACQUIRE","STORE","RESEARCH","REDISTRIBUTE"}.Order())&&report.Rights.All(x=>x.PermissionDigests.Length==0),"4T four independent purposes remain unapproved");
        foreach(var bad in new[]{parent with{Promotion="PROMOTED"},parent with{Pit=parent.Pit with{ApprovedDatasetCount=1}},parent with{Baseline="COMPLETED"},parent with{FormulaDigest="changed"}}){
            try{ModelAcceptanceProjection.Create(bad with{Digest=ResearchMath.Digest(bad with{Digest=""})},sha,now);throw new Exception("changed authority accepted");}
            catch(InvalidDataException){check(true,"4T changed authority snapshot refuses stale blocked projection");}
        }
        var service=new UnifiedStockScoringService();var legacy=UnifiedStockScoringService.Blocked("no selected stock") with{ModelVersion=UnifiedStockScoringService.RadarVersion,TotalScore=75,AvailableWeight=100};
        var comparison=service.Compare(legacy,"Shadow",true,true);var row=comparison.Comparison!;
        check(row.LegacyScore==75&&row.CandidateScore is null&&row.ScoreDifference is null&&row.CandidateRank is null&&row.RankDifference is null&&row.LegacyRank is null&&row.Status=="BLOCKED_BY_DATA","4T absent comparable data leaves scores and ranks null");
        check(row.DataCutoff is null&&row.UniverseSnapshotId is null&&row.AvailableWeight==0,"4T no invented comparison cutoff/universe or weight renormalization");
        var old=JsonSerializer.Serialize(comparison with{Comparison=null});check(!old.Contains("Comparison")&&JsonSerializer.Deserialize<ScoreComparison>(old)!.Comparison is null,"4T old snapshots deserialize without backfill");
        var envelope=new DecisionModelMetadata(legacy.ModelVersion,legacy.FormulaDigest,legacy.ParameterSetId,"LegacyPolicy-v1",null,null);
        check(JsonSerializer.Deserialize<DecisionModelMetadata>(JsonSerializer.Serialize(envelope))==envelope,"4T optional strategy/paper metadata contract roundtrip");
        const string path="/api/v1/scoring/research";
        check((await http.GetAsync(path)).StatusCode==HttpStatusCode.Forbidden,"4T member research denied");
        http.DefaultRequestHeaders.Remove("X-Test-User");check((await http.GetAsync(path)).StatusCode==HttpStatusCode.Unauthorized,"4T anonymous denied");
        http.DefaultRequestHeaders.Add("X-Test-User","alice");http.DefaultRequestHeaders.Add("X-Test-Role","Administrator");
        try{
            var response=await http.GetAsync(path);var text=await response.Content.ReadAsStringAsync();
            check(response.IsSuccessStatusCode&&response.Headers.CacheControl?.NoStore==true&&text.Contains("DENIED_NOT_PROMOTED"),"4T admin projection no-store");
            check(!text.Contains("connectionString",StringComparison.OrdinalIgnoreCase)&&!text.Contains("bodyBase64",StringComparison.OrdinalIgnoreCase),"4T sanitized evidence projection");
            check((await http.PostAsync(path,new StringContent("{\"approved\":true}"))).StatusCode==HttpStatusCode.MethodNotAllowed,"4T no public approval endpoint");
            var bypass=await http.GetStringAsync(path+"?approved=true&promoted=true");check(bypass.Contains("DENIED_NOT_PROMOTED"),"4T query flags cannot bypass governance");
            check((await http.GetStringAsync("/ResearchValidation")).Contains("model-research-workspace.js"),"4T existing research workspace integration");
            var evidence=Path.Combine(AppContext.BaseDirectory,"Research","phase4r-state.json");var bytes=File.ReadAllBytes(evidence);
            try{File.WriteAllText(evidence,"{}");check((await http.GetAsync(path)).StatusCode==HttpStatusCode.ServiceUnavailable,"4T corrupt authority fails closed");}finally{File.WriteAllBytes(evidence,bytes);}
        }finally{http.DefaultRequestHeaders.Remove("X-Test-Role");}
        var spec=WorkJournal.Api.OpenApi.ApiDocument.Create();
        check(spec["paths"]?[path]?["get"] is not null&&!spec["components"]!["schemas"]!["ScoreComparison"]!["required"]!.AsArray().Any(x=>x!.GetValue<string>()=="comparison"),"4T OpenAPI additive optional comparison");
        var policy=typeof(WorkJournal.Api.Controllers.UnifiedScoringController).GetCustomAttributes(typeof(Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute),true).Cast<Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute>().Single();
        check(policy.PolicyName=="ReadPolicy","4T research reuses read limiter");
        foreach(var env in new[]{"Production","Development"}){
            var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName=env});
            builder.Configuration["LocalGuest:Enabled"]="true";
            builder.Configuration["ConnectionStrings:JournalDatabase"]=@"Server=.\SQLEXPRESS;Database="+(env=="Production"?"WorkJournal_LocalGuest_332":"WorkJournal")+";Trusted_Connection=True;TrustServerCertificate=True;";
            try{LocalGuestHost.Configure(builder);throw new Exception("unsafe guest accepted");}catch(InvalidOperationException e) when(e.Message.StartsWith("Local guest requires")){check(true,"4T guest rejects "+env+" unsafe configuration");}
        }
        foreach(var synthetic in new[]{false,true}) {
            var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Development"});
            builder.Configuration["LocalGuest:Enabled"]="true";
            builder.Configuration["LocalGuest:SyntheticMarketData"]=synthetic.ToString();
            builder.Configuration["MarketData:Enabled"]="true";
            builder.Configuration["ConnectionStrings:JournalDatabase"]=@"Server=.\SQLEXPRESS;Database=WorkJournal_LocalGuest_333;Trusted_Connection=True;TrustServerCertificate=True;";
            LocalGuestHost.Configure(builder);LocalGuestHost.Register(builder);
            check(bool.Parse(builder.Configuration["MarketData:Enabled"]!)==!synthetic,"guest market source requires explicit synthetic opt-in");
            check(builder.Services.Any(s=>s.ImplementationType==typeof(GuestNetworkFilter))==synthetic,"normal guest retains provider transport");
            check(builder.Services.Any(s=>s.ImplementationType==typeof(GuestRanking))==synthetic,"normal guest retains real ranking provider");
            check(builder.Services.Any(s=>s.ImplementationType==typeof(GuestTracking))==synthetic,"normal guest retains real tracking provider");
            check(builder.Configuration["RadarTracking:SchedulerEnabled"]=="false","guest retains disabled background scheduler");
        }
        var services=new ServiceCollection();services.AddHttpClient("guest-test");services.AddSingleton<Microsoft.Extensions.Http.IHttpMessageHandlerBuilderFilter,GuestNetworkFilter>();
        using(var provider=services.BuildServiceProvider()){
            try{await provider.GetRequiredService<IHttpClientFactory>().CreateClient("guest-test").GetAsync("https://example.invalid/must-never-connect");throw new Exception("outbound allowed");}
            catch(HttpRequestException e) when(e.Message=="LOCAL_GUEST_EXTERNAL_NETWORK_DISABLED"){check(true,"4T guest blocks outbound before transport");}
        }
        Directory.CreateDirectory("artifacts/phase4t-evidence");
        File.WriteAllText("artifacts/phase4t-evidence/projection.json",JsonSerializer.Serialize(ModelAcceptanceProjection.Create(parent,WorkJournal.Api.Services.ReadMapping.Health().CommitSha!,DateTimeOffset.UtcNow),new JsonSerializerOptions{WriteIndented=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase}));
    }
}
