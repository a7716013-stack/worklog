using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public sealed record ModelRegistryEntry(string ModelVersion,string FormulaDigest,string ParameterSetId,string ParameterChecksum,string WeightSetId,
    string WeightSetChecksum,string DatasetSnapshotId,string[] DatasetApprovalIds,string UniverseSnapshotId,string BenchmarkSnapshotId,
    string ResearchProtocolDigest,string StrategyPolicyDigest,string ExecutionCostPolicyDigest,string CodeCommitSha,string Digest);
public sealed record ModelSelectionReceipt(string Id,Guid RunId,string EvidenceClass,string CandidateId,string Decision,string DevelopmentDigest,
    string RegistryDigest,DateTimeOffset SelectedAt,string Rationale,string Digest);
public sealed record ModelFreezeReceipt(ModelRegistryEntry Registry,WeightSet Weights,ModelSelectionReceipt Selection,
    CandidateFreezeReceipt GovernanceReceipt,string EvidenceClass,string Digest)
{
    public ModelComponentParameter[] Parameters {get;init;}=[];
}
public static class ModelRegistry
{
    public static ModelRegistryEntry Register(ModelResearchInput input,WeightSet weights,ModelComponentParameter[] parameters)
    {
        weights.Validate(new());
        ModelComponentCalibration.Transform([],parameters);var checksum=ResearchMath.Digest(new{RawParameters=input.ParameterChecksum,FittedParameters=parameters});
        var entry=new ModelRegistryEntry("TrainCalibratedComponents-ResearchWeights-v1",ModelComponentCalibration.FormulaDigest(input.FormulaDigest),"parameter-"+checksum[..24],
            checksum,weights.Id,weights.Checksum,input.DatasetSnapshotId,input.ApprovalIds,input.UniverseSnapshotId,input.BenchmarkSnapshotId,
            ResearchMath.Digest(input.Protocol),ResearchMath.Digest(input.Strategy),input.Costs.Digest,input.CodeCommitSha,"");
        return entry with{Digest=ResearchMath.Digest(entry)};
    }
    public static ModelFreezeReceipt Freeze(ModelResearchInput input,ModelResearchReport report,string candidateId,DateTimeOffset at,string rationale,bool syntheticRehearsal=false)
    {
        if(input.EvidenceClass=="RealApproved")throw new InvalidOperationException("CONTROLLED_REAL_FREEZE_REQUIRED");
        if(report.InputDigest!=ResearchMath.Digest(input)||report.OutputDigest!=ResearchMath.Digest(report with{OutputDigest=""})||
            report.Partitions.Status!="READY"||report.Partitions.IndependentOos is null||at<input.StartedAt||DateOnly.FromDateTime(at.UtcDateTime)>=report.Partitions.IndependentOos.Start||
            string.IsNullOrWhiteSpace(rationale)||input.EvidenceClass=="Synthetic"&&!syntheticRehearsal||input.EvidenceClass!="Synthetic"&&syntheticRehearsal)
            throw new InvalidOperationException("INVALID_SELECTION_OR_SYNTHETIC_REAL_SELECTION_DENIED");
        var candidate=report.Folds.SelectMany(f=>f.Candidates).SingleOrDefault(c=>c.Id==candidateId)??throw new ArgumentException("UNKNOWN_CANDIDATE");
        if(ModelResearchAnalysis.Compare(report).Single(c=>c.WeightSetId==candidate.Weights.Id).Status!="COMPARABLE_ALL_FOLDS")throw new InvalidOperationException("ALL_FOLD_COMPARISON_REQUIRED");
        if(candidate.Quality.Score is null||!MultiObjectiveEvaluation.RequiredGates.All(g=>candidate.Quality.HardGates.GetValueOrDefault(g)))throw new InvalidOperationException("CANDIDATE_HARD_GATES_FAILED");
        // Final deployment candidate uses the latest preregistered development fold's Train fit.
        var finalFold=report.Folds.OrderBy(f=>f.Fold.Train.End).Last();
        candidate=finalFold.Candidates.Single(c=>c.Weights.Id==candidate.Weights.Id);
        var registry=Register(input,candidate.Weights,finalFold.FinalParameters);
        // Development identity explicitly excludes OOS prices, outcomes and distributions.
        var development=ResearchMath.Digest(new{input.Hypothesis,input.Protocol,Folds=report.Folds,report.Pareto});
        var selection=new ModelSelectionReceipt("selection-"+development[..24],input.RunId,input.EvidenceClass,candidate.Id,
            syntheticRehearsal?"SYNTHETIC_REHEARSAL":"SELECT_CANDIDATE",development,registry.Digest,at,rationale,"");
        selection=selection with{Digest=ResearchMath.Digest(selection)};
        var predictive=candidate.Predictive;
        var fold=report.Folds.Single(f=>f.Fold.Id==candidate.Fold);
        var rawRows=ModelWalkForward.Rows(input.Observations,fold.Fold.Validation).Where(r=>r.Components.All(v=>v.HasValue)).ToArray();
        var common=ModelComponentCalibration.Transform(rawRows,fold.FinalParameters);
        var baselineWeights=WeightSet.Create(WeightOptimizer.Presets[0],new());
        var candidateScores=common.Select(r=>candidate.Weights.Score(r.Components)!.Value).ToArray();
        var baselineScores=rawRows.Select(r=>baselineWeights.Score(r.Components)!.Value).ToArray();
        var correlation=ResearchMath.Correlation(candidateScores,baselineScores);
        var evidence=new ComparisonEvidence(predictive.Coverage,predictive.Ic,predictive.RankIc,predictive.QuantileSpread,predictive.Stability,
            candidateScores.Length==0?null:(decimal)candidateScores.Count(x=>x<=0||x>=100)/candidateScores.Length,correlation,6);
        var baselinePredictive=ModelWalkForward.Predict(ModelWalkForward.Rows(input.Observations,fold.Fold.Validation),baselineWeights,input.Protocol);
        var baselineEvidence=new ComparisonEvidence(baselinePredictive.Coverage,baselinePredictive.Ic,baselinePredictive.RankIc,baselinePredictive.QuantileSpread,
            baselinePredictive.Stability,baselineScores.Length==0?null:(decimal)baselineScores.Count(x=>x<=0||x>=100)/baselineScores.Length,correlation,6);
        var identity=new ResearchIdentity(registry.ModelVersion,registry.FormulaDigest,registry.ParameterSetId,registry.ParameterChecksum,
            input.EvidenceClass=="Synthetic"?"SYNTHETIC_REHEARSAL_NOT_APPROVAL":ResearchMath.Digest(input.ApprovalIds),registry.DatasetSnapshotId,
            registry.UniverseSnapshotId,registry.BenchmarkSnapshotId,"registered-calendar","PIT-v1",input.Protocol.Version,registry.CodeCommitSha);
        var comparison=new CandidateComparison(candidate.Id,input.Hypothesis.CandidateHypothesisId,"V3EvidenceCandidate-v1",registry.ModelVersion,identity,
            baselineEvidence,evidence,input.Hypothesis.DevelopmentScope,at,"SELECT_CANDIDATE",rationale);
        var governance=CandidateGovernance.Freeze(input.Hypothesis,comparison,at,report.Partitions.IndependentOos.Start);
        var frozen=new ModelFreezeReceipt(registry,candidate.Weights,selection,governance,input.EvidenceClass,""){Parameters=finalFold.FinalParameters};return frozen with{Digest=ResearchMath.Digest(frozen)};
    }
    public static void ValidateFreeze(ModelResearchInput input,ModelFreezeReceipt receipt)
    {
        if(receipt.Digest!=ResearchMath.Digest(receipt with{Digest=""})||receipt.Registry.Digest!=ResearchMath.Digest(receipt.Registry with{Digest=""})||
            receipt.Selection.Digest!=ResearchMath.Digest(receipt.Selection with{Digest=""})||receipt.GovernanceReceipt.ReceiptDigest!=ResearchMath.Digest(receipt.GovernanceReceipt with{ReceiptDigest=""})||
            ResearchMath.Digest(receipt.Registry)!=ResearchMath.Digest(Register(input,receipt.Weights,receipt.Parameters))||
            receipt.Selection.RunId!=input.RunId||receipt.Selection.RegistryDigest!=receipt.Registry.Digest||receipt.EvidenceClass!=input.EvidenceClass)
            throw new InvalidDataException("FREEZE_IDENTITY_MISMATCH");
        if(input.EvidenceClass=="RealApproved"&&receipt.Selection.Decision!="SELECT_CANDIDATE")throw new InvalidOperationException("REAL_SELECTION_REQUIRED");
    }
}
