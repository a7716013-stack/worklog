using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public sealed record WeightStabilityResult(string WeightSetId,int[] Weights,int Folds,NumericMetric FoldMean,NumericMetric FoldDeviation,NumericMetric WorstFoldReturn,
    decimal Concentration,decimal EffectiveComponentCount,NumericMetric BootstrapLower,NumericMetric BootstrapUpper,NumericMetric RobustObjective,int ValidTradeFolds,string[] SampleReasons,string Status,string ProtocolDigest);
public sealed record BoundarySensitivityResult(string Fold,string ReferenceWeightId,string PerturbedWeightId,int[] Weights,NumericMetric RankCorrelation,NumericMetric RankIc,decimal Coverage,string Status);
public sealed record RegimeRobustnessResult(string WeightSetId,string Regime,int Samples,NumericMetric MeanRankIc,NumericMetric WorstConditionalReturn);
public sealed record RobustWeightReport(WeightStabilityResult[] Weights,BoundarySensitivityResult[] Perturbations,RegimeRobustnessResult[] Regimes,string[] Pareto,string Digest);
public static class RobustWeightResearch
{
    public static RobustWeightReport Run(ModelResearchInput input,ModelResearchReport report,HardeningProtocol protocol,CancellationToken cancellationToken=default)
    {
        protocol.Validate();if(report.InputDigest!=ResearchMath.Digest(input)||report.OutputDigest!=ResearchMath.Digest(report with{OutputDigest=""}))throw new InvalidDataException("ROBUST_SOURCE_BINDING");
        var rows=new List<WeightStabilityResult>();var perturbations=new List<BoundarySensitivityResult>();
        var grouped=report.Folds.SelectMany(f=>f.Candidates).GroupBy(c=>c.Weights.Id).OrderBy(g=>g.Key,StringComparer.Ordinal);
        foreach(var group in grouped) {
            cancellationToken.ThrowIfCancellationRequested();var candidates=group.ToArray();var weight=candidates[0].Weights;
            decimal concentration=weight.Values.Sum(w=>(w/100m)*(w/100m));var scores=candidates.Where(c=>c.Quality.Score.HasValue).Select(c=>c.Quality.Score!.Value).ToArray();
            bool all=candidates.Length==report.Folds.Length&&scores.Length==report.Folds.Length;
            var samples=candidates.Select(c=>{
                var shares=new Dictionary<string,long>();int closed=0;var fills=c.Backtest.Trades.Where(t=>t.FilledShares>0).ToArray();
                foreach(var fill in fills){var remaining=shares.GetValueOrDefault(fill.Instrument)+(fill.Side=="BUY"?fill.FilledShares:-fill.FilledShares);shares[fill.Instrument]=remaining;if(fill.Side=="SELL"&&remaining==0)closed++;}
                decimal coverage=c.Backtest.Equity.Length==0?0:(decimal)c.Backtest.Equity.Count(e=>e.Equity.HasValue)/c.Backtest.Equity.Length;
                return (c.Fold,Status:ResearchValidity.Classify(protocol.Samples,fills.Length,closed,fills.Select(t=>t.Instrument).Distinct().Count(),coverage));
            }).ToArray();
            int validFolds=samples.Count(s=>s.Status=="COMPLETED_VALID");
            var dailyIc=new List<decimal[]>();
            foreach(var fold in report.Folds) {
                var transformed=ModelComponentCalibration.Transform(ModelWalkForward.Rows(input.Observations,fold.Fold.Validation),fold.FinalParameters);
                var daily=transformed.GroupBy(r=>r.Date).OrderBy(g=>g.Key).Select(g=>g.Where(r=>r.Outcome.HasValue&&weight.Score(r.Components).HasValue).ToArray())
                    .Where(a=>a.Length>=input.Protocol.MinimumCrossSection).Select(a=>ResearchMath.RankIc(a.Select(r=>weight.Score(r.Components)!.Value).ToArray(),a.Select(r=>r.Outcome!.Value).ToArray())).Where(v=>v.HasValue).Select(v=>v!.Value).ToArray();
                dailyIc.Add(daily);
                // Preregistered reference vectors only; neither reference is selected using OOS.
                if(weight.Values.SequenceEqual(WeightOptimizer.Presets[0])||weight.Values.SequenceEqual(new[]{5,5,5,35,35,15})) {
                    var neighbors=new List<WeightSet>{weight};
                    for(int i=0;i<6;i++)for(int j=0;j<6;j++)if(i!=j){var v=weight.Values.ToArray();v[i]+=protocol.Robust.PerturbationStep;v[j]-=protocol.Robust.PerturbationStep;
                        if(v.All(x=>x>=5&&x<=35&&(x-5)%5==0))neighbors.Add(WeightSet.Create(v,new()));}
                    foreach(var other in neighbors.DistinctBy(w=>w.Id)) {
                        var paired=transformed.Where(r=>weight.Score(r.Components).HasValue&&other.Score(r.Components).HasValue).ToArray();
                        var correlations=paired.GroupBy(r=>r.Date).Select(g=>ResearchMath.RankIc(g.Select(r=>weight.Score(r.Components)!.Value).ToArray(),g.Select(r=>other.Score(r.Components)!.Value).ToArray())).Where(x=>x.HasValue).Select(x=>x!.Value);
                        var metrics=ModelWalkForward.Predict(transformed,other,input.Protocol);var correlation=ResearchMath.Mean(correlations);
                        perturbations.Add(new(fold.Fold.Id,weight.Id,other.Id,other.Values,new(correlation,correlation.HasValue?null:"INSUFFICIENT_RANK_VARIATION"),new(metrics.RankIc,metrics.RankIc.HasValue?null:"INSUFFICIENT_PAIRS"),metrics.Coverage,metrics.RankIc.HasValue?"EVALUATED":"INSUFFICIENT"));
                    }
                }
            }
            var bootstrap=BlockBootstrap(dailyIc.ToArray(),protocol.Robust);
            decimal? mean=all?ResearchMath.Mean(scores):null,sd=all?ResearchMath.StdDev(scores):null;
            decimal? objective=validFolds==report.Folds.Length&&mean.HasValue&&sd.HasValue?mean-protocol.Robust.FoldPenalty*sd-protocol.Robust.ConcentrationPenalty*concentration-protocol.Robust.TurnoverPenalty*candidates.Average(c=>c.Backtest.Turnover):null;
            NumericMetric M(decimal? x)=>new(x,x.HasValue?null:"INSUFFICIENT_COMPARABLE_FOLDS_OR_HISTORY");
            rows.Add(new(weight.Id,weight.Values,candidates.Length,M(mean),M(sd),M(candidates.All(c=>c.Backtest.NetReturn.HasValue)?candidates.Min(c=>c.Backtest.NetReturn):null),concentration,1/concentration,
                M(bootstrap.Length>0?ResearchMath.Percentile(bootstrap,.025m):null),M(bootstrap.Length>0?ResearchMath.Percentile(bootstrap,.975m):null),new(objective,objective.HasValue?null:"INSUFFICIENT_VALID_TRADE_FOLDS"),
                validFolds,samples.Where(s=>s.Status!="COMPLETED_VALID").Select(s=>s.Fold+":"+s.Status).ToArray(),validFolds<candidates.Length?"INSUFFICIENT_TRADES":all?"DEVELOPMENT_ONLY_NOT_PROMOTION":"INSUFFICIENT",protocol.Digest));
        }
        var regimes=report.Regimes.GroupBy(r=>(r.WeightSetId,r.Trend,r.Volatility)).Select(g=>{
            var ic=ResearchMath.Mean(g.Where(x=>x.RankIc.HasValue).Select(x=>x.RankIc!.Value));var worst=g.Min(x=>x.ConditionalCompoundedReturn);
            return new RegimeRobustnessResult(g.Key.WeightSetId,g.Key.Trend+"/"+g.Key.Volatility,g.Sum(x=>x.SampleCount),new(ic,ic.HasValue?null:"INSUFFICIENT_REGIME_DATA"),new(worst,worst.HasValue?null:"INSUFFICIENT_REGIME_DATA"));}).ToArray();
        var eligible=rows.Where(r=>r.RobustObjective.Value.HasValue).Select(r=>r.WeightSetId).ToHashSet();
        var pareto=report.Folds.SelectMany(f=>f.Candidates).Where(c=>eligible.Contains(c.Weights.Id)&&report.Pareto.Contains(c.Id)).Select(c=>c.Id).ToArray();
        var result=new RobustWeightReport(rows.ToArray(),perturbations.ToArray(),regimes,pareto,"");return result with{Digest=ResearchMath.Digest(result)};
    }
    public static decimal[] BlockBootstrap(decimal[][] folds,RobustPolicy policy) {
        if(policy.BlockLength<1||policy.Replications is <2 or >10000)throw new ArgumentException("INVALID_BOOTSTRAP_POLICY");
        if(folds.Length==0||folds.Any(a=>a.Length<policy.BlockLength))return [];
        uint seed=unchecked((uint)policy.Seed);if(seed==0)seed=336;
        uint Next(){seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;return seed;}
        var values=new decimal[policy.Replications];
        for(int r=0;r<values.Length;r++) {var means=new List<decimal>();foreach(var fold in folds){var sample=new List<decimal>();while(sample.Count<fold.Length){int start=(int)(Next()%(uint)fold.Length);for(int i=0;i<policy.BlockLength&&sample.Count<fold.Length;i++)sample.Add(fold[(start+i)%fold.Length]);}means.Add(sample.Average());}values[r]=means.Average();}
        return values.Order().ToArray();
    }
}
