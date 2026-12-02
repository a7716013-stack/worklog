using WorkJournal.Application.Research;
using WorkJournal.Application.Scoring;
using WorkJournal.Web.Models.HistoricalResearch;
using WorkJournal.Web.Services.Research;
public static class RightsChecks
{
    public static void Run(HistoricalBuildRequest fixture,Action<bool,string> check,Action<Action,string> reject)
    {
        var now=DateTimeOffset.UtcNow;
        var archive=fixture.Archives[0] with {Provider="TWSE",Synthetic=false,SourceUri="https://www.twse.com.tw/fixture-review-only",ObservedAt=now.AddDays(-1)};
        var fact=fixture.Facts.First(f=>f.ArchiveId==archive.ArchiveId) with {Provider="TWSE",SourceInstrumentKey="2330"};
        var input=fixture with{Archives=[archive],Facts=[fact]};
        var plan=new CapturePlan("","TWSE",archive.DatasetType.ToString(),"2330",fact.TradeDate,fact.TradeDate,fact.TradeDate,archive.SourceUri,"HistoricalNormalized-v1",new string('a',40),false,90,"reviewed archive retention");
        plan=plan with{Id=ForwardCaptureStore.PlanId(plan)};
        var permissions=new[]{"ACQUIRE","STORE","RESEARCH"}.Select(p=>{
            var grant=new CapturePermission(plan.Id,p,"GRANTED",now.AddDays(-2),now.AddDays(1),"independent-reviewer",new string('A',64),90,"");
            return grant with{Digest=ResearchMath.Digest(grant)};
        }).ToArray();
        var trust=new PilotTrust("isolated-unit-test",true,permissions.Select(p=>p.Digest).ToArray(),[],[]);
        var rights=new CurrentResearchRights([plan],permissions,trust,"requester");
        ApprovedDatasetAdapter.RequireRights(input,rights,now);check(true,"scoped archival rights accepted independently of download capability");
        reject(()=>ApprovedDatasetAdapter.RequireRights(input,rights with{Permissions=[]},now),"missing source rights rejected");
        reject(()=>ApprovedDatasetAdapter.RequireRights(input,rights with{Trust=trust with{RevokedDigests=[permissions[2].Digest]}},now),"revoked research permission rejected");
        reject(()=>ApprovedDatasetAdapter.RequireRights(input,rights,now.AddDays(2)),"expired acquisition/store/research permissions rejected");
        reject(()=>ApprovedDatasetAdapter.RequireRights(input,rights with{RequestedBy="independent-reviewer"},now),"self-review cannot grant source rights");
        reject(()=>ApprovedDatasetAdapter.RequireRights(input,rights with{Trust=trust with{Isolated=false}},now),"non-isolated research use rejected");
        reject(()=>ApprovedDatasetAdapter.RequireRights(input,rights with{Plans=[plan with{Instrument="9999"}]},now),"source instrument scope cannot widen");
        reject(()=>ApprovedDatasetAdapter.RequireRights(input,rights with{Trust=trust with{PermissionDigests=[]}},now),"untrusted source rights rejected");
    }
}
