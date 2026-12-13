using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;

public sealed record ControlledDevelopmentReport(Guid RunId,string Version,string EvidenceClass,string CodeCommitSha,string InputDigest,
    ModelResearchReport Development,Dictionary<string,ResearchGateEvidenceSet> Gates,RobustWeightReport Robust,ChampionComparison[] Comparison,
    ResearchModelLimitations Limitations,string Status,string CandidatePrimary,string Phase5,string Digest)
{
    public DateTimeOffset EvidenceEvaluatedAt {get;init;}
}

public sealed class ControlledResearchPipeline(ControlledResearchAuthority authority,TimeProvider clock,GlobalHoldoutRegistry? holdouts=null)
{
    public void Require(ControlledResearchRequest request,ModelResearchAuthorization? componentAuthorization)
    {
        TradeSamplePolicyFloor.RequirePolicyFloor(request.Protocol.Samples);request.Protocol.Validate();
        if(request.Protocol.StartedAt>clock.GetUtcNow()||request.Input.StartedAt>clock.GetUtcNow())throw new InvalidOperationException("RESEARCH_START_TIME_NOT_REACHED");
        if(!request.Protocol.Version.StartsWith("Phase4W2",StringComparison.Ordinal))throw new InvalidOperationException("VERSIONED_CONTROLLED_PROTOCOL_REQUIRED");
        if(request.Input.EvidenceClass=="RealApproved") {
            if(componentAuthorization is null)throw new InvalidOperationException("CURRENT_REAL_RESEARCH_AUTHORIZATION_REQUIRED");
            componentAuthorization.Require(request.Input);
        }else if(request.Input.EvidenceClass!="Synthetic"||request.Input.ApprovalIds.Length==0)throw new InvalidOperationException("ISOLATED_APPROVED_ENGINEERING_FIXTURE_REQUIRED");
        authority.Require(request.DatasetGrant,"DATASET",request.Input.EvidenceClass,ResearchMath.Digest(new{request.Input,request.Protocol,request.Evidence.Digest}));
        authority.Require(request.ExecutionGrant,"EXECUTION_METADATA",request.Input.EvidenceClass,ResearchMath.Digest(request.Evidence.Execution));
        authority.Require(request.LegacyGrant,"LEGACY_INPUT",request.Input.EvidenceClass,ResearchMath.Digest(request.LegacyObservations));
        if(request.LegacyObservations.Length==0||ResearchMath.Digest(ControlledLegacyAdapter.Calculate(request.LegacyObservations))!=ResearchMath.Digest(request.LegacySignals))
            throw new InvalidDataException("LEGACY_CALCULATOR_BINDING_MISMATCH");
        authority.RequireArchives(request.Evidence);HistoricalExecutionValidator.Require(request.Evidence,request.Input);
        new ApprovedCorporateActionAdapter(authority).Adapt(request);
    }
    public HardenedPortfolio ExecutePortfolio(ControlledResearchRequest request,DateOnly[] sessions,ResearchBar[] bars,ModelSignal[] signals,CancellationToken token=default,ModelResearchAuthorization? authorization=null)
    {
        Require(request,authorization);
        var actions=new ApprovedCorporateActionAdapter(authority).Adapt(request);
        return ResearchPortfolio.Run(request.Input.Strategy,request.Input.Costs,sessions,bars,signals,request.Protocol,actions,request.Evidence.Sectors,token);
    }
    public ControlledDevelopmentReport Develop(ControlledResearchRequest request,ModelResearchAuthorization? authorization=null,CancellationToken token=default,DateTimeOffset? replayEvidenceTime=null)
    {
        Require(request,authorization);var input=request.Input;
        var partitions=ModelWalkForward.Partition(input.Protocol,input.Sessions);
        if(partitions.Status!="READY")throw new InvalidOperationException("INSUFFICIENT_REGISTERED_PARTITIONS");
        var reservation=request.Holdout??throw new InvalidOperationException("PREREGISTERED_SEALED_HOLDOUT_REQUIRED");
        var saved=holdouts?.ReadReservations().SingleOrDefault(r=>r.Id==reservation.Id);
        if(saved is null||saved.Digest!=reservation.Digest||saved.Scope.RunId!=input.RunId||saved.Scope.EvidenceClass!=input.EvidenceClass||
            saved.Scope.DatasetSnapshotId!=input.DatasetSnapshotId||saved.Scope.Start!=partitions.IndependentOos!.Start||saved.Scope.End!=partitions.IndependentOos.End||
            saved.ReservedAt>request.Protocol.StartedAt)throw new InvalidOperationException("PREREGISTERED_SEALED_HOLDOUT_REQUIRED");
        authority.Require(request.HoldoutGrant??throw new InvalidOperationException("HOLDOUT_REVIEW_REQUIRED"),"HOLDOUT",input.EvidenceClass,ResearchMath.Digest(saved.Scope));
        var last=partitions.Folds.Max(f=>f.Validation.End);
        if(input.Bars.Any(b=>b.Date>last)||input.Benchmark.Any(b=>b.Date>last)||input.Observations.Any(r=>r.Date>last||r.Outcome.HasValue&&r.LabelEnd>last)||
            request.LegacyObservations.Any(o=>o.Quote.Date>last||o.History.Bars.Any(b=>b.Date>last)||o.Events.Any(e=>DateOnly.FromDateTime(e.PublishedAt.UtcDateTime)>last)))
            throw new InvalidOperationException("SEALED_OOS_MUST_NOT_ENTER_DEVELOPMENT");
        var identity=ResearchMath.Digest(request);var verifiedAt=replayEvidenceTime??clock.GetUtcNow();
        var approvedActions=new ApprovedCorporateActionAdapter(authority).Adapt(request);
        HardenedPortfolio Execute(DateOnly[] sessions,ResearchBar[] bars,ModelSignal[] signals) {
            token.ThrowIfCancellationRequested();
            authority.Require(request.CorporateActionGrant,"CORPORATE_ACTION",input.EvidenceClass,ResearchMath.Digest(request.Evidence.CorporateActions));
            return ResearchPortfolio.Run(input.Strategy,input.Costs,sessions,bars,signals,request.Protocol,approvedActions,request.Evidence.Sectors,token);
        }
        var context=new ControlledDevelopmentContext(request.Protocol,partitions,
            Execute,
            (candidate,fold,metrics,result,replay)=> {
                bool Cohort() {
                    var keys=ModelWalkForward.Rows(input.Observations,fold.Validation).Where(r=>r.Components.All(x=>x.HasValue)).Select(r=>(r.Date,r.Instrument)).ToHashSet();
                    return keys.Count>0&&new[]{"LegacyRadar","LegacySwing"}.All(model=>request.LegacySignals.TryGetValue(model,out var signals)&&
                        keys.All(k=>signals.Count(s=>s.Date==k.Date&&s.Instrument==k.Instrument&&s.Score.HasValue)==1));
                }
                bool Rights(){authority.Require(request.DatasetGrant,"DATASET",input.EvidenceClass,ResearchMath.Digest(new{request.Input,request.Protocol,request.Evidence.Digest}));return true;}
                bool Pit(){HistoricalExecutionValidator.Require(request.Evidence,input);return true;}
                var checks=new Dictionary<string,Func<bool>> {
                    ["ProviderRights"]=Rights,["DatasetEligibility"]=Rights,["PITIntegrity"]=Pit,
                    ["ComponentCompleteness"]=()=>metrics.Coverage>=request.Protocol.Samples.MinimumCoverage,
                    ["SampleSufficiency"]=()=>metrics.PairCount>=input.Protocol.MinimumPairs&&metrics.ValidDates>=input.Protocol.MinimumDates,
                    ["PartitionIsolation"]=()=>fold.InnerFit.End<fold.InnerValidation.Start&&fold.Train.End<fold.Validation.Start&&fold.Validation.End<partitions.IndependentOos!.Start,
                    ["ExecutionCostIntegrity"]=()=>result.Portfolio.CostDigest==input.Costs.Digest&&result.Accounting.All(a=>a.EquityReconciliationDifference is {} d&&Math.Abs(d)<=.000001m),
                    ["ReplayIntegrity"]=()=>result.Digest==replay.Digest,["ExecutionMetadataEligibility"]=Pit,
                    ["CorporateActionEligibility"]=()=>{new ApprovedCorporateActionAdapter(authority).Adapt(request);return true;},
                    ["TradeSampleValidity"]=()=>TradeSamplePolicyFloor.Classify(request.Protocol.Samples,result.Portfolio.Trades.Count(t=>t.FilledShares>0),result.ClosedCycles,result.UniqueInstruments,result.Coverage)=="COMPLETED_VALID",
                    ["ComparisonCohortIntegrity"]=Cohort
                };
                return ResearchGateVerifier.Assemble(input.RunId,input.EvidenceClass,identity,ResearchGateVerifier.Required.Select(code=>
                    ResearchGateVerifier.Verify(code,input.RunId,input.EvidenceClass,identity,verifiedAt,checks.GetValueOrDefault(code),[request.Evidence.Digest,result.Digest,replay.Digest])).ToArray());
            });
        // The legacy synthetic no-approval invariant remains intact; the signed engineering fixture is
        // validated above, then uses an isolated synthetic numerical identity with no production approval claim.
        var calculation=input.EvidenceClass=="Synthetic"?input with{ApprovalIds=[]}:input;
        var report=ModelWalkForward.RunControlled(calculation,context,token);
        var robust=RobustWeightResearch.Run(calculation,report,request.Protocol,token);
        var comparisons=new List<ChampionComparison>();
        foreach(var fold in report.Folds) {
            var raw=ModelWalkForward.Rows(input.Observations,fold.Fold.Validation);
            var signals=request.LegacySignals.ToDictionary(x=>x.Key,x=>x.Value.Where(s=>s.Date>=fold.Fold.Validation.Start&&s.Date<=fold.Fold.Validation.End).ToArray());
            var baseline=WeightSet.Create(WeightOptimizer.Presets[0],new());
            signals["Candidate-v1"]=raw.Select(r=>new ModelSignal(r.Date,r.Instrument,baseline.Score(r.Components),r.Components[5],r.SwingEligible,r.AvailableAt)).ToArray();
            var winner=fold.Candidates.SingleOrDefault(c=>c.Weights.Id==fold.SelectedByInnerTrain);
            if(winner is not null)signals["ResearchCandidate"]=ModelComponentCalibration.Transform(raw,fold.FinalParameters).Select(r=>new ModelSignal(r.Date,r.Instrument,winner.Weights.Score(r.Components),r.Components[5],r.SwingEligible,r.AvailableAt)).ToArray();
            comparisons.AddRange(ControlledComparison.Run(request,fold.Fold,signals,Execute));
        }
        Require(request,authorization);
        bool valid=context.Gates.Count>0&&context.Gates.Values.All(g=>g.Gates.All(x=>x.Status=="PASS"));
        var result=new ControlledDevelopmentReport(input.RunId,"3.3.7",input.EvidenceClass,input.CodeCommitSha,identity,report,context.Gates,robust,comparisons.ToArray(),new(),
            valid?"COMPLETED_VALID":"RESEARCH_INSUFFICIENT","DENIED_NOT_PROMOTED","LOCKED",""){EvidenceEvaluatedAt=verifiedAt};
        return result with{Digest=ResearchMath.Digest(result)};
    }
}

public static class ControlledComparison
{
    public static ChampionComparison[] Run(ControlledResearchRequest request,ModelFold fold,Dictionary<string,ModelSignal[]> models,
        Func<DateOnly[],ResearchBar[],ModelSignal[],HardenedPortfolio> execute)
    {
        var input=request.Input;var rows=ModelWalkForward.Rows(input.Observations,fold.Validation).ToDictionary(r=>(r.Date,r.Instrument));
        var common=rows.Keys.Where(k=>models.Values.All(a=>a.Count(s=>s.Date==k.Date&&s.Instrument==k.Instrument&&s.Score.HasValue)==1)).ToHashSet();
        var cohort=ResearchMath.Digest(common.OrderBy(k=>k.Date).ThenBy(k=>k.Instrument).ToArray());var result=new List<ChampionComparison>();
        var dates=input.Sessions.Where(d=>d>=fold.Validation.Start&&d<=fold.Validation.End).ToArray();
        foreach(var model in models)foreach(var mode in new[]{"ScoreOnly","EndToEnd"}) {
            var signals=model.Value.Where(s=>common.Contains((s.Date,s.Instrument))).ToArray();
            var ranks=signals.GroupBy(s=>s.Date).Select(g=>g.Where(s=>rows[(s.Date,s.Instrument)].Outcome.HasValue).ToArray()).Where(g=>g.Length>=input.Protocol.MinimumCrossSection)
                .Select(g=>ResearchMath.RankIc(g.Select(s=>s.Score!.Value).ToArray(),g.Select(s=>rows[(s.Date,s.Instrument)].Outcome!.Value).ToArray())).Where(x=>x.HasValue).Select(x=>x!.Value);
            var rank=ResearchMath.Mean(ranks);
            // Score-only reports ranking metrics and applies the same registered selection count, not a shared numeric score threshold.
            var swing=model.Key.StartsWith("LegacySwing",StringComparison.Ordinal);
            var ordered=signals.GroupBy(s=>s.Date).SelectMany(g=>g.OrderByDescending(s=>s.Score).ThenBy(s=>s.Instrument)
                .Select((s,i)=>s with{Score=(mode=="ScoreOnly"?i<input.Strategy.TopN:s.Score>=(swing?75:input.Strategy.Threshold)&&(!model.Key.StartsWith("LegacySwingStrategy",StringComparison.Ordinal)||s.SwingEligible==true))?100m:null})).ToArray();
            var portfolio=execute(dates,input.Bars,ordered);
            result.Add(new(model.Key,fold.Id+"/"+mode,model.Key.StartsWith("Legacy",StringComparison.Ordinal)?"UnchangedLegacyCalculator-v1":input.FormulaDigest,cohort,ResearchMath.Digest(signals),
                model.Value.Length,model.Value.Count(s=>s.Score.HasValue),model.Value.Length==0?0:(decimal)model.Value.Count(s=>s.Score.HasValue)/model.Value.Length,
                common.Count,new(rank,rank.HasValue?null:"INSUFFICIENT_COMMON_PAIRS"),portfolio,PortfolioAnalytics.Calculate(portfolio.Portfolio,input.Benchmark,input.Strategy.InitialCapital),input.EvidenceClass));
        }
        return result.ToArray();
    }
}
