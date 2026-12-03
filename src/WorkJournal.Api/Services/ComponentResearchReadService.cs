using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Api.Services;
public sealed record ComponentRunSummary(Guid RunId,string EvidenceClass,string CodeCommitSha,string OutputDigest,int Features,int Components,int Attempts,string Selection,string Oos);
public sealed record FeatureResearchSummary(string FeatureCode,string Component,ResearchDistribution RawDistribution,ResearchDistribution NormalizedDistribution,ResearchDiagnostic[] Metrics);
public sealed record ComponentWorkspaceSummary(string Version,string Status,ComponentRunSummary[] Runs,string[] BlockingReasons);
public sealed class ComponentResearchReadService(IConfiguration config)
{
    private string Root=>config["Research4V:Root"]??Path.Combine(AppContext.BaseDirectory,"Research","phase4v");
    public ComponentResearchReport[] Read() {
        if(!Directory.Exists(Root))return [];
        try {
            return Directory.GetDirectories(Root).Select(Path.GetFileName).Where(n=>Guid.TryParseExact(n,"N",out _)).Select(n=>new ComponentResearchStore(Root).Read(Guid.ParseExact(n!,"N")).Report)
                // Only explicit synthetic engineering evidence is publishable through this read projection.
                // Real raw values require separately scoped redistribution/review, not inferred from research approval.
                .Where(r=>r.EvidenceClass=="Synthetic").OrderBy(r=>r.RunId).ToArray();
        } catch(Exception e) when(e is IOException or InvalidDataException or InvalidOperationException or ArgumentException or System.Text.Json.JsonException) {throw new ApiFault(503,"DATA_NOT_READY");}
    }
    public ComponentResearchReport Find(Guid id)=>Read().SingleOrDefault(r=>r.RunId==id)??throw new ApiFault(404,"RESOURCE_NOT_FOUND");
    public static ComponentRunSummary Summary(ComponentResearchReport r)=>new(r.RunId,r.EvidenceClass,r.CodeCommitSha,r.OutputDigest,r.Features.Select(f=>f.FeatureCode).Distinct().Count(),r.Components.Length,r.Attempts.Length,"INSUFFICIENT","NOT_RUN");
    public ComponentWorkspaceSummary Overview(){var runs=Read();return new("3.3.4",runs.Length>0?"SYNTHETIC_ENGINEERING_COMPLETED":"NOT_RUN",runs.Select(Summary).ToArray(),["REAL_COMPONENT_APPROVALS_NOT_CONFIGURED","REAL_BASELINE_NOT_RUN","REAL_OOS_NOT_RUN","CANDIDATE_PRIMARY_DENIED_NOT_PROMOTED"]);}
    public static FeatureResearchSummary[] Features(ComponentResearchReport r)=>r.Features.GroupBy(f=>f.FeatureCode).Select(g=>new FeatureResearchSummary(g.Key,g.First().Component,
        ResearchMath.Distribution(g.Select(f=>f.RawValue)),ResearchMath.Distribution(g.Select(f=>f.NormalizedValue)),r.BaselineMetrics.Where(m=>m.Metric.Variable==g.Key).ToArray())).ToArray();
}
