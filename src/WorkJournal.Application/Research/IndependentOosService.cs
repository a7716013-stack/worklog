using System.Security.Cryptography;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;
public sealed record IndependentOosResult(string EvidenceClass,string FreezeDigest,string InputDigest,PortfolioResult Portfolio,
    PerformanceReport Performance,string Status,string CandidatePrimary,string Digest);
public sealed class IndependentOosService(string root)
{
    public (ModelFreezeReceipt Freeze,IndependentOosResult Result)? Read(Guid runId)
    {
        if(!Directory.Exists(root))return null;
        foreach(var file in Directory.GetFiles(root,"manifest.json",SearchOption.AllDirectories).Order(StringComparer.Ordinal)) {
            var dir=Path.GetDirectoryName(file)!;var manifest=HistoricalDatasetStore.Read<Dictionary<string,string>>(file);
            if(manifest.Count!=3||new[]{"reservation.json","result.json","freeze.json"}.Any(f=>!manifest.TryGetValue(f,out var hash)||hash!=Hash(Path.Combine(dir,f))))throw new InvalidDataException("OOS_MANIFEST_MISMATCH");
            var freeze=HistoricalDatasetStore.Read<ModelFreezeReceipt>(Path.Combine(dir,"freeze.json"));
            var result=HistoricalDatasetStore.Read<IndependentOosResult>(Path.Combine(dir,"result.json"));
            if(freeze.Digest!=ResearchMath.Digest(freeze with{Digest=""})||result.Digest!=ResearchMath.Digest(result with{Digest=""})||result.FreezeDigest!=freeze.Digest||result.EvidenceClass!=freeze.EvidenceClass)
                throw new InvalidDataException("OOS_IDENTITY_MISMATCH");
            if(freeze.Selection.RunId==runId)return(freeze,result);
        }
        return null;
    }
    private static string Hash(string file){using var stream=File.OpenRead(file);return Convert.ToHexString(SHA256.HashData(stream));}
    public IndependentOosResult Execute(ModelResearchInput input,ModelResearchReport development,ModelFreezeReceipt frozen,
        Action<ModelResearchInput,ModelFreezeReceipt>? executionAuthorization=null,ModelResearchAuthorization? dataAuthorization=null)
    {
        ModelRegistry.ValidateFreeze(input,frozen);ModelResearchStore.Require(input,dataAuthorization);
        if(input.EvidenceClass=="RealApproved")throw new InvalidOperationException("CONTROLLED_REAL_OOS_REQUIRED");
        if(development.InputDigest!=ResearchMath.Digest(input)||development.OutputDigest!=ResearchMath.Digest(development with{OutputDigest=""})||
            frozen.Selection.DevelopmentDigest!=ResearchMath.Digest(new{input.Hypothesis,input.Protocol,Folds=development.Folds,development.Pareto})||
            development.Partitions.Status!="READY"||development.Partitions.IndependentOos is null)
            throw new InvalidDataException("OOS_DEVELOPMENT_BINDING_MISMATCH");
        if(executionAuthorization is null)throw new InvalidOperationException("INDEPENDENT_OOS_EXECUTION_AUTHORIZATION_REQUIRED");
        var selectedFold=development.Folds.SingleOrDefault(f=>f.Candidates.Any(c=>c.Id==frozen.Selection.CandidateId&&c.Weights.Checksum==frozen.Weights.Checksum));
        if(selectedFold is null||ResearchMath.Digest(selectedFold.FinalParameters)!=ResearchMath.Digest(frozen.Parameters))throw new InvalidDataException("OOS_FROZEN_PARAMETER_BINDING_MISMATCH");
        executionAuthorization(input,frozen);
        var period=development.Partitions.IndependentOos;
        if(DateOnly.FromDateTime(frozen.Selection.SelectedAt.UtcDateTime)>=period.Start)throw new InvalidOperationException("FREEZE_MUST_PRECEDE_OOS");
        // Scope identity excludes model/weight choices, so changing them cannot reopen the same holdout.
        var key=ResearchMath.Digest(new{input.EvidenceClass,input.DatasetSnapshotId,Period=period});
        var dir=Path.Combine(Path.GetFullPath(root),input.EvidenceClass,key);Directory.CreateDirectory(dir);
        var reservation=Path.Combine(dir,"reservation.json");
        HistoricalDatasetStore.WriteNew(reservation,new{input.RunId,frozen.Digest,Period=period});
        try {
            var rows=ModelComponentCalibration.Transform(ModelWalkForward.Rows(input.Observations,period),frozen.Parameters);
            var signals=rows.Select(r=>new ModelSignal(r.Date,r.Instrument,frozen.Weights.Score(r.Components),r.Components[5],r.SwingEligible,r.AvailableAt)).ToArray();
            var sessions=input.Sessions.Where(d=>d>=period.Start&&d<=period.End).ToArray();
            var bars=input.Bars.Where(b=>b.Date>=period.Start&&b.Date<=period.End).ToArray();
            var portfolio=ResearchPortfolio.Run(input.Strategy,input.Costs,sessions,bars,signals);
            var performance=PortfolioAnalytics.Calculate(portfolio,input.Benchmark,input.Strategy.InitialCapital);
            var result=new IndependentOosResult(input.EvidenceClass,frozen.Digest,ResearchMath.Digest(new{Rows=rows,Bars=bars,Costs=input.Costs.Digest}),portfolio,performance,
                input.EvidenceClass=="Synthetic"?"SYNTHETIC_OOS_COMPLETED_NOT_REAL":"COMPLETED_REVIEW_REQUIRED","DENIED_NOT_PROMOTED","");
            result=result with{Digest=ResearchMath.Digest(result)};ModelResearchStore.Require(input,dataAuthorization);
            HistoricalDatasetStore.WriteNew(Path.Combine(dir,"result.json"),result);
            HistoricalDatasetStore.WriteNew(Path.Combine(dir,"freeze.json"),frozen);
            HistoricalDatasetStore.WriteNew(Path.Combine(dir,"manifest.json"),new[]{"reservation.json","result.json","freeze.json"}.ToDictionary(f=>f,f=>{
                using var stream=File.OpenRead(Path.Combine(dir,f));return Convert.ToHexString(SHA256.HashData(stream));}));
            return result;
        }catch(Exception e){HistoricalDatasetStore.WriteNew(Path.Combine(dir,"failure.json"),new{Status="FAILED",Reason=e.GetType().Name,Retry="NEW_RESEARCH_PLAN_REQUIRED"});throw;}
    }
}
