using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
namespace WorkJournal.Api.Services;
public sealed record HardeningSummary(Guid RunId,string Version,string Status,string? Digest,string? CodeCommitSha,string? OriginalOosDigest,string CandidatePrimary,string Phase5,string? Explanation);
public sealed record ChampionSummary(string Model,string Mode,string FormulaIdentity,string UniverseDigest,string SignalDigest,int Observations,int Complete,decimal Coverage,int CommonEligible,
    NumericMetric RankIc,string Status,int ClosedCycles,int Fills,PerformanceReport Performance,string EvidenceClass);
public sealed class HardeningReadService(IConfiguration config,ModelResearchReadService original)
{
    private HardeningResearchStore Store=>new(config["Research4W1:Root"]??Path.Combine(AppContext.BaseDirectory,"Research","phase4w1"));
    public HardeningReport Find(Guid id) {
        var source=original.Find(id);
        try {
            if(!Store.Exists(id))throw new ApiFault(404,"RESOURCE_NOT_FOUND");
            var report=Store.Read(id);
            if(report.SourceReportDigest!=source.OutputDigest||report.OriginalOosDigest!=original.Oos(id).OutputDigest)throw new InvalidDataException("HARDENING_SOURCE_MISMATCH");
            return report;
        }catch(Exception e)when(e is IOException or InvalidDataException or InvalidOperationException or ArgumentException or System.Text.Json.JsonException){throw new ApiFault(503,"DATA_NOT_READY");}
    }
    public HardeningSummary Summary(Guid id) {
        original.Find(id);if(!Store.Exists(id))return new(id,"3.3.6","NOT_AVAILABLE",null,null,null,"DENIED_NOT_PROMOTED","LOCKED","Historical run has no derived hardening evidence");
        var r=Find(id);return new(id,r.Version,r.Rebalance.Status,r.Digest,r.CodeCommitSha,r.OriginalOosDigest,r.CandidatePrimary,r.Phase5,r.HistoricalFunnel.Interpretation);
    }
    public static ChampionSummary Summary(ChampionComparison c)=>new(c.Model,c.Mode,c.FormulaIdentity,c.UniverseDigest,c.SignalDigest,c.Observations,c.Complete,c.Coverage,c.CommonEligible,
        c.RankIc,c.Execution.Status,c.Execution.ClosedCycles,c.Execution.Portfolio.Trades.Count(t=>t.FilledShares>0),c.Performance,c.EvidenceClass);
}
