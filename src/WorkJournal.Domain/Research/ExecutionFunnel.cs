using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public sealed record ExecutionFunnelReport(FunnelStage[] Stages,ScoreDistribution[] Distributions,ExecutionRejection[] Rejections,string Interpretation,string Digest);
public static class ExecutionFunnel
{
    public static ExecutionFunnelReport DiagnoseV2(string model,string dataset,ModelSignal[] signals,HardenedPortfolio execution,decimal threshold,bool swingFilter)
    {
        var stages=new List<FunnelStage>();var distributions=new List<ScoreDistribution>();
        foreach(var snapshot in execution.Portfolio.Equity) {
            var date=snapshot.Date;var day=signals.Where(s=>s.Date==date).ToArray();var scores=day.Where(s=>s.Score.HasValue).Select(s=>s.Score!.Value).Order().ToArray();
            int passed=day.Count(s=>s.Score>=threshold&&(!swingFilter||s.SwingEligible==true));
            var targets=execution.Rebalance.Where(r=>r.Date==date&&r.TargetWeight>0).ToArray();
            var orders=execution.Orders.Where(o=>o.DecisionDate==date).ToArray();var fills=execution.Portfolio.Trades.Where(t=>t.Date==date).ToArray();
            void Add(string stage,string unit,int input,int output,string reason) {
                if(output>input)throw new InvalidDataException("V2_FUNNEL_CONSERVATION");
                stages.Add(new(date,model,dataset,stage,unit,input,output,input-output,input==output?null:reason,[],execution.Digest));
            }
            Add("Universe","Instrument",day.Length,day.Length,"NONE");Add("DataEligibility","Instrument",day.Length,day.Length,"SYNTHETIC_INPUT_ONLY");
            Add("FeatureCalculation","Instrument",day.Length,scores.Length,"INCOMPLETE_MODEL_INPUT");Add("CompleteScore","Instrument",scores.Length,scores.Length,"NONE");
            Add("ThresholdAndRisk","Instrument",scores.Length,passed,"THRESHOLD_OR_SWING_FILTER");
            Add("StrategySignal","Instrument",passed,targets.Length,"NO_REBALANCE_OR_TOP_N_OR_ALLOCATION_LIMIT");
            Add("Allocation","Instrument",targets.Length,targets.Count(t=>t.TargetShares>0),"BELOW_TRADING_UNIT");
            // Sell orders can originate from existing holdings, so order and fill units are independent of candidate counts.
            Add("Orders","Order",orders.Length,orders.Count(o=>o.FilledShares>0),"UNFILLED_EXPIRED_CANCELLED_OR_NO_NEXT_SESSION");
            Add("FillAttempts","OrderAttempt",fills.Length,fills.Count(t=>t.FilledShares>0),"EXECUTION_REJECTION");
            distributions.Add(new(date,model,day.Length,scores.Length,scores.Length>0?scores[0]:null,ResearchMath.Percentile(scores,.5m),scores.Length>0?scores[^1]:null,
                scores.Length>0?(decimal)passed/scores.Length:null,targets.Length,orders.Length,fills.Count(t=>t.FilledShares>0),fills.All(t=>t.FilledShares==0)));
        }
        var result=new ExecutionFunnelReport(stages.ToArray(),distributions.ToArray(),execution.Rejections.Select(r=>r with{ModelIdentity=model}).ToArray(),
            "Synthetic development v2. Instrument, order, and fill-attempt counts are separate units. Orders are grouped by decision date and final outcome; fills by execution date. Existing-position exits need no new candidate signal.","");
        return result with{Digest=ResearchMath.Digest(result)};
    }
    // Reconstruction is explicitly a read-only diagnostic of v1 policy; it never executes or reserves OOS.
    public static ExecutionFunnelReport DiagnoseV1(ModelResearchInput input,ModelFreezeReceipt freeze,PortfolioResult saved,DateOnly[] sessions)
    {
        var source=input.Observations.Where(r=>sessions.Contains(r.Date)).ToArray();var rows=ModelComponentCalibration.Transform(source,freeze.Parameters);
        var stages=new List<FunnelStage>();var rejects=new List<ExecutionRejection>();var distributions=new List<ScoreDistribution>();
        string model=freeze.Registry.Digest,dataset=input.DatasetSnapshotId;var bars=input.Bars.ToDictionary(b=>(b.Date,b.Instrument));
        for(int index=0;index<sessions.Length;index++) {
            var date=sessions[index];var day=rows.Where(r=>r.Date==date).OrderBy(r=>r.Instrument,StringComparer.Ordinal).ToArray();
            var scores=day.Select(r=>(Row:r,Score:freeze.Weights.Score(r.Components))).ToArray();
            var values=scores.Where(x=>x.Score.HasValue).Select(x=>x.Score!.Value).ToArray();
            var available=scores.Where(x=>x.Score.HasValue&&(!input.Strategy.MinimumRiskQuality.HasValue||x.Row.Components[5]>=input.Strategy.MinimumRiskQuality)&&
                (input.Strategy.Strategy!="SCORE_SWING_FILTER"||x.Row.SwingEligible==true)).OrderByDescending(x=>x.Score).ThenBy(x=>x.Row.Instrument,StringComparer.Ordinal).ToArray();
            var before=available.Length;
            if(input.Strategy.TopPercentile is {} percentile&&available.Length>0) {var cutoff=available[Math.Max(1,(int)decimal.Ceiling(available.Length*percentile))-1].Score;available=available.Where(x=>x.Score>=cutoff).ToArray();}
            bool thresholdApplied=input.Strategy.Strategy is "SCORE_THRESHOLD" or "SCORE_SWING_FILTER"||input.Strategy.TopPercentile.HasValue;
            if(thresholdApplied)available=available.Where(x=>x.Score>=input.Strategy.Threshold).ToArray();
            bool rebalance=index==0||input.Strategy.RebalanceMode switch {"Weekly"=>date.DayNumber/7!=sessions[index-1].DayNumber/7,"Biweekly"=>date.DayNumber/14!=sessions[index-1].DayNumber/14,"Monthly"=>date.Month!=sessions[index-1].Month||date.Year!=sessions[index-1].Year,_=>index%input.Strategy.RebalanceSessions==0};
            var targets=rebalance?available.Take(input.Strategy.TopN).ToArray():[];
            var equity=saved.Equity.SingleOrDefault(e=>e.Date==date);int allocationPassed=0;
            foreach(var x in targets) {
                var mark=bars.GetValueOrDefault((date,x.Row.Instrument))?.Close;
                var existing=equity?.Positions.FirstOrDefault(p=>p.Instrument==x.Row.Instrument);
                var quantity=equity?.Equity is {} total&&mark is >0?(long)decimal.Floor(total*Math.Min(input.Strategy.MaxPositionWeight,input.Strategy.MaxGrossExposure/input.Strategy.TopN)/mark.Value/input.Costs.LotSize)*input.Costs.LotSize:0;
                string? reason=existing is not null?"ALREADY_HELD":mark is null?"MISSING_CLOSE":equity?.Equity is null?"MISSING_EQUITY":quantity==0?"BELOW_MINIMUM_TRADING_UNIT":null;
                if(reason is null)allocationPassed++;else rejects.Add(new(date,model,x.Row.Instrument,"Allocation","Instrument",reason,[],null));
            }
            void Stage(string name,int count,int passed,string reason,string unit="Instrument") {
                if(count<passed||passed<0)throw new InvalidDataException("FUNNEL_CONSERVATION");
                stages.Add(new(date,model,dataset,name,unit,count,passed,count-passed,count==passed?null:reason,[],ResearchMath.Digest(new{date,model,dataset,name,count,passed,Source=input.SourceDigest,freeze.Digest})));
            }
            Stage("Universe",day.Length,day.Length,"MISSING_UNIVERSE");Stage("DataEligibility",day.Length,day.Length,"SAVED_INPUT_ONLY_NOT_NEW_AUTHORIZATION");
            Stage("FeatureCalculation",day.Length,day.Count(x=>x.Components.All(c=>c.HasValue)),"MISSING_COMPONENT");
            Stage("CompleteScore",day.Count(x=>x.Components.All(c=>c.HasValue)),values.Length,"INCOMPLETE_SCORE");
            Stage("ThresholdAndRisk",values.Length,available.Length,"THRESHOLD_RISK_OR_SWING_FILTER");Stage("StrategySignal",available.Length,targets.Length,rebalance?"OUTSIDE_TOP_N":"NOT_REBALANCE_SESSION");
            Stage("Allocation",targets.Length,allocationPassed,"BELOW_MINIMUM_TRADING_UNIT_OR_ALREADY_HELD");
            var trades=saved.Trades.Where(t=>t.Date==date).ToArray();Stage("RecordedOrderAttempts",trades.Length,trades.Count(t=>t.FilledShares>0),"UNFILLED","OrderAttempt");
            Stage("RecordedFills",trades.Count(t=>t.FilledShares>0),trades.Count(t=>t.FilledShares>0),"NONE","Fill");
            distributions.Add(new(date,model,day.Length,values.Length,values.Length>0?values.Min():null,ResearchMath.Percentile(values.Order().ToArray(),.5m),values.Length>0?values.Max():null,
                values.Length==0?null:(decimal)values.Count(v=>v>=input.Strategy.Threshold)/values.Length,targets.Length,trades.Length,trades.Count(t=>t.FilledShares>0),trades.All(t=>t.FilledShares==0)));
        }
        var result=new ExecutionFunnelReport(stages.ToArray(),distributions.ToArray(),rejects.ToArray(),
            "READ_ONLY_RECONSTRUCTION: original v1 SCORE_REBALANCE does not apply its Threshold field unless percentile is configured. Universe is saved observation population, not proof of historical membership. Historical unrecorded order IDs cannot be reconstructed; order attempts use saved ledger only. No OOS execution or selection.","");
        return result with{Digest=ResearchMath.Digest(result)};
    }
}
