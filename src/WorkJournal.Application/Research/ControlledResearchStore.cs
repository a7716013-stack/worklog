using System.Text.Json;
using System.Security.Cryptography;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;

public sealed class ControlledResearchStore(string root)
{
    private string Folder(Guid id)=>Path.Combine(Path.GetFullPath(root),id.ToString("N"));
    private static string Hash(string path)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    internal static void Write<T>(string path,T value) {
        using var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough);
        JsonSerializer.Serialize(stream,value);stream.Flush(true);
    }
    public ControlledDevelopmentReport Execute(ControlledResearchRequest request,ControlledResearchPipeline pipeline,ModelResearchAuthorization? authorization=null,CancellationToken token=default)
    {
        TradeSamplePolicyFloor.RequirePolicyFloor(request.Protocol.Samples);pipeline.Require(request,authorization);
        Directory.CreateDirectory(Path.GetFullPath(root));var folder=Folder(request.Input.RunId);
        if(Directory.Exists(folder))throw new IOException("IMMUTABLE_RUN_EXISTS");
        var pending=Path.Combine(Path.GetFullPath(root),".pending-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(pending);
        Write(Path.Combine(pending,"request.json"),request);
        try {
            var report=pipeline.Develop(request,authorization,token);pipeline.Require(request,authorization);
            Write(Path.Combine(pending,"report.json"),report);
            Write(Path.Combine(pending,"manifest.json"),new[]{"request.json","report.json"}.ToDictionary(f=>f,f=>Hash(Path.Combine(pending,f))));
            Directory.Move(pending,folder);return report;
        }catch(Exception ex) {
            Write(Path.Combine(pending,"failure.json"),new{Stage="ControlledDevelopment",Status="FAILED_VERIFICATION",ReasonCode=ex is OperationCanceledException?"CANCELLED":ex.Message,
                request.Input.RunId,request.Input.CodeCommitSha,InputDigest=ResearchMath.Digest(request),Retry="NEW_RUN_REQUIRED",At=DateTimeOffset.UtcNow});throw;
        }
    }
    public (ControlledResearchRequest Request,ControlledDevelopmentReport Report) Read(Guid id)
    {
        var folder=Folder(id);var manifest=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Path.Combine(folder,"manifest.json")))!;
        if(manifest.Count!=2||new[]{"request.json","report.json"}.Any(f=>!manifest.TryGetValue(f,out var hash)||Hash(Path.Combine(folder,f))!=hash))throw new InvalidDataException("CONTROLLED_MANIFEST_MISMATCH");
        var request=JsonSerializer.Deserialize<ControlledResearchRequest>(File.ReadAllText(Path.Combine(folder,"request.json")))!;
        var report=JsonSerializer.Deserialize<ControlledDevelopmentReport>(File.ReadAllText(Path.Combine(folder,"report.json")))!;
        if(report.RunId!=id||request.Input.RunId!=id||report.InputDigest!=ResearchMath.Digest(request)||report.Digest!=ResearchMath.Digest(report with{Digest=""}))throw new InvalidDataException("CONTROLLED_RUN_IDENTITY_MISMATCH");
        return(request,report);
    }
    public ControlledDevelopmentReport Replay(Guid id,ControlledResearchPipeline pipeline,ModelResearchAuthorization? authorization=null,CancellationToken token=default)
    {
        var saved=Read(id);var replay=pipeline.Develop(saved.Request,authorization,token,saved.Report.EvidenceEvaluatedAt);
        if(replay.Digest!=saved.Report.Digest)throw new InvalidDataException("CONTROLLED_REPLAY_DIGEST_MISMATCH");
        return replay;
    }
}

public sealed record ControlledModelFreeze(Guid RunId,string EvidenceClass,string CandidateId,string DevelopmentDigest,string RequestDigest,
    string PolicyDigest,WeightSet Weights,ModelComponentParameter[] Parameters,string CodeCommitSha,string HoldoutReservationDigest,
    DateTimeOffset FrozenAt,IndependentResearchGrant ReviewerReceipt,string Digest)
{
    public ModelRegistryEntry? Registry {get;init;}
    public ModelSelectionReceipt? Selection {get;init;}
    public ResearchModelLimitations Limitations {get;init;}=new();
}
public sealed record ControlledOosResult(Guid RunId,string EvidenceClass,string FreezeDigest,string ReservationDigest,HardenedPortfolio Portfolio,
    ResearchModelLimitations Limitations,string Status,string CandidatePrimary,string Phase5,string Digest);
public sealed class ControlledIndependentOos(ControlledResearchAuthority authority,GlobalHoldoutRegistry registry,TimeProvider clock)
{
    public ControlledModelFreeze Freeze(ControlledResearchRequest request,ControlledDevelopmentReport report,string weightId,
        HoldoutReservation reservation,IndependentResearchGrant review)
    {
        TradeSamplePolicyFloor.RequirePolicyFloor(request.Protocol.Samples);
        if(report.InputDigest!=ResearchMath.Digest(request)||report.Digest!=ResearchMath.Digest(report with{Digest=""})||report.EvidenceClass!=request.Input.EvidenceClass)
            throw new InvalidDataException("CONTROLLED_DEVELOPMENT_BINDING_MISMATCH");
        var candidates=report.Development.Folds.Select(f=>f.Candidates.SingleOrDefault(c=>c.Weights.Id==weightId)).ToArray();
        if(candidates.Length<request.Input.Protocol.MinimumFolds||candidates.Any(c=>c is null))throw new InvalidOperationException("ALL_FOLD_COMPARISON_REQUIRED");
        foreach(var candidate in candidates)ResearchGateVerifier.RequireEligible(report.Gates[candidate!.Id],request.Protocol.Samples,request.Input.EvidenceClass);
        if(!report.Robust.Weights.Any(w=>w.WeightSetId==weightId&&w.RobustObjective.Value.HasValue))throw new InvalidOperationException("ROBUST_VALID_TRADE_FOLDS_REQUIRED");
        var saved=registry.ReadReservations().SingleOrDefault(r=>r.Id==reservation.Id);
        if(saved is null||saved.Digest!=reservation.Digest||saved.Scope.RunId!=request.Input.RunId||saved.Scope.EvidenceClass!=request.Input.EvidenceClass||
            saved.Scope.DatasetSnapshotId!=request.Input.DatasetSnapshotId||saved.Scope.Start!=report.Development.Partitions.IndependentOos!.Start||
            saved.Scope.End!=report.Development.Partitions.IndependentOos.End||saved.ReservedAt>request.Protocol.StartedAt)
            throw new InvalidOperationException("PREREGISTERED_SEALED_HOLDOUT_REQUIRED");
        var fold=report.Development.Folds.OrderBy(f=>f.Fold.Train.End).Last();var selected=fold.Candidates.Single(c=>c.Weights.Id==weightId);
        var binding=ResearchMath.Digest(new{Development=report.Digest,weightId,Policy=request.Protocol.Digest,Reservation=reservation.Digest});
        authority.Require(review,"MODEL_FREEZE",request.Input.EvidenceClass,binding);
        var entry=ModelRegistry.Register(request.Input,selected.Weights,fold.FinalParameters);
        var selection=new ModelSelectionReceipt("selection-"+binding[..24],request.Input.RunId,request.Input.EvidenceClass,selected.Id,
            "SELECT_CANDIDATE_REVIEW_ONLY",report.Digest,entry.Digest,clock.GetUtcNow(),"Independent signed development review; no promotion","");
        selection=selection with{Digest=ResearchMath.Digest(selection)};
        var frozen=new ControlledModelFreeze(request.Input.RunId,request.Input.EvidenceClass,selected.Id,report.Digest,report.InputDigest,
            request.Protocol.Digest,selected.Weights,fold.FinalParameters,request.Input.CodeCommitSha,reservation.Digest,clock.GetUtcNow(),review,""){Registry=entry,Selection=selection};
        return frozen with{Digest=ResearchMath.Digest(frozen)};
    }
    public ControlledOosResult Execute(ControlledResearchRequest development,ControlledDevelopmentReport report,ControlledModelFreeze frozen,
        HoldoutReservation reservation,IndependentResearchGrant consent,Func<ControlledResearchRequest> unseal,
        ControlledResearchPipeline pipeline,ModelResearchAuthorization? authorization=null,CancellationToken token=default,
        Func<ControlledResearchRequest,ModelResearchAuthorization>? authorizeUnsealed=null)
    {
        TradeSamplePolicyFloor.RequirePolicyFloor(development.Protocol.Samples);
        var expected=Freeze(development,report,frozen.Weights.Id,reservation,frozen.ReviewerReceipt);
        var replaySelection=expected.Selection! with{SelectedAt=frozen.Selection?.SelectedAt??default,Digest=""};replaySelection=replaySelection with{Digest=ResearchMath.Digest(replaySelection)};
        if(frozen.Selection is null||frozen.Selection.SelectedAt>frozen.FrozenAt||frozen.FrozenAt>clock.GetUtcNow()||
            frozen.Digest!=ResearchMath.Digest(frozen with{Digest=""})||ResearchMath.Digest(expected with{FrozenAt=frozen.FrozenAt,Selection=replaySelection,Digest=""})!=frozen.Digest)
            throw new InvalidDataException("CONTROLLED_FREEZE_IDENTITY_MISMATCH");
        authority.Require(consent,"OOS_EXECUTION",frozen.EvidenceClass,frozen.Digest);
        registry.BeginDisclosure(reservation);
        try {
            token.ThrowIfCancellationRequested();var request=unseal();authorization=authorizeUnsealed?.Invoke(request)??authorization;pipeline.Require(request,authorization);
            if(request.Input.RunId!=development.Input.RunId||request.Input.EvidenceClass!=frozen.EvidenceClass||request.Protocol.Digest!=frozen.PolicyDigest||
                request.Input.CodeCommitSha!=frozen.CodeCommitSha||request.Input.DatasetSnapshotId!=development.Input.DatasetSnapshotId||
                request.Input.FormulaDigest!=development.Input.FormulaDigest||request.Input.ParameterChecksum!=development.Input.ParameterChecksum||
                request.Input.UniverseSnapshotId!=development.Input.UniverseSnapshotId||request.Input.BenchmarkSnapshotId!=development.Input.BenchmarkSnapshotId||
                request.Evidence.CalendarVersion!=development.Evidence.CalendarVersion||
                ResearchMath.Digest(request.Input.Costs)!=ResearchMath.Digest(development.Input.Costs)||ResearchMath.Digest(request.Input.Strategy)!=ResearchMath.Digest(development.Input.Strategy))
                throw new InvalidDataException("OOS_POLICY_OR_DATASET_MISMATCH");
            var period=report.Development.Partitions.IndependentOos!;
            var lineage=reservation.Scope.Lineage.ToLookup(p=>(p.PermanentInstrumentId,p.Session));
            if(request.Input.Bars.Any(b=>b.Date<period.Start||b.Date>period.End)||request.Input.Benchmark.Any(b=>b.Date<period.Start||b.Date>period.End)||
                request.Input.Observations.Any(r=>r.Date<period.Start||r.Date>period.End)||request.Evidence.Execution.Any(e=>
                    !lineage[(e.Bar.Instrument,e.Bar.Date)].Any(p=>p.CanonicalContentDigest==e.Source.PayloadDigest)))
                throw new InvalidDataException("UNSEALED_HOLDOUT_LINEAGE_MISMATCH");
            var rows=ModelComponentCalibration.Transform(ModelWalkForward.Rows(request.Input.Observations,period),frozen.Parameters);
            var signals=rows.Select(r=>new ModelSignal(r.Date,r.Instrument,frozen.Weights.Score(r.Components),r.Components[5],r.SwingEligible,r.AvailableAt)).ToArray();
            var sessions=request.Input.Sessions.Where(d=>d>=period.Start&&d<=period.End).ToArray();
            var result=pipeline.ExecutePortfolio(request,sessions,request.Input.Bars,signals,token,authorization);
            var replay=pipeline.ExecutePortfolio(request,sessions,request.Input.Bars,signals,token,authorization);
            if(result.Digest!=replay.Digest||result.Accounting.Any(a=>a.EquityReconciliationDifference is null||Math.Abs(a.EquityReconciliationDifference.Value)>.000001m))throw new InvalidDataException("OOS_REPLAY_OR_ACCOUNTING_FAILED");
            pipeline.Require(request,authorization);authority.Require(consent,"OOS_EXECUTION",frozen.EvidenceClass,frozen.Digest);
            var valid=TradeSamplePolicyFloor.Classify(request.Protocol.Samples,result.Portfolio.Trades.Count(t=>t.FilledShares>0),result.ClosedCycles,result.UniqueInstruments,result.Coverage);
            var output=new ControlledOosResult(frozen.RunId,frozen.EvidenceClass,frozen.Digest,reservation.Digest,result,new(),valid=="COMPLETED_VALID"?"COMPLETED_REVIEW_REQUIRED":valid,"DENIED_NOT_PROMOTED","LOCKED","");
            output=output with{Digest=ResearchMath.Digest(output)};registry.Complete(reservation,output);return output;
        }catch(Exception ex){registry.Record(reservation,ex is OperationCanceledException?"CANCELLED_CONSUMED":"FAILED_CONSUMED",ex.Message);throw;}
    }
}
