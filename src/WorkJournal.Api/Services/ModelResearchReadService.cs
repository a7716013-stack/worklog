using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
namespace WorkJournal.Api.Services;
public sealed record ModelRunSummary(Guid RunId,string EvidenceClass,string CodeCommitSha,string OutputDigest,int Folds,int Candidates,int SearchAttempts,string Selection,string RealOos);
public sealed record ModelWorkspaceSummary(string Version,string Status,ModelRunSummary[] Runs,string[] BlockingReasons);
public sealed record ModelBacktestSummary(string Id,string Fold,string WeightSetId,decimal? NetReturn,decimal? GrossReturn,decimal Commission,decimal Tax,decimal Slippage,decimal Turnover,int OpenPositions,PerformanceReport Performance);
public sealed record ModelOosSummary(string EvidenceClass,string Status,string RealOos,ModelFreezeReceipt? Freeze,PerformanceReport? Performance,string? OutputDigest,string CandidatePrimary);
public sealed record ModelWeightHistory(string Fold,string Method,WeightAttempt Attempt);
public sealed record ModelFoldCalibrationSummary(ModelFold Fold,ModelComponentParameter[] InnerParameters,ModelComponentParameter[] FinalParameters,string? SelectedByInnerTrain);
public sealed record ModelSelectionSummary(ModelRunSummary Run,string[] Pareto,ModelSelectionReceipt? Receipt,ModelRegistryEntry? Registry,string CandidatePrimary,string Phase5);
public sealed class ModelResearchReadService(IConfiguration config)
{
    private string Root=>config["Research4W:Root"]??Path.Combine(AppContext.BaseDirectory,"Research","phase4w");
    private string ControlledRoot=>config["Research4W2:Root"]??Path.Combine(AppContext.BaseDirectory,"Research","phase4w2");
    public ControlledDevelopmentReport[] ControlledRuns()
    {
        if(!Directory.Exists(ControlledRoot))return [];
        try{return Directory.GetDirectories(ControlledRoot).Select(Path.GetFileName).Where(n=>Guid.TryParseExact(n,"N",out _))
            .Select(n=>new ControlledResearchStore(ControlledRoot).Read(Guid.ParseExact(n!,"N")).Report).ToArray();}
        catch(Exception e)when(e is IOException or InvalidDataException or InvalidOperationException or ArgumentException or System.Text.Json.JsonException){throw new ApiFault(503,"DATA_NOT_READY");}
    }
    public ModelResearchReport[] Read()
    {
        try{return (Directory.Exists(Root)?Directory.GetDirectories(Root):[]).Select(Path.GetFileName).Where(n=>Guid.TryParseExact(n,"N",out _)).Select(n=>
            new ModelResearchStore(Root).Read(Guid.ParseExact(n!,"N")).Report).Where(r=>r.EvidenceClass=="Synthetic")
            .Concat(ControlledRuns().Select(r=>r.Development)).OrderBy(r=>r.RunId).ToArray();}
        catch(Exception e)when(e is IOException or InvalidDataException or InvalidOperationException or ArgumentException or System.Text.Json.JsonException){throw new ApiFault(503,"DATA_NOT_READY");}
    }
    public ModelResearchReport Find(Guid id)=>Read().SingleOrDefault(r=>r.RunId==id)??throw new ApiFault(404,"RESOURCE_NOT_FOUND");
    public ModelSelectionSummary Selection(Guid id) {
        var report=Find(id);var oos=Oos(id);
        return new(Summary(report),report.Pareto,oos.Freeze?.Selection,oos.Freeze?.Registry,report.CandidatePrimary,report.Phase5);
    }
    public ModelOosSummary Oos(Guid id) {
        var report=Find(id);
        try {
            var controlled=ControlledRuns().SingleOrDefault(r=>r.RunId==id);
            if(controlled is not null) {
                var registry=new GlobalHoldoutRegistry(config["Research4W2:HoldoutRoot"]??Path.Combine(ControlledRoot,"holdouts"),TimeProvider.System);
                var reservation=registry.ReadReservations().SingleOrDefault(r=>r.Scope.RunId==id);
                var state=reservation is null?(Status:"NOT_RUN",Result:(ControlledOosResult?)null):registry.State(reservation);
                return new(controlled.EvidenceClass,state.Status,controlled.EvidenceClass=="RealApproved"&&state.Result is not null?state.Status:"NOT_RUN",null,null,state.Result?.Digest,"DENIED_NOT_PROMOTED");
            }
            var saved=new IndependentOosService(config["Research4W:OosRoot"]??Root+"-oos").Read(id);
            if(saved is null)return new(report.EvidenceClass,"NOT_RUN","NOT_RUN",null,null,null,"DENIED_NOT_PROMOTED");
            var s=saved.Value;
            if(s.Result.EvidenceClass!="Synthetic"||s.Freeze.Registry.CodeCommitSha!=report.CodeCommitSha)throw new InvalidDataException("OOS_READ_SCOPE_MISMATCH");
            return new(s.Result.EvidenceClass,s.Result.Status,"NOT_RUN",s.Freeze,s.Result.Performance,s.Result.Digest,"DENIED_NOT_PROMOTED");
        }catch(Exception e)when(e is IOException or InvalidDataException or ArgumentException or System.Text.Json.JsonException){throw new ApiFault(503,"DATA_NOT_READY");}
    }
    public static ModelRunSummary Summary(ModelResearchReport r)=>new(r.RunId,r.EvidenceClass,r.CodeCommitSha,r.OutputDigest,r.Folds.Length,
        r.Folds.Sum(f=>f.Candidates.Length),r.Folds.Sum(f=>f.Searches.Sum(s=>s.Attempts.Length)),r.Selection,r.RealOos);
    public ModelWorkspaceSummary Overview(){var runs=Read();var real=runs.Any(r=>r.EvidenceClass=="RealApproved");
        var summaries=runs.Select(r=>Summary(r) with{RealOos=Oos(r.RunId).RealOos}).ToArray();
        var reasons=new List<string>{"CANDIDATE_PRIMARY_DENIED_NOT_PROMOTED","PHASE5_LOCKED"};
        if(!real)reasons.AddRange(["REAL_DATA_RIGHTS_AND_EXECUTION_METADATA_REQUIRED","REAL_BASELINE_NOT_RUN"]);
        if(summaries.All(r=>r.RealOos=="NOT_RUN"))reasons.Add("REAL_OOS_NOT_RUN");
        return new("3.3.7",real?"CONTROLLED_RESEARCH_RESULTS":runs.Length>0?"SYNTHETIC_ENGINEERING_RESULTS":"NOT_RUN",summaries,reasons.ToArray());}
    public static ModelCandidateResult Candidate(ModelResearchReport report,string? candidateId)=>
        (candidateId is null?report.Folds.SelectMany(f=>f.Candidates).FirstOrDefault():report.Folds.SelectMany(f=>f.Candidates).SingleOrDefault(c=>c.Id==candidateId))??throw new ApiFault(404,"RESOURCE_NOT_FOUND");
}
