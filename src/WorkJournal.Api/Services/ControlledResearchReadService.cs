using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
namespace WorkJournal.Api.Services;
public sealed record ControlledReadinessSummary(Guid RunId,string Version,string EvidenceClass,string Status,string RealBaseline,string RealOos,
    string CandidatePrimary,string Phase5,string[] BlockingReasons,ResearchModelLimitations Limitations,string? EvidenceDigest);
public sealed record SourceLineageSummary(Guid RunId,string EvidenceClass,string SourceDigest,string? HistoricalEvidenceDigest,int SourceCount,
    int ExecutionRows,int UniverseMembers,string Status,string[] Reasons);
public sealed record RightsEvaluationSummary(string Purpose,string Status,string Reason,string? VerifiedEvidenceDigest);
public sealed record TradeSampleSummary(string Model,string Fold,string PolicyVersion,int MinimumClosedCycles,int MinimumInstruments,decimal MinimumCoverage,
    int ActualClosedCycles,int ActualInstruments,decimal ActualCoverage,string Status,string EvidenceClass,string EvidenceDigest);
public sealed record HoldoutGovernanceSummary(Guid RunId,string EvidenceClass,string Status,string? OriginalOosDigest,string[] Reservations,
    string RealOos,string CandidatePrimary,string Phase5,string[] Reasons);
public sealed class ControlledResearchReadService(IConfiguration configuration,ModelResearchReadService original,HardeningReadService hardening)
{
    private string Root=>configuration["Research4W2:Root"]??Path.Combine(AppContext.BaseDirectory,"Research","phase4w2");
    private (ControlledResearchRequest Request,ControlledDevelopmentReport Report)? Find(Guid id)
    {
        if(!Directory.Exists(Path.Combine(Root,id.ToString("N")))){original.Find(id);return null;}
        try{return new ControlledResearchStore(Root).Read(id);}
        catch(Exception e)when(e is IOException or InvalidDataException or InvalidOperationException or ArgumentException or System.Text.Json.JsonException){throw new ApiFault(503,"DATA_NOT_READY");}
    }
    public ControlledReadinessSummary Summary(Guid id)
    {
        var saved=Find(id);var real=saved?.Report.EvidenceClass=="RealApproved";
        return new(id,"3.3.7",saved?.Report.EvidenceClass??"Synthetic",saved?.Report.Status??"EXTERNAL_GATES_BLOCKED",
            real?saved!.Value.Report.Status:"NOT_RUN",saved is null?"NOT_RUN":original.Oos(id).RealOos,"DENIED_NOT_PROMOTED","LOCKED",
            saved is null?["INDEPENDENT_CURRENT_RIGHTS_REQUIRED","APPROVED_HISTORICAL_PIT_DATASET_REQUIRED","REAL_EXECUTION_AND_CORPORATE_ACTION_APPROVAL_REQUIRED"]:
                saved.Value.Report.Gates.Values.SelectMany(g=>g.Gates.Where(x=>x.Status!="PASS").Select(x=>x.GateCode)).Distinct().ToArray(),new(),saved?.Report.Digest);
    }
    public SourceLineageSummary Lineage(Guid id)
    {
        var saved=Find(id);
        if(saved is {} s)return new(id,s.Report.EvidenceClass,s.Request.Input.SourceDigest,s.Request.Evidence.Digest,s.Request.Evidence.Sources.Length,
            s.Request.Evidence.Execution.Length,s.Request.Evidence.Universe.Length,"SAVED_VERIFIED_EVIDENCE",[]);
        var old=original.Find(id);return new(id,old.EvidenceClass,old.InputDigest,null,0,0,0,"BLOCKED",["NO_APPROVED_REAL_LINEAGE","HISTORICAL_SYNTHETIC_REPORT_PRESERVED"]);
    }
    public RightsEvaluationSummary[] Rights(Guid id)
    {
        var saved=Find(id);
        try {
            var path=configuration["Research4W2:TrustedOperatorSettings"];
            var rights=string.IsNullOrWhiteSpace(path)?null:new TrustedResearchOperator(path,TimeProvider.System).Rights();
            return CurrentRealResearchReadiness.Evaluate(rights,DateTimeOffset.UtcNow).Select(r=>new RightsEvaluationSummary(r.Purpose,r.Status,
                r.Reasons.Length==0?"SCOPED_EXECUTION_REVALIDATION_REQUIRED":string.Join(";",r.Reasons),r.EvidenceDigest)).ToArray();
        }catch(Exception e)when(e is IOException or InvalidDataException or InvalidOperationException or System.Text.Json.JsonException){throw new ApiFault(503,"DATA_NOT_READY");}
    }
    public ChampionSummary[] Baseline(Guid id)=>Find(id) is {} s&&s.Report.EvidenceClass=="RealApproved"?s.Report.Comparison.Select(HardeningReadService.Summary).ToArray():[];
    public TradeSampleSummary[] Samples(Guid id)
    {
        var saved=Find(id);
        if(saved is {} s)return s.Report.Comparison.Select(c=>Sample(c.Model,c.Mode,s.Request.Protocol.Samples,c.Execution,c.EvidenceClass)).ToArray();
        var old=hardening.Find(id);return [Sample("HistoricalResearchCandidate","RegisteredDevelopmentFold",old.Protocol.Samples,old.Rebalance,old.EvidenceClass)];
    }
    private static TradeSampleSummary Sample(string model,string fold,TradeSamplePolicy p,HardenedPortfolio x,string evidence)=>
        new(model,fold,p.Version,p.MinimumClosedCycles,p.MinimumInstruments,p.MinimumCoverage,x.ClosedCycles,x.UniqueInstruments,x.Coverage,x.Status,evidence,x.Digest);
    public HoldoutGovernanceSummary Holdout(Guid id)
    {
        var saved=Find(id);
        try {
            var registry=new GlobalHoldoutRegistry(configuration["Research4W2:HoldoutRoot"]??Path.Combine(Root,"holdouts"),TimeProvider.System);
            var reservations=registry.ReadReservations().Where(r=>r.Scope.RunId==id).ToArray();
            return new(id,saved?.Report.EvidenceClass??"Synthetic",saved is null?"HISTORICAL_HOLDOUT_CONSUMED":reservations.Length>0?registry.State(reservations.Single()).Status:"NOT_RUN",
                saved is null?original.Oos(id).OutputDigest:null,reservations.Select(r=>r.Digest).ToArray(),saved is null?"NOT_RUN":original.Oos(id).RealOos,"DENIED_NOT_PROMOTED","LOCKED",
                ["HISTORICAL_OOS_CANNOT_BE_REUSED_FOR_SELECTION","INDEPENDENT_REVIEW_AND_EXECUTION_CONSENT_REQUIRED"]);
        }catch(Exception e)when(e is IOException or InvalidDataException or System.Text.Json.JsonException){throw new ApiFault(503,"DATA_NOT_READY");}
    }
}
