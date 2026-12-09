using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;

public sealed record ExecutionCostPolicy(string Version,DateOnly From,DateOnly To,string InstrumentType,
    decimal BuyCommission=.001425m,decimal SellCommission=.001425m,decimal MinimumCommission=20m,
    decimal SellTransactionTax=.003m,decimal Slippage=.001m,decimal ParticipationRate=.01m,
    int LotSize=1000,decimal PriceTick=.05m,bool PartialFill=true,string EvidenceClass="ResearchAssumption")
{
    public string Digest=>ResearchMath.Digest(new{Version,From,To,InstrumentType,BuyCommission,SellCommission,MinimumCommission,
        SellTransactionTax,Slippage,ParticipationRate,LotSize,PriceTick,PartialFill,EvidenceClass});
    public void Validate() {
        if(From>To||string.IsNullOrWhiteSpace(Version)||string.IsNullOrWhiteSpace(InstrumentType)||
            new[]{BuyCommission,SellCommission,SellTransactionTax,Slippage}.Any(x=>x<0||x>=1)||MinimumCommission<0||
            ParticipationRate<=0||ParticipationRate>1||LotSize<1||PriceTick<=0)throw new ArgumentException("INVALID_EXECUTION_POLICY");
    }
}
public sealed record PortfolioPolicy(string Version,string Strategy,int TopN=10,int HoldingSessions=20,int RebalanceSessions=5,
    decimal Threshold=70,decimal? TopPercentile=null,decimal? MinimumRiskQuality=null,decimal InitialCapital=1000000,
    decimal MaxPositionWeight=.2m,decimal MaxGrossExposure=1m)
{
    public string RebalanceMode {get;init;}="Sessions";
}
public sealed record ModelSignal(DateOnly Date,string Instrument,decimal? Score,decimal? RiskQuality,bool? SwingEligible,DateTimeOffset AvailableAt);
public sealed record ResearchBar(DateOnly Date,string Instrument,decimal? Open,decimal? Close,long Volume,string InstrumentType,
    bool Suspended=false,bool LimitUp=false,bool LimitDown=false,bool Delisted=false,decimal SplitFactor=1,decimal CashDividend=0,
    string PriceBasis="Raw",DateTimeOffset? ActionKnownAt=null);
public sealed record TradeLedgerEntry(int Sequence,DateOnly DecisionDate,DateOnly Date,string Instrument,string Side,long RequestedShares,long FilledShares,
    decimal? Price,decimal Commission,decimal Tax,decimal Slippage,decimal RealizedPnL,decimal CashAfter,string Status,string Reason);
public sealed record ResearchPosition(string Instrument,long Shares,decimal AverageCost,decimal? Mark,decimal? MarketValue,decimal? UnrealizedPnL,int EntrySession);
public sealed record EquitySnapshot(DateOnly Date,decimal Cash,ResearchPosition[] Positions,decimal? MarketValue,decimal? Equity,decimal? Exposure,
    decimal RealizedPnL,decimal Fees,decimal Tax,decimal? DailyReturn,decimal? Drawdown,string[] Reasons);
public sealed record PortfolioResult(string PolicyDigest,string CostDigest,TradeLedgerEntry[] Trades,EquitySnapshot[] Equity,
    decimal Commission,decimal Tax,decimal Slippage,decimal Turnover,decimal? NetReturn,decimal? GrossReturn,int OpenPositions,string Digest);

// Separate research ledger: never references production orders, users or DbContext.
public static partial class ResearchPortfolio
{
    public static PortfolioResult Run(PortfolioPolicy policy,ExecutionCostPolicy costs,DateOnly[] sessions,ResearchBar[] bars,ModelSignal[] signals)
    {
        costs.Validate();
        if(sessions.Length==0||!sessions.SequenceEqual(sessions.Distinct().Order())||policy.InitialCapital<=0||policy.TopN<1||
            policy.HoldingSessions<1||policy.RebalanceSessions<1||policy.MaxPositionWeight<=0||policy.MaxPositionWeight>1||
            policy.MaxGrossExposure<=0||policy.MaxGrossExposure>1||policy.TopPercentile is <=0 or >1||
            policy.RebalanceMode is not ("Sessions" or "Weekly" or "Biweekly" or "Monthly")||
            policy.Strategy is not ("SCORE_TOP_N" or "SCORE_THRESHOLD" or "SCORE_REBALANCE" or "SCORE_SWING_FILTER"))throw new ArgumentException("INVALID_PORTFOLIO_POLICY");
        if(bars.GroupBy(x=>(x.Date,x.Instrument)).Any(g=>g.Count()>1)||signals.GroupBy(x=>(x.Date,x.Instrument)).Any(g=>g.Count()>1)||
            signals.Any(s=>s.AvailableAt>new DateTimeOffset(s.Date.ToDateTime(TimeOnly.MaxValue),TimeSpan.Zero))||
            bars.Any(b=>b.SplitFactor<=0||b.CashDividend<0||b.Volume<0||b.Open is <=0||b.Close is <=0))throw new ArgumentException("INVALID_OR_NON_PIT_PORTFOLIO_INPUT");
        if(sessions[0]<costs.From||sessions[^1]>costs.To||bars.Any(b=>b.InstrumentType!=costs.InstrumentType))throw new ArgumentException("EXECUTION_POLICY_DATE_OR_PRODUCT_MISMATCH");
        if(bars.Any(b=>(b.SplitFactor!=1||b.CashDividend!=0)&&(b.PriceBasis!="Raw"||b.ActionKnownAt is null||
            b.ActionKnownAt>new DateTimeOffset(b.Date.ToDateTime(TimeOnly.MinValue),TimeSpan.Zero))))throw new ArgumentException("CORPORATE_ACTION_BASIS_OR_PIT_MISMATCH");
        var indexed=bars.ToDictionary(b=>(b.Date,b.Instrument));var ledger=new List<TradeLedgerEntry>();var curve=new List<EquitySnapshot>();
        var positions=new Dictionary<string,ResearchPosition>(StringComparer.Ordinal);decimal cash=policy.InitialCapital,fees=0,taxes=0,slippage=0,realized=0,notional=0,peak=policy.InitialCapital;
        decimal? previous=policy.InitialCapital;var pending=new Dictionary<string,(DateOnly Date,bool Buy,long Shares)>(StringComparer.Ordinal);
        for(int t=0;t<sessions.Length;t++) {
            var date=sessions[t];
            foreach(var key in positions.Keys.ToArray())if(indexed.TryGetValue((date,key),out var b)) {
                var p=positions[key];
                if(b.CashDividend!=0){cash+=p.Shares*b.CashDividend;realized+=p.Shares*b.CashDividend;}
                if(b.SplitFactor!=1){var shares=p.Shares*b.SplitFactor;if(shares!=decimal.Truncate(shares))throw new InvalidDataException("FRACTIONAL_ACTION_REQUIRES_CASH_IN_LIEU_EVIDENCE");
                    positions[key]=p with{Shares=(long)shares,AverageCost=p.AverageCost/b.SplitFactor};
                    if(pending.TryGetValue(key,out var order))pending[key]=(order.Date,order.Buy,(long)(order.Shares*b.SplitFactor));}
            }
            foreach(var item in pending.OrderBy(x=>x.Value.Buy).ThenBy(x=>x.Key,StringComparer.Ordinal).ToArray()) {
                var key=item.Key;var order=item.Value;pending.Remove(key);
                var b=indexed.GetValueOrDefault((date,key));var held=positions.GetValueOrDefault(key);
                var reason=b is null?"MISSING_BAR":b.Delisted?"DELISTED_NO_EXIT_PRICE":b.Suspended?"SUSPENDED":b.Volume==0?"NO_VOLUME":
                    b.Open is null?"MISSING_OPEN":order.Buy&&b.LimitUp?"LIMIT_UP":!order.Buy&&b.LimitDown?"LIMIT_DOWN":null;
                void Reject(string code){ledger.Add(new(ledger.Count+1,order.Date,date,key,order.Buy?"BUY":"SELL",order.Shares,0,null,0,0,0,0,cash,"UNFILLED",code));
                    if(!order.Buy&&held is not null)pending[key]=order;}
                if(reason is not null){Reject(reason);continue;}
                decimal open=b!.Open!.Value;
                decimal price=order.Buy?decimal.Ceiling(open*(1+costs.Slippage)/costs.PriceTick)*costs.PriceTick:
                    decimal.Floor(open*(1-costs.Slippage)/costs.PriceTick)*costs.PriceTick;
                if(price<=0){Reject("INVALID_EXECUTION_PRICE");continue;}
                long quantity=Math.Min(order.Shares,(long)decimal.Floor(b.Volume*costs.ParticipationRate/costs.LotSize)*costs.LotSize);
                if(order.Buy) {
                    // Cap using observable execution-open marks; missing held marks prevent additional exposure.
                    var marks=positions.Values.Select(p=>(Position:p,Open:indexed.GetValueOrDefault((date,p.Instrument))?.Open)).ToArray();
                    if(marks.Any(x=>x.Open is null)){Reject("INCOMPLETE_EXPOSURE_VALUATION");continue;}
                    decimal market=marks.Sum(x=>x.Position.Shares*x.Open!.Value),equity=cash+market;
                    decimal heldValue=(held?.Shares??0)*open;
                    decimal capacity=Math.Min(equity*policy.MaxPositionWeight-heldValue,equity*policy.MaxGrossExposure-market);
                    quantity=Math.Min(quantity,(long)decimal.Floor(Math.Max(0,capacity)/price/costs.LotSize)*costs.LotSize);
                    while(quantity>0) {
                        var fee=Math.Max(costs.MinimumCommission,quantity*price*costs.BuyCommission);
                        var afterEquity=equity-fee-quantity*(price-open);
                        if(quantity*price+fee<=cash&&heldValue+quantity*open<=afterEquity*policy.MaxPositionWeight&&market+quantity*open<=afterEquity*policy.MaxGrossExposure)break;
                        quantity-=costs.LotSize;
                    }
                } else quantity=Math.Min(quantity,held?.Shares??0);
                if(quantity<=0||(!costs.PartialFill&&quantity<order.Shares)){Reject("CASH_POSITION_OR_LIQUIDITY_LIMIT");continue;}
                decimal value=quantity*price,commission=Math.Max(costs.MinimumCommission,value*(order.Buy?costs.BuyCommission:costs.SellCommission)),tax=order.Buy?0:value*costs.SellTransactionTax;
                decimal pnl=0;
                if(order.Buy){cash-=value+commission;var oldShares=held?.Shares??0;var oldCost=oldShares*(held?.AverageCost??0);
                    positions[key]=new(key,oldShares+quantity,(oldCost+value+commission)/(oldShares+quantity),null,null,null,held?.EntrySession??t);
                } else {pnl=value-commission-tax-quantity*held!.AverageCost;cash+=value-commission-tax;
                    if(quantity==held.Shares)positions.Remove(key);else {positions[key]=held with{Shares=held.Shares-quantity};pending[key]=(order.Date,false,held.Shares-quantity);}}
                fees+=commission;taxes+=tax;realized+=pnl;var slip=quantity*Math.Abs(price-open);slippage+=slip;notional+=quantity*open;
                ledger.Add(new(ledger.Count+1,order.Date,date,key,order.Buy?"BUY":"SELL",order.Shares,quantity,price,commission,tax,slip,pnl,cash,
                    quantity<order.Shares?"PARTIAL":"FILLED",quantity<order.Shares?"LIQUIDITY_CASH_OR_POSITION_CAP":"NEXT_SESSION_OPEN"));
            }
            var marked=positions.Values.OrderBy(p=>p.Instrument,StringComparer.Ordinal).Select(p=>{
                var close=indexed.GetValueOrDefault((date,p.Instrument))?.Close;
                return p with{Mark=close,MarketValue=close*p.Shares,UnrealizedPnL=(close-p.AverageCost)*p.Shares};}).ToArray();
            bool complete=marked.All(p=>p.Mark.HasValue);decimal? mv=complete?marked.Sum(p=>p.MarketValue):null;decimal? total=cash+mv;
            if(total.HasValue)peak=Math.Max(peak,total.Value);
            var snapshot=new EquitySnapshot(date,cash,marked,mv,total,total>0?mv/total:null,realized,fees,taxes,
                previous>0&&total.HasValue?total/previous-1:null,total.HasValue?(peak-total)/peak:null,complete?[]:["MISSING_MARK_NO_FORCED_EXIT"]);
            curve.Add(snapshot);previous=total;
            if(cash<0)throw new InvalidDataException("NEGATIVE_CASH");
            foreach(var p in positions.Values)if(t-p.EntrySession+1>=policy.HoldingSessions)pending[p.Instrument]=(date,false,p.Shares);
            bool rebalance=t==0||policy.RebalanceMode switch {
                "Weekly"=>date.DayNumber/7!=sessions[t-1].DayNumber/7,
                "Biweekly"=>date.DayNumber/14!=sessions[t-1].DayNumber/14,
                "Monthly"=>date.Year!=sessions[t-1].Year||date.Month!=sessions[t-1].Month,
                _=>t%policy.RebalanceSessions==0};
            if(rebalance&&total.HasValue) {
                var available=signals.Where(s=>s.Date==date&&s.Score.HasValue&&(!policy.MinimumRiskQuality.HasValue||s.RiskQuality>=policy.MinimumRiskQuality)&&
                    (policy.Strategy!="SCORE_SWING_FILTER"||s.SwingEligible==true)).OrderByDescending(s=>s.Score).ThenBy(s=>s.Instrument,StringComparer.Ordinal).ToArray();
                if(policy.TopPercentile.HasValue&&available.Length>0){int n=Math.Max(1,(int)decimal.Ceiling(available.Length*policy.TopPercentile.Value));
                    decimal cutoff=available[n-1].Score!.Value;available=available.Where(s=>s.Score>=cutoff).ToArray();}
                if(policy.Strategy is "SCORE_THRESHOLD" or "SCORE_SWING_FILTER"||policy.TopPercentile.HasValue)available=available.Where(s=>s.Score>=policy.Threshold).ToArray();
                var targets=available.Take(policy.TopN).ToArray();
                if(policy.Strategy=="SCORE_REBALANCE")foreach(var p in positions.Values)if(!targets.Any(s=>s.Instrument==p.Instrument))pending[p.Instrument]=(date,false,p.Shares);
                foreach(var signal in targets)if(!positions.ContainsKey(signal.Instrument)&&!pending.ContainsKey(signal.Instrument)) {
                    var close=indexed.GetValueOrDefault((date,signal.Instrument))?.Close;if(close is null)continue;
                    decimal allocation=total.Value*Math.Min(policy.MaxPositionWeight,policy.MaxGrossExposure/policy.TopN);
                    long quantity=(long)decimal.Floor(allocation/close.Value/costs.LotSize)*costs.LotSize;
                    if(quantity>0)pending[signal.Instrument]=(date,true,quantity);
                }
            }
        }
        foreach(var item in pending.OrderBy(x=>x.Key,StringComparer.Ordinal))ledger.Add(new(ledger.Count+1,item.Value.Date,sessions[^1],item.Key,item.Value.Buy?"BUY":"SELL",
            item.Value.Shares,0,null,0,0,0,0,cash,"UNFINISHED","NO_NEXT_SESSION"));
        var end=curve[^1].Equity;var result=new PortfolioResult(ResearchMath.Digest(policy),costs.Digest,ledger.ToArray(),curve.ToArray(),fees,taxes,slippage,
            notional/policy.InitialCapital,end/policy.InitialCapital-1,end.HasValue?(end+fees+taxes+slippage)/policy.InitialCapital-1:null,positions.Count,"");
        return result with{Digest=ResearchMath.Digest(result)};
    }
}
