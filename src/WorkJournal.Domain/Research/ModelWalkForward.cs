using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;

public sealed record ModelObservation(DateOnly Date,string Instrument,decimal?[] Components,DateTimeOffset AvailableAt,
    decimal? Outcome,DateOnly? LabelEnd,bool? SwingEligible);
public sealed record ModelResearchProtocol(string Version,DateTimeOffset RegisteredAt,int Warmup=250,int Train=252,int Validation=63,
    int RollingStep=63,int Horizon=20,int Embargo=20,int MinimumFolds=4,int IndependentOos=126,int InnerValidation=63,
    int MinimumCrossSection=10,int MinimumPairs=200,int MinimumDates=20);
public sealed record ModelFold(string Id,ResearchPeriod Train,ResearchPeriod InnerFit,ResearchPeriod InnerValidation,ResearchPeriod Validation);
public sealed record ModelPartitionPlan(ModelFold[] Folds,ResearchPeriod? IndependentOos,string Status,string[] Reasons);
public sealed record CalibrationDiagnosticRecord(string FeatureCode,string FoldId,string Method,int SampleCount,int UniqueCount,string[] BlockingReasons,string InputDigest);
public sealed record ModelResearchInput(Guid RunId,string CodeCommitSha,string WorkingTreeDigest,string EvidenceClass,DateTimeOffset StartedAt,
    string SourceDigest,string FormulaDigest,string ParameterChecksum,string DatasetSnapshotId,string[] ApprovalIds,string UniverseSnapshotId,string BenchmarkSnapshotId,
    CandidateHypothesis Hypothesis,ModelResearchProtocol Protocol,WeightSearchRequest[] Searches,PortfolioPolicy Strategy,ExecutionCostPolicy Costs,
    DateOnly[] Sessions,ModelObservation[] Observations,ResearchBar[] Bars,BenchmarkReturn[] Benchmark)
{
    public CalibrationDiagnosticRecord[] Diagnostics {get;init;}=[];
}
public sealed record ModelPredictiveMetrics(int ObservationCount,int PairCount,int ValidDates,decimal Coverage,decimal? Ic,decimal? RankIc,
    decimal? IcIr,decimal? QuantileSpread,decimal? Stability,decimal? IcStandardError,string[] Reasons);
public sealed record ModelCandidateResult(string Id,string Fold,string Method,WeightSet Weights,ModelPredictiveMetrics Predictive,
    PortfolioResult Backtest,PerformanceReport Performance,ModelQuality Quality);
public sealed record ModelFoldResult(ModelFold Fold,WeightSearchResult[] Searches,string TrainDigest,ModelCandidateResult[] Candidates,string? SelectedByInnerTrain)
{
    public ModelComponentParameter[] InnerParameters {get;init;}=[];
    public ModelComponentParameter[] FinalParameters {get;init;}=[];
}
public sealed record ModelResearchReport(Guid RunId,string EvidenceClass,string CodeCommitSha,string InputDigest,string OutputDigest,
    ModelPartitionPlan Partitions,ModelFoldResult[] Folds,string[] Pareto,string Selection,string RealOos,string CandidatePrimary,string Phase5)
{
    public CalibrationDiagnosticRecord[] Diagnostics {get;init;}=[];
    public ThresholdResearchResult[] Thresholds {get;init;}=[];
    public RegimeResearchResult[] Regimes {get;init;}=[];
    public ModelComparisonSummary[] Comparison {get;init;}=[];
}

public static class ModelWalkForward
{
    public static ModelPartitionPlan Partition(ModelResearchProtocol p,DateOnly[] sessions)
    {
        if(p.Warmup<250||p.Train<252||p.Validation<63||p.RollingStep<63||p.Horizon<1||p.Embargo<0||p.MinimumFolds<4||p.IndependentOos<126||
            p.InnerValidation<20||p.InnerValidation+p.Embargo+p.Horizon>=p.Train||p.MinimumCrossSection<10||p.MinimumPairs<200||p.MinimumDates<20||
            sessions.Length==0||!sessions.SequenceEqual(sessions.Distinct().Order()))throw new ArgumentException("INVALID_WALK_FORWARD_PROTOCOL");
        var folds=new List<ModelFold>();int oosStart=sessions.Length-p.IndependentOos;int latestValidationEnd=oosStart-p.Embargo-1;
        for(int start=p.Warmup;start+p.Train+p.Embargo+p.Validation-1<=latestValidationEnd;start+=p.RollingStep) {
            int trainEnd=start+p.Train-1,innerStart=trainEnd-p.InnerValidation+1,innerEnd=innerStart-p.Embargo-1,validationStart=trainEnd+p.Embargo+1;
            folds.Add(new("F"+(folds.Count+1),new(sessions[start],sessions[trainEnd]),new(sessions[start],sessions[innerEnd]),
                new(sessions[innerStart],sessions[trainEnd]),new(sessions[validationStart],sessions[validationStart+p.Validation-1])));
        }
        var sufficient=folds.Count>=p.MinimumFolds;
        return new(folds.ToArray(),oosStart>=0?new(sessions[oosStart],sessions[^1]):null,sufficient?"READY":"INSUFFICIENT",sufficient?[]:["INSUFFICIENT_HISTORY_FOR_REGISTERED_FOLDS_AND_OOS"]);
    }
    public static ModelObservation[] Rows(ModelObservation[] rows,ResearchPeriod period)=>rows.Where(r=>r.Date>=period.Start&&r.Date<=period.End)
        .Select(r=>r.LabelEnd is null||r.LabelEnd>period.End?r with{Outcome=null}:r).OrderBy(r=>r.Date).ThenBy(r=>r.Instrument,StringComparer.Ordinal).ToArray();
    public static ModelPredictiveMetrics Predict(ModelObservation[] rows,WeightSet weights,ModelResearchProtocol policy)
    {
        var scores=rows.Select(r=>new{Row=r,Score=weights.Score(r.Components)}).ToArray();
        var daily=scores.GroupBy(x=>x.Row.Date).Select(g=>g.Where(x=>x.Score.HasValue&&x.Row.Outcome.HasValue).ToArray()).Where(g=>g.Length>=policy.MinimumCrossSection).ToArray();
        var ic=daily.Select(g=>ResearchMath.Correlation(g.Select(x=>x.Score!.Value).ToArray(),g.Select(x=>x.Row.Outcome!.Value).ToArray())).Where(x=>x.HasValue).Select(x=>x!.Value).ToArray();
        var rank=daily.Select(g=>ResearchMath.RankIc(g.Select(x=>x.Score!.Value).ToArray(),g.Select(x=>x.Row.Outcome!.Value).ToArray())).Where(x=>x.HasValue).Select(x=>x!.Value).ToArray();
        var spreads=daily.Select(g=>{
            var q=ResearchMath.Quantiles(g.Select(x=>x.Score!.Value).ToArray(),5);
            var low=ResearchMath.Mean(g.Where((x,i)=>q[i]==1).Select(x=>x.Row.Outcome!.Value));
            var high=ResearchMath.Mean(g.Where((x,i)=>q[i]==5).Select(x=>x.Row.Outcome!.Value));return high-low;
        }).Where(x=>x.HasValue).Select(x=>x!.Value).ToArray();
        int pairs=daily.Sum(g=>g.Length);var reasons=new List<string>();
        if(pairs<policy.MinimumPairs)reasons.Add("INSUFFICIENT_OUTCOME_PAIRS");if(daily.Length<policy.MinimumDates)reasons.Add("INSUFFICIENT_USABLE_DATES");
        var sd=ResearchMath.StdDev(ic);if(sd is null or 0)reasons.Add("CONSTANT_OR_INSUFFICIENT_IC");
        bool enough=pairs>=policy.MinimumPairs&&daily.Length>=policy.MinimumDates;
        return new(rows.Length,pairs,daily.Length,rows.Length==0?0:(decimal)scores.Count(x=>x.Score.HasValue)/rows.Length,
            enough?ResearchMath.Mean(ic):null,enough?ResearchMath.Mean(rank):null,enough&&sd>0?ResearchMath.Mean(ic)/sd:null,
            enough?ResearchMath.Mean(spreads):null,enough&&rank.Length>0?(decimal)rank.Count(x=>x>0)/rank.Length:null,
            enough&&ic.Length>1?sd/(decimal)Math.Sqrt(ic.Length):null,reasons.ToArray());
    }
    public static ModelResearchReport Run(ModelResearchInput input,bool currentRightsValidated=false,CancellationToken cancellationToken=default)
    {
        if(input.EvidenceClass=="RealApproved")throw new InvalidOperationException("CONTROLLED_REAL_RESEARCH_WORKFLOW_REQUIRED");
        return RunCore(input,currentRightsValidated,cancellationToken,null);
    }
    public static ModelResearchReport RunControlled(ModelResearchInput input,ControlledDevelopmentContext context,CancellationToken cancellationToken=default)
    {
        TradeSamplePolicyFloor.RequirePolicyFloor(context.Protocol.Samples);context.Protocol.Validate();
        if(context.Partitions.Status!="READY"||context.Partitions.IndependentOos is null||context.Partitions.Folds.Length<input.Protocol.MinimumFolds)
            throw new InvalidOperationException("INSUFFICIENT_REGISTERED_PARTITIONS");
        var last=context.Partitions.Folds.Max(f=>f.Validation.End);
        if(input.Observations.Any(r=>r.Date>last||r.LabelEnd>last&&r.Outcome.HasValue)||input.Bars.Any(b=>b.Date>last))
            throw new InvalidOperationException("SEALED_OOS_MUST_NOT_ENTER_DEVELOPMENT");
        return RunCore(input,true,cancellationToken,context);
    }
    private static ModelResearchReport RunCore(ModelResearchInput input,bool currentRightsValidated,CancellationToken cancellationToken,ControlledDevelopmentContext? context)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if(input.RunId==Guid.Empty||input.CodeCommitSha.Length!=40||!input.CodeCommitSha.All(Uri.IsHexDigit)||string.IsNullOrWhiteSpace(input.WorkingTreeDigest)||
            input.EvidenceClass is not ("Synthetic" or "RealApproved")||input.Protocol.RegisteredAt>=input.StartedAt||input.Hypothesis.CreatedAt>input.Protocol.RegisteredAt||
            !input.Hypothesis.CreatedBeforeEvaluation||input.Searches.Length==0||input.Searches.Any(s=>s.RegisteredAt>input.Protocol.RegisteredAt)||
            input.Observations.GroupBy(r=>(r.Date,r.Instrument)).Any(g=>g.Count()>1)||input.Observations.Any(r=>r.Components.Length!=6||
                r.AvailableAt>new DateTimeOffset(r.Date.ToDateTime(TimeOnly.MaxValue),TimeSpan.Zero)||r.LabelEnd<=r.Date)||
            new[]{input.SourceDigest,input.FormulaDigest,input.ParameterChecksum,input.DatasetSnapshotId,input.UniverseSnapshotId,input.BenchmarkSnapshotId}.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("INVALID_VERSIONED_MODEL_RESEARCH_INPUT");
        if(input.EvidenceClass=="RealApproved"&&!currentRightsValidated)throw new InvalidOperationException("CURRENT_REAL_RESEARCH_AUTHORIZATION_REQUIRED");
        if(input.EvidenceClass=="Synthetic"&&input.ApprovalIds.Length!=0)throw new ArgumentException("SYNTHETIC_CANNOT_CLAIM_APPROVAL");
        var indexes=input.Sessions.Select((date,index)=>(date,index)).ToDictionary(x=>x.date,x=>x.index);
        if(input.Observations.Any(r=>!indexes.ContainsKey(r.Date)||r.Outcome.HasValue&&r.LabelEnd is null||
            r.LabelEnd is {} end&&(indexes[r.Date]+input.Protocol.Horizon>=input.Sessions.Length||input.Sessions[indexes[r.Date]+input.Protocol.Horizon]!=end)))
            throw new ArgumentException("OUTCOME_HORIZON_OR_CALENDAR_MISMATCH");
        var partitions=context?.Partitions??Partition(input.Protocol,input.Sessions);var results=new List<ModelFoldResult>();
        foreach(var fold in partitions.Folds) {
            cancellationToken.ThrowIfCancellationRequested();
            var train=Rows(input.Observations,fold.Train);
            var innerParameters=ModelComponentCalibration.Fit(input.Observations,fold.InnerFit,fold.InnerValidation.Start,input.Protocol);
            var inner=ModelComponentCalibration.Transform(Rows(input.Observations,fold.InnerValidation),innerParameters);
            // Inner fits exclude the inner validation labels; final outer fits use Train only.
            var searches=input.Searches.Select(s=>WeightOptimizer.Search(s,w=>Predict(inner,w,input.Protocol).RankIc)).ToArray();
            var finalParameters=ModelComponentCalibration.Fit(input.Observations,fold.Train,fold.Validation.Start,input.Protocol);
            var validation=ModelComponentCalibration.Transform(Rows(input.Observations,fold.Validation),finalParameters);var candidates=new List<ModelCandidateResult>();
            foreach(var entry in searches.SelectMany(s=>s.Attempts.Select(a=>(s.Request.Method,Attempt:a))).GroupBy(x=>x.Attempt.Weights.Checksum).Select(g=>g.First())) {
                cancellationToken.ThrowIfCancellationRequested();
                var w=entry.Attempt.Weights;var predictive=Predict(validation,w,input.Protocol);
                var signals=validation.Select(r=>new ModelSignal(r.Date,r.Instrument,w.Score(r.Components),r.Components[5],r.SwingEligible,r.AvailableAt)).ToArray();
                var sessions=input.Sessions.Where(d=>d>=fold.Validation.Start&&d<=fold.Validation.End).ToArray();
                var bars=input.Bars.Where(b=>b.Date>=fold.Validation.Start&&b.Date<=fold.Validation.End).ToArray();
                var hardened=context?.Execute(sessions,bars,signals);
                var backtest=hardened?.Portfolio??ResearchPortfolio.Run(input.Strategy,input.Costs,sessions,bars,signals);
                var perf=PortfolioAnalytics.Calculate(backtest,input.Benchmark,input.Strategy.InitialCapital);
                var metrics=new Dictionary<string,NumericMetric>(perf.Metrics){["RankIC"]=new(predictive.RankIc,predictive.RankIc is null?"INSUFFICIENT":null),
                    ["Coverage"]=new(predictive.Coverage,null),["Stability"]=new(predictive.Stability,predictive.Stability is null?"INSUFFICIENT":null)};
                var gates=MultiObjectiveEvaluation.RequiredGates.ToDictionary(g=>g,g=>g switch {
                    "ProviderRights" or "DatasetEligibility"=>input.EvidenceClass=="Synthetic"||currentRightsValidated,
                    "ComponentCompleteness"=>predictive.Coverage==1,"SampleSufficiency"=>predictive.PairCount>=input.Protocol.MinimumPairs&&predictive.ValidDates>=input.Protocol.MinimumDates,
                    "ExecutionCostIntegrity"=>backtest.CostDigest==input.Costs.Digest,"ReplayIntegrity"=>context is null&&backtest.Digest==ResearchPortfolio.Run(input.Strategy,input.Costs,sessions,bars,signals).Digest,
                    // Legacy report reproduction only. Controlled 4W2 eligibility uses ResearchGateVerifier instead.
                    "PitIntegrity" or "PartitionIsolation"=>true,_=>false});
                string id=fold.Id+"/"+w.Id;candidates.Add(new(id,fold.Id,entry.Method,w,predictive,backtest,perf,MultiObjectiveEvaluation.Evaluate(id,gates,metrics)));
                if(context is not null) {
                    var replay=context.Execute(sessions,bars,signals);
                    var verified=context.Verify(id,fold,predictive,hardened!,replay);
                    context.Gates.Add(id,verified);
                    bool eligible=verified.Gates.All(g=>g.Status=="PASS");
                    var mapped=MultiObjectiveEvaluation.RequiredGates.ToDictionary(g=>g,g=>eligible&&verified.Gates.Single(x=>x.GateCode==(g=="PitIntegrity"?"PITIntegrity":g)).Status=="PASS");
                    candidates[^1]=candidates[^1] with{Quality=MultiObjectiveEvaluation.Evaluate(id,mapped,metrics)};
                }
            }
            var selected=searches.SelectMany(s=>s.Attempts).Where(a=>a.Objective.HasValue).OrderByDescending(a=>a.Objective).ThenBy(a=>a.Weights.Id,StringComparer.Ordinal).FirstOrDefault();
            results.Add(new ModelFoldResult(fold,searches,ResearchMath.Digest(new{Train=train,Protocol=input.Protocol,Searches=input.Searches}),candidates.ToArray(),selected?.Weights.Id)
                {InnerParameters=innerParameters,FinalParameters=finalParameters});
        }
        var report=new ModelResearchReport(input.RunId,input.EvidenceClass,input.CodeCommitSha,ResearchMath.Digest(input),"",partitions,results.ToArray(),
            MultiObjectiveEvaluation.Pareto(results.SelectMany(f=>f.Candidates).Select(c=>c.Quality).ToArray()),"INSUFFICIENT","NOT_RUN","DENIED_NOT_PROMOTED","LOCKED");
        // Legacy threshold sweeps use v1 execution. Controlled research runs only its registered V2 policy;
        // alternative threshold policies must be separately registered, not silently backtested with v1.
        report=report with{Diagnostics=input.Diagnostics,Thresholds=context is null?ModelResearchAnalysis.Thresholds(input,report):[],Regimes=ModelResearchAnalysis.Regimes(input,report),Comparison=ModelResearchAnalysis.Compare(report)};
        return report with{OutputDigest=ResearchMath.Digest(report)};
    }
}
