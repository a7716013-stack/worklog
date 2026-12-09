using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;
public static partial class ResearchPortfolio
{
    private sealed record PendingOrder(string Id,DateOnly Decision,string Instrument,bool Buy,long Requested,long Remaining,int Created,int Expires,long Filled=0);
    public static HardenedPortfolio Run(PortfolioPolicy policy,ExecutionCostPolicy costs,DateOnly[] sessions,ResearchBar[] bars,ModelSignal[] signals,
        HardeningProtocol protocol,CorporateActionArchive actions,InstrumentSector[] sectors,CancellationToken cancellationToken=default)
    {
        protocol.Validate();costs.Validate();CorporateActionValidation.Require(actions);
        if(sessions.Length==0||!sessions.SequenceEqual(sessions.Distinct().Order())||policy.InitialCapital<=0||policy.TopN<1||policy.RebalanceSessions<1||
            policy.MaxPositionWeight is <=0 or >1||policy.MaxGrossExposure is <=0 or >1||sessions[0]<costs.From||sessions[^1]>costs.To||
            bars.GroupBy(b=>(b.Date,b.Instrument)).Any(g=>g.Count()>1)||signals.GroupBy(s=>(s.Date,s.Instrument)).Any(g=>g.Count()>1)||
            bars.Any(b=>b.PriceBasis!="Raw"||b.SplitFactor!=1||b.CashDividend!=0||b.Open is <=0||b.Close is <=0||b.Volume<0||b.InstrumentType!=costs.InstrumentType)||
            signals.Any(s=>s.Score is <0 or >100||s.AvailableAt>new DateTimeOffset(s.Date.ToDateTime(TimeOnly.MaxValue),TimeSpan.Zero)))throw new ArgumentException("INVALID_V2_INPUT_OR_DOUBLE_ACTION_BASIS");
        var indexed=bars.ToDictionary(b=>(b.Date,b.Instrument));var held=new Dictionary<string,ResearchPosition>(StringComparer.Ordinal);
        var pending=new Dictionary<string,PendingOrder>(StringComparer.Ordinal);var orders=new List<ExecutionOrder>();var ledger=new List<TradeLedgerEntry>();
        var curve=new List<EquitySnapshot>();var rebalances=new List<RebalanceRow>();var risks=new List<DailyRisk>();var rejects=new List<ExecutionRejection>();
        var settlements=new List<SettlementEntry>();var unsettled=new List<(int Due,decimal Amount)>();var cashflows=new List<CorporateCashFlow>();
        var accounting=new List<DailyAccounting>();
        var receivables=new Dictionary<string,(string Instrument,decimal Cash,long Shares,DateOnly Due,decimal Basis,bool Income)>();
        decimal cash=policy.InitialCapital,fees=0,taxes=0,slippage=0,realized=0,notional=0,peak=policy.InitialCapital;decimal? previous=policy.InitialCapital;
        int closed=0,sequence=0;var traded=new HashSet<string>();int unit=protocol.Rebalance.AllowOddLots?1:costs.LotSize;
        void Complete(PendingOrder o,string status,string reason)=>orders.Add(new(o.Id,o.Decision,o.Instrument,o.Buy?"BUY":"SELL",o.Requested,o.Filled,status,reason));
        for(int t=0;t<sessions.Length;t++) {
            cancellationToken.ThrowIfCancellationRequested();var date=sessions[t];
            foreach(var due in unsettled.Where(x=>x.Due<=t).ToArray()){cash+=due.Amount;unsettled.Remove(due);}
            foreach(var action in actions.Actions.OrderBy(a=>a.Id,StringComparer.Ordinal)) {
                held.TryGetValue(action.Instrument,out var p);
                if(action.RecordDate==date&&action.Kind is "CashDividend" or "StockDividend"&&p is not null) {
                    decimal extra=action.Kind=="StockDividend"?p.Shares*(action.ShareFactor-1):0;
                    if(extra<0||extra!=decimal.Truncate(extra))throw new InvalidDataException("FRACTIONAL_STOCK_DIVIDEND_REQUIRES_EVIDENCE");
                    decimal basis=extra>0?p.Shares*p.AverageCost*extra/(p.Shares+extra):0;
                    if(basis>0)held[action.Instrument]=p with{AverageCost=(p.Shares*p.AverageCost-basis)/p.Shares};
                    receivables[action.Id]=(action.Instrument,p.Shares*action.CashPerShare,(long)extra,action.PaymentDate,basis,action.Kind=="CashDividend");
                    cashflows.Add(new(date,action.Id,action.Instrument,"ENTITLEMENT",p.Shares*action.CashPerShare,(long)extra,"BEGINNING_OF_RECORD_DATE_HOLDINGS"));
                }
                if(action.EffectiveDate==date&&p is not null&&action.Kind is "StockSplit" or "CapitalReduction") {
                    if(receivables.Values.Any(r=>r.Instrument==action.Instrument&&r.Shares>0))throw new InvalidDataException("OVERLAPPING_UNPAID_STOCK_ACTION_REQUIRES_ENTITLEMENT_EVIDENCE");
                    decimal quantity=p.Shares*action.ShareFactor;if(quantity!=decimal.Truncate(quantity))throw new InvalidDataException("FRACTIONAL_ACTION_REQUIRES_EVIDENCE");
                    var compensation=p.Shares*action.CashPerShare;var originalCost=p.Shares*p.AverageCost;
                    if(compensation>originalCost)throw new InvalidDataException("CAPITAL_RETURN_EXCEEDS_BASIS_REQUIRES_POLICY");
                    held[action.Instrument]=p with{Shares=(long)quantity,AverageCost=(originalCost-compensation)/quantity};
                    if(compensation>0)receivables[action.Id]=(action.Instrument,compensation,0,action.PaymentDate,0,false);
                    cashflows.Add(new(date,action.Id,action.Instrument,action.Kind,compensation,(long)quantity-p.Shares,"RAW_BASIS_ADJUSTED_ONCE"));
                    if(pending.Remove(action.Instrument,out var cancelled))Complete(cancelled,"CANCELLED","CORPORATE_ACTION_REQUIRES_NEW_TARGET");
                }
                if(action.EffectiveDate==date&&p is not null&&action.Kind=="IdentityChange") {
                    if(held.ContainsKey(action.NewInstrument!))throw new InvalidDataException("IDENTITY_POSITION_COLLISION");
                    held.Remove(action.Instrument);held[action.NewInstrument!]=p with{Instrument=action.NewInstrument!};
                    if(pending.Remove(action.Instrument,out var cancelled))Complete(cancelled,"CANCELLED","IDENTITY_CHANGE");
                    foreach(var key in receivables.Keys.ToArray())if(receivables[key].Instrument==action.Instrument){var old=receivables[key];receivables[key]=old with{Instrument=action.NewInstrument!};}
                    cashflows.Add(new(date,action.Id,action.Instrument,"IdentityChange",0,p.Shares,action.NewInstrument!));
                }
            }
            foreach(var pair in receivables.Where(x=>x.Value.Due<=date).ToArray()) {
                var due=pair.Value;cash+=due.Cash;if(due.Income)realized+=due.Cash;
                if(due.Shares>0){var p=held.GetValueOrDefault(due.Instrument);long shares=(p?.Shares??0)+due.Shares;held[due.Instrument]=new(due.Instrument,shares,((p?.Shares??0)*(p?.AverageCost??0)+due.Basis)/shares,null,null,null,p?.EntrySession??t);}
                cashflows.Add(new(date,pair.Key,due.Instrument,"PAYMENT",due.Cash,due.Shares,"ACTUAL_PAYMENT_DATE"));receivables.Remove(pair.Key);
            }
            foreach(var pair in pending.OrderBy(x=>x.Value.Buy).ThenBy(x=>x.Key,StringComparer.Ordinal).ToArray()) {
                var o=pair.Value;var p=held.GetValueOrDefault(o.Instrument);var b=indexed.GetValueOrDefault((date,o.Instrument));
                if(t>o.Expires){pending.Remove(pair.Key);Complete(o,"EXPIRED","ORDER_EXPIRY");continue;}
                bool blockedAction=actions.Actions.Any(a=>a.Instrument==o.Instrument&&a.EffectiveDate<=date&&(a.Kind=="Delisting"||a.Kind=="Suspension"&&(a.ResumeDate is null||date<a.ResumeDate)));
                var prior=bars.Where(x=>x.Instrument==o.Instrument&&x.Date<date).OrderByDescending(x=>x.Date).FirstOrDefault();
                string? reason=blockedAction?"CORPORATE_ACTION_NOT_TRADABLE":b is null?"MISSING_BAR":b.Delisted?"DELISTED_NO_EXIT":b.Suspended?"SUSPENDED":b.Open is null?"MISSING_OPEN":
                    o.Buy&&b.LimitUp?"LIMIT_UP":!o.Buy&&b.LimitDown?"LIMIT_DOWN":prior is null||prior.Volume<=0||b.Volume<=0?"NO_KNOWN_LIQUIDITY":null;
                void Reject(string code){rejects.Add(new(date,protocol.Digest,o.Instrument,"Fill","OrderAttempt",code,[],o.Id));ledger.Add(new(ledger.Count+1,o.Decision,date,o.Instrument,o.Buy?"BUY":"SELL",o.Remaining,0,null,0,0,0,0,cash,"UNFILLED",code));}
                if(reason is not null){Reject(reason);continue;}
                decimal open=b!.Open!.Value;decimal price=o.Buy?decimal.Ceiling(open*(1+costs.Slippage)/costs.PriceTick)*costs.PriceTick:decimal.Floor(open*(1-costs.Slippage)/costs.PriceTick)*costs.PriceTick;
                if(price<=0){Reject("INVALID_EXECUTION_PRICE");continue;}
                long quantity=Math.Min(o.Remaining,(long)decimal.Floor(Math.Min(prior!.Volume,b.Volume)*Math.Min(costs.ParticipationRate,protocol.Risk.MaxParticipation)/unit)*unit);
                if(o.Buy) {
                    var marks=held.Values.Select(h=>(P:h,Open:indexed.GetValueOrDefault((date,h.Instrument))?.Open)).ToArray();
                    if(marks.Any(x=>x.Open is null)){Reject("INCOMPLETE_EXPOSURE_MARKS");continue;}
                    decimal market=marks.Sum(x=>x.P.Shares*x.Open!.Value),equity=cash+unsettled.Sum(x=>x.Amount)+receivables.Sum(x=>x.Value.Cash)+market;
                    decimal maxPosition=Math.Min(policy.MaxPositionWeight,protocol.Risk.MaxPosition),maxExposure=Math.Min(policy.MaxGrossExposure,protocol.Risk.MaxExposure);
                    var availableCash=cash*(1-protocol.Rebalance.CashReserve);
                    while(quantity>0){var commission=Math.Max(costs.MinimumCommission,quantity*price*costs.BuyCommission);var after=equity-commission-quantity*(price-open);
                        if(quantity*price+commission<=availableCash&&market+quantity*open<=after*maxExposure&&(p?.Shares??0)*open+quantity*open<=after*maxPosition)break;quantity-=unit;}
                }else quantity=Math.Min(quantity,(p?.Shares??0)/unit*unit);
                if(quantity<=0||!costs.PartialFill&&quantity<o.Remaining){Reject("CASH_POSITION_OR_LIQUIDITY_LIMIT");continue;}
                decimal value=price*quantity,fee=Math.Max(costs.MinimumCommission,value*(o.Buy?costs.BuyCommission:costs.SellCommission)),tax=o.Buy?0:value*costs.SellTransactionTax,pnl=0;
                if(o.Buy){cash-=value+fee;long shares=(p?.Shares??0)+quantity;held[o.Instrument]=new(o.Instrument,shares,((p?.Shares??0)*(p?.AverageCost??0)+value+fee)/shares,null,null,null,p?.EntrySession??t);}
                else {pnl=value-fee-tax-quantity*p!.AverageCost;decimal proceeds=value-fee-tax;
                    if(protocol.Rebalance.ReuseUnsettledProceeds||protocol.Rebalance.SettlementSessions==0)cash+=proceeds;else unsettled.Add((t+protocol.Rebalance.SettlementSessions,proceeds));
                    settlements.Add(new(date,t+protocol.Rebalance.SettlementSessions<sessions.Length?sessions[t+protocol.Rebalance.SettlementSessions]:null,proceeds,o.Id));
                    if(quantity==p.Shares){held.Remove(o.Instrument);if(!receivables.Values.Any(r=>r.Instrument==o.Instrument&&r.Shares>0))closed++;}else held[o.Instrument]=p with{Shares=p.Shares-quantity};}
                fees+=fee;taxes+=tax;realized+=pnl;var slip=quantity*Math.Abs(price-open);slippage+=slip;notional+=quantity*open;traded.Add(o.Instrument);
                ledger.Add(new(ledger.Count+1,o.Decision,date,o.Instrument,o.Buy?"BUY":"SELL",o.Remaining,quantity,price,fee,tax,slip,pnl,cash,quantity<o.Remaining?"PARTIAL":"FILLED",o.Id));
                var next=o with{Remaining=o.Remaining-quantity,Filled=o.Filled+quantity};if(next.Remaining==0){pending.Remove(pair.Key);Complete(next,"FILLED","COMPLETED");}else pending[pair.Key]=next;
            }
            var marked=held.Values.OrderBy(x=>x.Instrument,StringComparer.Ordinal).Select(p=>{var mark=indexed.GetValueOrDefault((date,p.Instrument))?.Close;return p with{Mark=mark,MarketValue=mark*p.Shares,UnrealizedPnL=(mark-p.AverageCost)*p.Shares};}).ToArray();
            bool complete=marked.All(p=>p.Mark.HasValue)&&receivables.Values.All(x=>x.Shares==0||indexed.GetValueOrDefault((date,x.Instrument))?.Close is not null);
            decimal receivableValue=receivables.Sum(x=>x.Value.Cash+x.Value.Shares*(indexed.GetValueOrDefault((date,x.Value.Instrument))?.Close??0));
            decimal? marketValue=complete?marked.Sum(x=>x.MarketValue):null,total=cash+unsettled.Sum(x=>x.Amount)+receivableValue+marketValue;
            if(total.HasValue)peak=Math.Max(peak,total.Value);var snapshot=new EquitySnapshot(date,cash,marked,marketValue,total,total>0?marketValue/total:null,realized,fees,taxes,
                previous>0?total/previous-1:null,total.HasValue?(peak-total)/peak:null,complete?[]:["MISSING_MARK_OR_RECEIVABLE_VALUATION"]);curve.Add(snapshot);previous=total;
            var cashReceivable=receivables.Values.Sum(r=>r.Cash);var stockBasis=receivables.Values.Sum(r=>r.Basis);
            var stockValue=receivableValue-cashReceivable;var pendingIncome=receivables.Values.Where(r=>r.Income).Sum(r=>r.Cash);
            decimal? reconciliation=complete?total-policy.InitialCapital-realized-marked.Sum(p=>p.UnrealizedPnL)-(stockValue-stockBasis)-pendingIncome:null;
            accounting.Add(new(date,cash,unsettled.Sum(x=>x.Amount),cashReceivable,stockValue,stockBasis,marketValue,total,reconciliation));
            if(reconciliation is {} difference&&Math.Abs(difference)>.000001m)throw new InvalidDataException("ACCOUNTING_RECONCILIATION_FAILED");
            var risk=DailyPortfolioRisk.Calculate(snapshot,curve.ToArray(),bars,sectors,protocol.Risk);risks.Add(risk);
            bool scheduled=t==0||policy.RebalanceMode switch {"Weekly"=>date.DayNumber/7!=sessions[t-1].DayNumber/7,"Biweekly"=>date.DayNumber/14!=sessions[t-1].DayNumber/14,"Monthly"=>date.Month!=sessions[t-1].Month||date.Year!=sessions[t-1].Year,_=>t%policy.RebalanceSessions==0};
            if((scheduled||risk.ReductionSignal)&&total is >0) {
                foreach(var o in pending.Values)Complete(o,"CANCELLED","SUPERSEDED_TARGET");pending.Clear();
                var selected=signals.Where(s=>s.Date==date&&s.Score>=policy.Threshold&&(!policy.MinimumRiskQuality.HasValue||s.RiskQuality>=policy.MinimumRiskQuality)&&
                    (policy.Strategy!="SCORE_SWING_FILTER"||s.SwingEligible==true)).OrderByDescending(s=>s.Score).ThenBy(s=>s.Instrument,StringComparer.Ordinal).Take(policy.TopN).ToArray();
                var weights=new Dictionary<string,decimal>();
                for(int i=0;i<selected.Length;i++) {
                    var s=selected[i];var history=bars.Where(b=>b.Instrument==s.Instrument&&b.Date<=date&&b.Close.HasValue).OrderByDescending(b=>b.Date).Take(protocol.Rebalance.VolatilityLookback+1).OrderBy(b=>b.Date).ToArray();
                    var vol=history.Length==protocol.Rebalance.VolatilityLookback+1?ResearchMath.StdDev(history.Skip(1).Select((b,j)=>b.Close!.Value/history[j].Close!.Value-1)):null;
                    decimal? w=protocol.Rebalance.Allocation switch {"ScoreWeighted"=>s.Score,"RankWeighted"=>selected.Length-i,"InverseVolatility"=>vol>0?1/vol:null,"RiskBudget"=>vol>0&&protocol.Rebalance.RiskBudgets.TryGetValue(s.Instrument,out var budget)?(decimal)Math.Sqrt((double)budget)/vol:null,_=>1};
                    if(w is >0)weights[s.Instrument]=w.Value;else rejects.Add(new(date,protocol.Digest,s.Instrument,"Allocation","Instrument","INSUFFICIENT_VOLATILITY_OR_RISK_BUDGET",[],null));
                }
                decimal sum=weights.Values.Sum(),exposure=Math.Min(policy.MaxGrossExposure,protocol.Risk.MaxExposure)*(1-protocol.Rebalance.CashReserve);
                if(risk.ReductionSignal)exposure=Math.Min(exposure,(risk.Exposure.Value??0)*.5m);
                var sectorUsed=new Dictionary<string,decimal>();
                foreach(var key in weights.Keys.ToArray()) {
                    var sector=sectors.Where(s=>s.Instrument==key&&s.From<=date&&s.To>=date&&s.AvailableAt<=new DateTimeOffset(date.ToDateTime(TimeOnly.MaxValue),TimeSpan.Zero)).OrderByDescending(s=>s.AvailableAt).FirstOrDefault()?.Sector;
                    var w=sum>0?Math.Min(weights[key]/sum*exposure,Math.Min(policy.MaxPositionWeight,protocol.Risk.MaxPosition)):0;
                    if(sector is null){w=0;rejects.Add(new(date,protocol.Digest,key,"Allocation","Instrument","MISSING_PIT_SECTOR",[],null));}
                    else{w=Math.Min(w,Math.Max(0,protocol.Risk.MaxSector-sectorUsed.GetValueOrDefault(sector)));sectorUsed[sector]=sectorUsed.GetValueOrDefault(sector)+w;}weights[key]=w;
                }
                foreach(var key in held.Keys.Concat(weights.Keys).Distinct().Order(StringComparer.Ordinal)) {
                    var close=indexed.GetValueOrDefault((date,key))?.Close;long actual=held.GetValueOrDefault(key)?.Shares??0;decimal target=weights.GetValueOrDefault(key);
                    long shares=close is >0?(long)decimal.Floor(total.Value*target/close.Value/unit)*unit:actual;long delta=shares-actual;decimal? actualWeight=close*actual/total;
                    rebalances.Add(new(date,key,target,actualWeight,shares,actual,delta,cash,close is null?"MISSING_MARK":risk.ReductionSignal?"RISK_REDUCTION_TARGET":"SCHEDULED_TARGET"));
                    if(delta==0||close is null||Math.Abs((actualWeight??target)-target)<=protocol.Rebalance.WeightTolerance)continue;
                    var id="order-"+(++sequence);pending[key]=new(id,date,key,delta>0,Math.Abs(delta),Math.Abs(delta),t,t+protocol.Rebalance.OrderExpirySessions);
                }
            }
            if(cash<0)throw new InvalidDataException("NEGATIVE_SETTLED_CASH");
        }
        foreach(var o in pending.Values)Complete(o,"UNFINISHED","NO_NEXT_SESSION");
        var end=curve[^1].Equity;var portfolio=new PortfolioResult(ResearchMath.Digest(new{policy,protocol}),costs.Digest,ledger.ToArray(),curve.ToArray(),fees,taxes,slippage,notional/policy.InitialCapital,
            end/policy.InitialCapital-1,end.HasValue?(end+fees+taxes+slippage)/policy.InitialCapital-1:null,held.Count,"");portfolio=portfolio with{Digest=ResearchMath.Digest(portfolio)};
        decimal coverage=(decimal)curve.Count(e=>e.Equity.HasValue)/curve.Count;string status=ResearchValidity.Classify(protocol.Samples,ledger.Count(t=>t.FilledShares>0),closed,traded.Count,coverage);
        var result=new HardenedPortfolio(portfolio,orders.ToArray(),rebalances.ToArray(),settlements.ToArray(),cashflows.ToArray(),accounting.ToArray(),risks.ToArray(),rejects.ToArray(),closed,traded.Count,coverage,status,"");
        return result with{Digest=ResearchMath.Digest(result)};
    }
}
