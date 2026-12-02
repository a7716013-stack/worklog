using WorkJournal.Application.Scoring;
using WorkJournal.Web.Security;
using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;

namespace WorkJournal.Api.Services;

public sealed record RankingSummary(string TieBreak, int UniverseCount, int ComparableCount, decimal? ComparableCoverage,
    decimal? MissingScoreRate, decimal? Top10Overlap, decimal? Spearman, ResearchDistribution LegacyDistribution, ResearchDistribution CandidateDistribution);
public sealed record ScoringSnapshotSummary(Guid RunId, string Version, DateTimeOffset CreatedAt, string SourceSha, string WorkingTreeDigest,
    string DataMode, string InputDigest, string OutputDigest, RankingSummary Ranking, string LegacyModel);
public sealed record ScoringExecutionReadiness(string Version, bool ResearchEnabled, int SnapshotCount, string SyntheticExecution,
    string RealBaseline, string Oos, string Promotion, string[] BlockingReasons);
public sealed record ResearchExecutionSummary(Guid RunId, string DataMode, string Status, string InputDigest, string OutputDigest,
    string PromotionStatus, int ObservationCount, int CorrelationCount, ResearchMetric[] TrendMetrics);

// Read only: execution is an explicit CLI/test operation. GET never prepares or runs research.
public sealed class ScoringExecutionReadService(IConfiguration configuration)
{
    private string? Root => LocalGuestHost.ResearchPreview(configuration) &&
        configuration.GetValue<bool>("Scoring:ResearchEnabled") ? configuration["Scoring:SnapshotRoot"] : null;
    public ScoringRunSnapshot[] Read()
    {
        if (Root is not {} root || !Directory.Exists(root)) return [];
        try {
            return Directory.GetDirectories(root).Select(Path.GetFileName).Where(s => Guid.TryParseExact(s,"N",out _))
                .Select(s => new ScoringRunStore(root).Read(Guid.ParseExact(s!,"N")))
                .Where(s => s.DataMode == "Synthetic").OrderByDescending(s => s.CreatedAt).ToArray();
        } catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException or InvalidOperationException or ArgumentException) {
            throw new ApiFault(503,"DATA_NOT_READY");
        }
    }
    public ScoringRunSnapshot Find(Guid runId) => Read().SingleOrDefault(s => s.RunId==runId) ?? throw new ApiFault(404,"RESOURCE_NOT_FOUND");
    public ScoringExecutionReadiness Readiness()
    {
        var count=Read().Length;
        return new("3.3.3",configuration.GetValue<bool>("Scoring:ResearchEnabled"),count,count>0?"COMPLETED":"NOT_RUN",
            "NOT_RUN","NOT_RUN","NOT_PROMOTED",["REAL_APPROVED_SIX_COMPONENT_DATASET_NOT_CONFIGURED","REAL_PARAMETER_CALIBRATION_NOT_APPROVED"]);
    }
    public static ScoringSnapshotSummary Summary(ScoringRunSnapshot s) => new(s.RunId,s.Version,s.CreatedAt,s.SourceSha,s.WorkingTreeDigest,
        s.DataMode,s.InputDigest,s.OutputDigest,new(s.Ranking.TieBreak,s.Ranking.UniverseCount,s.Ranking.ComparableCount,s.Ranking.ComparableCoverage,
            s.Ranking.MissingScoreRate,s.Ranking.Top10Overlap,s.Ranking.Spearman,s.Ranking.LegacyDistribution,s.Ranking.CandidateDistribution),s.LegacyModel);
    public ResearchExecutionSummary[] Research()
    {
        if (Root is null || configuration["Scoring:ResearchRoot"] is not {} root || !Directory.Exists(root)) return [];
        try {
            return Directory.GetDirectories(root).Select(Path.GetFileName).Where(s=>Guid.TryParseExact(s,"N",out _)).Select(name=>{
                var id=Guid.ParseExact(name!,"N"); var report=new ResearchStore(root).ReadVerified(id);
                var input=HistoricalDatasetStore.Read<ResearchRequest>(Path.Combine(root,name!,"request.json"));
                if(input.Snapshots.Any(s=>!s.Evidence.Synthetic))throw new InvalidDataException("SYNTHETIC_LOCAL_STORE_REQUIRED");
                return new ResearchExecutionSummary(id,"Synthetic",report.Status.ToString(),report.ResearchInputDigest,report.ResearchOutputDigest,
                    report.PromotionStatus,report.Observations.Length,report.Correlations.Length,report.Metrics.Where(m=>m.Variable=="Trend").ToArray());
            }).ToArray();
        } catch(Exception e) when(e is IOException or InvalidDataException or System.Text.Json.JsonException or InvalidOperationException or ArgumentException) {throw new ApiFault(503,"DATA_NOT_READY");}
    }
}
