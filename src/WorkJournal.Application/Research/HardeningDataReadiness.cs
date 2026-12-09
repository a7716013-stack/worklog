using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;
public sealed record ResearchRight(string Provider,string Purpose,string Status,string Reason,string Reference);
public sealed record DatasetTier(string Name,int Instruments,int Years,string Status,string Requirement);
public sealed record ReviewOnlyPilot(string Status,PilotScope Scope,string[] RawFields,string ExecutionEnvironment,string? IndependentReviewer,bool ExecutionConsent,string[] Blockers);
public sealed record HardeningDataReadiness(DateTimeOffset CheckedAt,DateTimeOffset OriginalPilotExpiry,string OriginalPilotStatus,bool OriginalWindowExtended,
    ResearchRight[] Rights,ReviewOnlyPilot Proposal,DatasetTier[] Tiers,string LegacyCacheStatus,string CorporateActionSourceStatus,string Digest)
{
    public static HardeningDataReadiness Create(string sha,DateTimeOffset at)
    {
        var expiry=new DateTimeOffset(2026,12,8,0,0,0,TimeSpan.Zero);var from=new DateOnly(2026,11,1);var to=new DateOnly(2026,11,30);
        var plans=new[]{"2330","2317"}.Select(symbol=>{
            var p=new CapturePlan("","TWSE","Price",symbol,from,from,to,$"https://www.twse.com.tw/rwd/zh/afterTrading/STOCK_DAY?date=20261101&stockNo={symbol}&response=json",
                "HistoricalNormalized-v1",sha,false,30,"Review-only proposal: encrypted isolated storage, no public raw redistribution; delete after 30 days unless independently approved retention applies");
            return p with{Id=ForwardCaptureStore.PlanId(p)};
        }).ToArray();
        var scope=new PilotScope("","TWSE",["2330","2317"],["Price"],from,to,new(2026,12,9,0,0,0,TimeSpan.Zero),new(2026,12,10,0,0,0,TimeSpan.Zero),
            250,20,"TWSE",2,10*1024*1024,2*1024*1024,new(2026,12,10,0,0,0,TimeSpan.Zero),"Phase4W1-review-only",plans,[]);
        scope=scope with{Id=PilotScopeRules.Id(scope)};PilotScopeRules.Validate(scope);
        var blockers=PilotScopeRules.Blockers(scope,new([],[]),new("IsolatedResearch-336-PROPOSED",false,[],[],[]),at,"ACQUIRE","STORE","RESEARCH","REDISTRIBUTE")
            .Concat(new[]{"INDEPENDENT_REVIEWER_NOT_ASSIGNED","EXECUTION_CONSENT_NOT_GRANTED","ENVIRONMENT_NOT_PROVISIONED","ONE_MONTH_PILOT_INSUFFICIENT_FOR_250_DAY_LOOKBACK_OR_RESEARCH"}).ToArray();
        var refs=new[]{("TWSE","https://www.twse.com.tw/zh/terms/use.html"),("TPEx","https://www.tpex.org.tw/zh-tw/gtsm_disclaimer.html?l=zh-tw"),("FinMind","https://finmind.github.io/en/PrivacyPolicy/")};
        var rights=refs.SelectMany(p=>new[]{"ACQUIRE","STORE","RESEARCH","REDISTRIBUTE"}.Select(purpose=>new ResearchRight(p.Item1,purpose,"BLOCKED_NO_INDEPENDENT_SCOPED_GRANT",
            "Public documentation and existing application credentials are not an approved research scope",p.Item2))).ToArray();
        var proposal=new ReviewOnlyPilot("REVIEW_ONLY_NOT_EXECUTABLE",scope,["日期","成交股數","成交金額","開盤價","最高價","最低價","收盤價","漲跌價差","成交筆數"],
            "IsolatedResearch-336-PROPOSED",null,false,blockers);
        var result=new HardeningDataReadiness(at,expiry,at>=expiry?"EXPIRED":"WINDOW_OPEN_BUT_NO_GRANT",false,rights,proposal,
            [new("TechnicalPilot",2,0,"PLANNING_ONLY","One month, two exact requests; parser/retention test only"),
             new("SmallResearchDataset",20,2,"PLANNING_ONLY","Independent rights, PIT membership, benchmark, actions and sufficient registered fold history required"),
             new("StandardResearchDataset",100,4,"PLANNING_ONLY","Not an acquisition authorization"),new("ExtendedResearchDataset",300,5,"PLANNING_ONLY","Not an acquisition authorization")],
            "INELIGIBLE_AS_PIT_WITHOUT_RAW_PUBLICATION_REVISION_UNIVERSE_AND_RIGHTS_EVIDENCE","BLOCKED_INDEPENDENT_ARCHIVE_REQUIRED","");
        return result with{Digest=ResearchMath.Digest(result)};
    }
}
