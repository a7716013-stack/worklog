using System.Collections.Immutable;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;

public sealed record ResearchVariant(string Id,CalibrationPolicy Normalization,int? Lookback=null,int? RiskHorizon=null,int? InstitutionalHorizon=null,string? OmitFeature=null);
public sealed record ComponentResearchPlan(string Version,DateTimeOffset RegisteredAt,int FeatureLookback,int MinimumCrossSection,int MinimumUsableDates,
    int MinimumOutcomePairs,int SearchBudget,string EvaluationCriteria,string[] Components,ResearchVariant[] Variants,CandidateHypothesis Hypothesis);
public sealed record ComponentResearchRequest(Guid RunId,DateTimeOffset CreatedAt,string CodeCommitSha,string WorkingTreeDigest,string EvidenceClass,
    string[] ApprovalIds,ResearchRequest Source,ComponentResearchPlan Plan);
public sealed record FeatureResearchValue(string FeatureCode,string Component,string FormulaVersion,decimal? RawValue,decimal? NormalizedValue,
    string ParameterSetId,Guid DatasetSnapshotId,Guid InstrumentId,DateOnly TradeDate,DateTimeOffset DataCutoff,int OutcomeHorizon,
    string AvailabilityStatus,string[] BlockingReasons,decimal? Outcome,decimal? Downside,string OutcomeStatus,DateOnly? LabelEnd=null);
public sealed record ResearchDiagnostic(ResearchMetric Metric,string Status,decimal? IcIr,int ValidIcDates,string IcIrPolicy,
    decimal? IcStandardError,decimal? Saturation,decimal? MeanDownside,decimal? MeanDrawdown,decimal? MeanLiquidity,string[] Reasons);
public sealed record CorrelationCell(string Fold,string Partition,string Matrix,string Left,string Right,int CommonSamples,int ExcludedSamples,
    DateOnly? Start,DateOnly? End,decimal? Pearson,decimal? Spearman,string[] Reasons);
public sealed record ResearchAttempt(string Fold,string VariantId,string FormulaVersion,string FormulaDigest,string ParameterChecksum,string Status,
    string[] Reasons,CalibrationResult[] Calibrations,ResearchDiagnostic[] Metrics);
public sealed record ComponentResearchReport(Guid RunId,string InputDigest,string OutputDigest,string EvidenceClass,string CodeCommitSha,
    FeatureResearchValue[] Features,ResearchDiagnostic[] BaselineMetrics,CorrelationCell[] Correlations,ResearchAttempt[] Attempts,
    CandidateComparison[] Comparisons,string[] Components,string[] BlockingReasons,string CandidatePrimary="DENIED_NOT_PROMOTED",string Phase5="LOCKED");

public sealed class ComponentResearchEngine
{
    public const string FormulaVersion="V3EvidenceCandidate-v2-research/TrainNormalized/SubtractNoRedistribution-v1";
    public static string FormulaDigest=>ResearchMath.Digest(new{FormulaVersion,RawFormula=FormulaCatalog.Identity.FormulaDigest,
        ComponentWeights=new[]{25,15,15,20,15,10},WithinComponentWeights=Weights,Calibration="TrainFit-v1"});
    public static readonly Dictionary<string,decimal[]> Weights=new(){["Trend"]=[.30m,.25m,.25m,.20m],["Momentum"]=[.40m,.35m,.25m],
        ["VolumePrice"]=[.40m,.35m,.25m],["Institutional"]=[.40m,.30m,.10m,.20m],["RelativeStrength"]=[1m],["RiskQuality"]=[.30m,.30m,.20m,.20m]};
    public static readonly Dictionary<string,int> ComponentWeights=new(){["Trend"]=25,["Momentum"]=15,["VolumePrice"]=15,["Institutional"]=20,["RelativeStrength"]=15,["RiskQuality"]=10};
    public ComponentResearchReport Run(ComponentResearchRequest request)
    {
        request=request with{Source=ResearchEngine.CanonicalRequest(request.Source)};
        Validate(request);
        var source=request.Source;var plan=request.Plan;
        var report=new ResearchEngine().Run(source);
        var features=Extract(report,plan.Components);
        var baseline=new List<ResearchDiagnostic>();var correlations=new List<CorrelationCell>();var attempts=new List<ResearchAttempt>();
        var variantRows=new Dictionary<string,FeatureResearchValue[]>();
        foreach(var fold in source.Protocol.Folds) {
            foreach(var partition in new[]{ResearchPartition.Train,ResearchPartition.Validation}) {
                var rows=Rows(features,ResearchProtocolRules.Period(fold,partition));
                baseline.AddRange(Analyze(rows,fold.Code,partition,plan,source.Protocol.Quantiles,null));
                correlations.AddRange(Matrix(rows,fold.Code,partition,"Feature",plan.Components));
                correlations.AddRange(Matrix(rows,fold.Code,partition,"Component",plan.Components));
            }
            foreach(var variant in plan.Variants) {
                try {
                    var rows=features;
                    if(variant.Lookback.HasValue||variant.RiskHorizon.HasValue||variant.InstitutionalHorizon.HasValue) {
                        var parameters=Parameters(source.Parameters,variant);
                        var checksum=V3CandidateCalculator.ParameterChecksum(parameters);var parameterId=Id(checksum);
                        var snapshots=source.Snapshots.Select(s=>s with{Data=s.Data with{Identity=s.Data.Identity with{ParameterSetId=parameterId,ParameterChecksum=checksum}}}).ToImmutableArray();
                        if(!variantRows.TryGetValue(checksum,out rows!)) {
                            rows=Extract(new ResearchEngine().Run(source with{Parameters=parameters,Snapshots=snapshots}),plan.Components);
                            variantRows[checksum]=rows;
                        }
                    }
                    var train=Rows(rows,fold.Train);
                    var calibrations=CandidateFeatureCatalog.Create(Guid.Empty).Where(f=>plan.Components.Contains(f.Domain.ToString())).Select(f=>{
                        var samples=train.Where(x=>x.FeatureCode==f.Code).GroupBy(x=>(x.InstrumentId,x.TradeDate)).Select(g=>g.First()).ToArray();
                        var policy=variant.Normalization;
                        if(f.Code is "Risk.Volatility" or "Risk.Drawdown" or "Risk.ATR")policy=policy with{Reverse=!policy.Reverse};
                        var req=new CalibrationRequest(Id(request.RunId+fold.Code+variant.Id+f.Code),f.Code,policy,fold.Train,
                            new DateTimeOffset(fold.Train.End.ToDateTime(TimeOnly.MaxValue),TimeSpan.Zero),fold.Validation.Start,
                            ResearchMath.Digest(source.Snapshots.Where(s=>In(s.Data.Identity.TradeDate,fold.Train)).Select(s=>s.Data.Identity.UniverseSnapshotId).ToArray()),
                            ResearchMath.Digest(request.ApprovalIds),ResearchMath.Digest(samples.Select(s=>s.DatasetSnapshotId).Distinct().ToArray()),FormulaDigest,
                            request.CodeCommitSha,request.EvidenceClass,samples.Select(s=>new CalibrationSample(s.InstrumentId,s.TradeDate,s.DataCutoff,s.RawValue,ResearchPartition.Train)).ToArray());
                        return NumericalCalibration.Fit(req);
                    }).ToArray();
                    var sets=calibrations.ToDictionary(c=>c.FeatureCode,c=>c.Parameters);
                    var transformed=rows.Select(x=>{
                        // These sets were freshly fitted in this scope; persisted/public transforms validate their checksum.
                        var result=NumericalCalibration.TransformValidated(sets[x.FeatureCode],x.RawValue);
                        return x with{NormalizedValue=result.Value,ParameterSetId=sets[x.FeatureCode].ParameterSetId,FormulaVersion=FormulaVersion,
                            AvailabilityStatus=result.Value.HasValue?"Available":"Missing",BlockingReasons=result.Reason is null?[]:[result.Reason]};
                    }).ToArray();
                    var metrics=new[]{ResearchPartition.Train,ResearchPartition.Validation}.SelectMany(partition=>Analyze(Rows(transformed,ResearchProtocolRules.Period(fold,partition)),
                        fold.Code,partition,plan,source.Protocol.Quantiles,variant.OmitFeature)).ToArray();
                    var reasons=calibrations.SelectMany(c=>c.Parameters.BlockingReasons).Distinct().ToArray();
                    attempts.Add(new(fold.Code,variant.Id,FormulaVersion,FormulaDigest,ResearchMath.Digest(calibrations.Select(c=>c.Parameters.Checksum).ToArray()),
                        reasons.Length==0?"COMPLETED":"PARTIAL",reasons,calibrations,metrics));
                } catch(Exception e) when(e is ArgumentException or InvalidOperationException or OverflowException or InvalidDataException) {
                    attempts.Add(new(fold.Code,variant.Id,FormulaVersion,FormulaDigest,"","FAILED",[e.Message],[],[]));
                }
            }
        }
        var comparisons=attempts.Select(a=>{
            var baselineMetrics=baseline.Where(m=>m.Metric.Fold==a.Fold&&m.Metric.Partition==ResearchPartition.Validation).ToArray();
            var candidateMetrics=a.Metrics.Where(m=>m.Metric.Partition==ResearchPartition.Validation).ToArray();
            var identity=source.Snapshots[0].Data.Identity;
            var researchIdentity=new ResearchIdentity(FormulaVersion,FormulaDigest,a.VariantId,a.ParameterChecksum,ResearchMath.Digest(request.ApprovalIds),
                identity.DatasetSnapshotId.ToString(),identity.UniverseSnapshotId.ToString(),identity.BenchmarkVersionId.ToString(),source.Protocol.Version,"PIT-existing-v1",plan.Version,request.CodeCommitSha);
            var c=new CandidateComparison(request.RunId+"/"+a.Fold+"/"+a.VariantId,plan.Hypothesis.CandidateHypothesisId,V3CandidateCalculator.Version,
                FormulaVersion+"/"+a.VariantId,researchIdentity,Evidence(baselineMetrics),Evidence(candidateMetrics),plan.Hypothesis.DevelopmentScope,
                request.CreatedAt,a.Status=="FAILED"?"REJECTED":"INSUFFICIENT",request.EvidenceClass=="Synthetic"?"Synthetic engineering only; no real selection eligibility.":"Independent full-model development review required.");
            CandidateGovernance.Validate(plan.Hypothesis,c);return c;
        }).ToArray();
        var result=new ComponentResearchReport(request.RunId,ResearchMath.Digest(request),"",request.EvidenceClass,request.CodeCommitSha,features,baseline.ToArray(),
            correlations.ToArray(),attempts.ToArray(),comparisons,plan.Components,["REAL_BASELINE_NOT_RUN","REAL_OOS_NOT_RUN","INDEPENDENT_MODEL_REVIEW_REQUIRED"]);
        return result with{OutputDigest=ResearchMath.Digest(result)};
    }
    private static ComparisonEvidence Evidence(ResearchDiagnostic[] ms) {
        var full=ms.Where(m=>m.Metric.Variable=="FullResearch100").ToArray();
        decimal? Avg(Func<ResearchDiagnostic,decimal?> get)=>ResearchMath.Mean(full.Select(get).Where(x=>x.HasValue).Select(x=>x!.Value));
        return new(Avg(x=>x.Metric.Coverage),Avg(x=>x.Metric.MeanIc),Avg(x=>x.Metric.MeanRankIc),Avg(x=>x.Metric.AdjacentMonotonicity),
            Avg(x=>x.Metric.PositiveRankIcRatio),Avg(x=>x.Saturation),null,19);
    }
    public static Guid Id(string text)=>new(Convert.FromHexString(ResearchMath.Digest(text))[..16]);
    public static bool In(DateOnly d,ResearchPeriod p)=>d>=p.Start&&d<=p.End;
    public static FeatureResearchValue[] Rows(FeatureResearchValue[] rows,ResearchPeriod p)=>rows.Where(x=>In(x.TradeDate,p))
        .Select(x=>x.LabelEnd>p.End?x with{Outcome=null,Downside=null,OutcomeStatus="PURGED_PARTITION_BOUNDARY"}:x).ToArray();
    public static FeatureResearchValue[] Extract(ResearchReport report,string[] components)=>report.Observations.SelectMany(o=>
        CandidateFeatureCatalog.Create(o.Trace.Identity.ParameterSetId).Where(f=>components.Contains(f.Domain.ToString())).SelectMany(f=>{
            var component=o.Trace.Components.Single(c=>c.Evidence.Code==f.Domain);var feature=component.Features.SingleOrDefault(x=>x.Code==f.Code);
            return o.Outcomes.Select(outcome=>new FeatureResearchValue(f.Code,f.Domain.ToString(),V3CandidateCalculator.Version,feature?.RawValue,feature?.NormalizedValue,
                o.Trace.Identity.ParameterSetId.ToString(),o.Trace.Identity.DatasetSnapshotId,o.Trace.InstrumentId,o.Trace.Identity.TradeDate,o.Trace.Identity.DataCutoff,
                outcome.Horizon,feature is null?component.Evidence.Status.ToString():"Available",feature is null?[component.Evidence.ReasonCode]:[],outcome.FutureReturn,
                outcome.FutureMinCloseReturn,outcome.Status,outcome.LabelEnd));
        })).ToArray();
    public static V3EvidenceCandidateV1ParameterSet Parameters(V3EvidenceCandidateV1ParameterSet p,ResearchVariant v) {
        if(new[]{v.Lookback,v.RiskHorizon,v.InstitutionalHorizon}.Any(n=>n is <=0 or >120))throw new ArgumentException("HORIZON_OUTSIDE_REGISTERED_POLICY");
        if(v.Lookback is {} n)p=p with{SlopeHorizon=n,StructureHorizon=n,RocHorizon=n,VolumeHorizon=n,ReturnHorizon=n,BreakoutHorizon=n};
        if(v.RiskHorizon is {} risk)p=p with{VolatilityHorizon=risk,DrawdownHorizon=risk,AtrPeriod=risk,LiquidityHorizon=risk};
        if(v.InstitutionalHorizon is {} flow)p=p with{InstitutionalHorizons=[flow,flow+1,flow+2],PersistenceHorizon=flow};
        return p;
    }
    private static void Validate(ComponentResearchRequest r) {
        var p=r.Plan;ResearchProtocolRules.Validate(r.Source.Protocol,r.Source.Outcomes.Sessions);
        if(r.RunId==Guid.Empty||r.CodeCommitSha.Length!=40||!r.CodeCommitSha.All(Uri.IsHexDigit)||string.IsNullOrWhiteSpace(r.WorkingTreeDigest)||
            r.EvidenceClass is not ("Synthetic" or "RealApproved")||r.Source.EvaluateOos)throw new ArgumentException("DEVELOPMENT_ONLY_VERSIONED_REQUEST_REQUIRED");
        if(p.Version!="ComponentResearch-v1"||p.RegisteredAt>=r.CreatedAt||p.Hypothesis.CreatedAt>p.RegisteredAt||!p.Hypothesis.CreatedBeforeEvaluation||
            string.IsNullOrWhiteSpace(p.EvaluationCriteria)||p.FeatureLookback<120||p.MinimumCrossSection<10||p.MinimumUsableDates<20||p.MinimumOutcomePairs<200)
            throw new ArgumentException("PREREGISTERED_TREND_SAMPLE_PROTOCOL_REQUIRED");
        if(p.Components.Length==0||p.Components.Distinct().Count()!=p.Components.Length||p.Components.Any(c=>!Weights.ContainsKey(c)))throw new ArgumentException("COMPONENT_SCOPE_REQUIRED");
        if(p.Variants.Length==0||p.Variants.Select(v=>v.Id).Distinct().Count()!=p.Variants.Length||p.SearchBudget<1||p.SearchBudget>256||p.Variants.Length*r.Source.Protocol.Folds.Length>p.SearchBudget)
            throw new ArgumentException("SEARCH_BUDGET_EXCEEDED");
        if(p.Variants.Any(v=>v.OmitFeature is {} f&&!CandidateFeatureCatalog.Create(Guid.Empty).Any(c=>c.Code==f)))throw new ArgumentException("UNKNOWN_ABLATION_FEATURE");
        if(r.Source.Snapshots.Any(s=>s.Evidence.Synthetic)!=(r.EvidenceClass=="Synthetic")||r.Source.Snapshots.Any(s=>s.Evidence.Synthetic)!=(r.Source.Snapshots.All(s=>s.Evidence.Synthetic)))
            throw new ArgumentException("EVIDENCE_CLASS_MISMATCH");
    }
    public static Dictionary<string,decimal?> Values(FeatureResearchValue[] rows,string? omit=null) {
        var result=rows.ToDictionary(x=>x.FeatureCode,x=>x.NormalizedValue);
        foreach(var c in rows.GroupBy(x=>x.Component)) {
            var definitions=CandidateFeatureCatalog.Create(Guid.Empty).Where(x=>x.Domain.ToString()==c.Key).ToArray();
            decimal sum=0;bool complete=true;
            for(int i=0;i<definitions.Length;i++) {var value=c.SingleOrDefault(x=>x.FeatureCode==definitions[i].Code)?.NormalizedValue;
                if(value is null){complete=false;break;}if(definitions[i].Code!=omit)sum+=value.Value*Weights[c.Key][i];}
            result[c.Key]=complete?sum:null;
        }
        result["FullResearch100"]=ComponentWeights.Keys.All(c=>result.TryGetValue(c,out var value)&&value.HasValue)?ComponentWeights.Sum(c=>result[c.Key]!.Value*c.Value):null;
        return result;
    }
    public static ResearchDiagnostic[] Analyze(FeatureResearchValue[] rows,string fold,ResearchPartition partition,ComponentResearchPlan plan,int quantiles,string? omit) {
        var result=new List<ResearchDiagnostic>();
        foreach(var horizon in rows.Select(x=>x.OutcomeHorizon).Distinct()) {
            var observations=rows.Where(x=>x.OutcomeHorizon==horizon).GroupBy(x=>(x.TradeDate,x.InstrumentId)).Select(g=>new{g.Key,Rows=g.ToArray(),Values=Values(g.ToArray(),omit),Outcome=g.First().Outcome}).ToArray();
            var variables=CandidateFeatureCatalog.Create(Guid.Empty).Where(f=>plan.Components.Contains(f.Domain.ToString())).Select(f=>f.Code).Concat(plan.Components).Append("FullResearch100");
            foreach(var variable in variables) {
                var raw=observations.Select(o=>new ResearchValue(o.Key.TradeDate,o.Key.InstrumentId,o.Values.GetValueOrDefault(variable),o.Outcome,null)).ToArray();
                var validDates=raw.GroupBy(x=>x.Date).Where(g=>g.Count(x=>x.Value.HasValue&&x.Outcome.HasValue)>=plan.MinimumCrossSection).Select(g=>g.Key).ToHashSet();
                var filtered=raw.Select(x=>validDates.Contains(x.Date)?x:x with{Outcome=null}).ToArray();
                var metric=ResearchMetrics.Calculate(fold,partition,variable,horizon,filtered,quantiles,observations.Count(x=>x.Rows[0].OutcomeStatus=="PURGED_PARTITION_BOUNDARY"));
                var reasons=new List<string>();var ic=metric.DailyIc.Where(x=>x.PearsonIc.HasValue).Select(x=>x.PearsonIc!.Value).ToArray();
                if(validDates.Count<plan.MinimumUsableDates)reasons.Add("INSUFFICIENT_USABLE_DATES");
                if(metric.OutcomePairCount<plan.MinimumOutcomePairs)reasons.Add("INSUFFICIENT_OUTCOME_PAIRS");
                if(metric.AvailableCount==0)reasons.Add("NO_AVAILABLE_VALUES");
                if(variable=="FullResearch100"&&plan.Components.Length!=6)reasons.Add("SINGLE_COMPONENT_NOT_FULL_MODEL");
                var sd=ResearchMath.StdDev(ic);if(sd is null or 0)reasons.Add("ICIR_ZERO_OR_UNKNOWN_STANDARD_DEVIATION");
                var enough=validDates.Count>=plan.MinimumUsableDates&&metric.OutcomePairCount>=plan.MinimumOutcomePairs;
                if(!enough)metric=metric with{MeanIc=null,MeanRankIc=null,MedianRankIc=null,StdDevRankIc=null,PositiveRankIcRatio=null,TopMinusBottomSpread=null,AdjacentMonotonicity=null};
                var values=raw.Where(x=>x.Value.HasValue).Select(x=>x.Value!.Value).ToArray();var scale=variable=="FullResearch100"?100m:1m;
                var risk=rows.Where(x=>x.OutcomeHorizon==horizon).ToArray();
                result.Add(new(metric,enough?"COMPLETED":"INSUFFICIENT",enough&&sd>0?ResearchMath.Mean(ic)/sd:null,ic.Length,"Population daily Pearson SD; unannualized; serial dependence not corrected",
                    enough&&ic.Length>1?sd/CandidateMath.Sqrt(ic.Length):null,values.Length==0?null:(decimal)values.Count(x=>x<=0||x>=scale)/values.Length,
                    variable=="RiskQuality"?ResearchMath.Mean(observations.Where(x=>x.Rows[0].Downside.HasValue).Select(x=>Math.Min(0,x.Rows[0].Downside!.Value))):null,
                    variable=="RiskQuality"?ResearchMath.Mean(risk.Where(x=>x.FeatureCode=="Risk.Drawdown"&&x.RawValue.HasValue).Select(x=>x.RawValue!.Value)):null,
                    variable=="RiskQuality"?ResearchMath.Mean(risk.Where(x=>x.FeatureCode=="Risk.Liquidity"&&x.RawValue.HasValue).Select(x=>x.RawValue!.Value)):null,reasons.ToArray()));
            }
        }
        return result.ToArray();
    }
    public static CorrelationCell[] Matrix(FeatureResearchValue[] rows,string fold,ResearchPartition partition,string matrix,string[] components) {
        var observations=rows.GroupBy(x=>(x.TradeDate,x.InstrumentId)).Select(g=>new{g.Key,Values=Values(g.GroupBy(x=>x.FeatureCode).Select(x=>x.First()).ToArray())}).ToArray();
        var names=matrix=="Feature"?CandidateFeatureCatalog.Create(Guid.Empty).Where(f=>components.Contains(f.Domain.ToString())).Select(f=>f.Code).ToArray():components;
        return names.SelectMany(left=>names.Select(right=>{
            var common=observations.Where(o=>o.Values.GetValueOrDefault(left).HasValue&&o.Values.GetValueOrDefault(right).HasValue).ToArray();
            // Canonical operand order prevents decimal rounding differences between mirrored cells.
            var first=StringComparer.Ordinal.Compare(left,right)<=0?left:right;var second=first==left?right:left;
            var x=common.Select(o=>o.Values[first]!.Value).ToArray();var y=common.Select(o=>o.Values[second]!.Value).ToArray();
            var pearson=ResearchMath.Correlation(x,y);var spearman=ResearchMath.RankIc(x,y);
            return new CorrelationCell(fold,partition.ToString(),matrix,left,right,common.Length,observations.Length-common.Length,
                common.Length==0?null:common.Min(o=>o.Key.TradeDate),common.Length==0?null:common.Max(o=>o.Key.TradeDate),pearson,spearman,
                pearson is null?["CONSTANT_OR_INSUFFICIENT_COMMON_SAMPLES"]:observations.Length>common.Length?["PAIRWISE_MISSING_EXCLUDED"]:[]);
        })).ToArray();
    }
}
