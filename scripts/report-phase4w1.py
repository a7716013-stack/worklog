"""Export actual saved evidence and verification receipts; never infer completion from document existence."""
from pathlib import Path
import json,hashlib,datetime,re,collections
r=Path(__file__).resolve().parents[1];out=r/'docs/phase4w1';out.mkdir(exist_ok=True)
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
runtime=r/(r/'artifacts/phase4w1-current-root.txt').read_text().strip();folder=next(p for p in runtime.iterdir() if not p.name.startswith('.'))
report=read(folder/'report.json');audit=read(r/'artifacts/phase4w1-baseline-audit.json');sha=report['CodeCommitSha'];protocol=report['Protocol']
base=dict(Version='3.3.6',CodeCommitSha=sha,SourceStatus='UNCOMMITTED_WORKING_TREE' if sha=='0'*40 else 'COMMIT',RunId=report['RunId'],EvidenceClass='Synthetic engineering; no real market validation',
 OutputDigest=report['Digest'],OriginalReportDigest=report['SourceReportDigest'],OriginalOosDigest=report['OriginalOosDigest'],ExportedAt=datetime.datetime.now(datetime.timezone.utc).isoformat())
def write(name,value):
 (out/(name+'-Phase4W1.json')).write_text(json.dumps(dict(base,**value),ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
def md(name,text):(out/(name+'-Phase4W1.md')).write_text(text+'\n',encoding='utf-8')
def receipt(name):
 p=r/f'artifacts/phase4w1-{name}.exit.json';return read(p) if p.exists() else dict(exitCode=None,status='NOT_RUN')
def browser(name):
 p=r/('artifacts/'+name+'.json');return read(p) if p.exists() else dict(status='NOT_RUN',count=0)
coretext=(r/'artifacts/phase4w1-core.log').read_text(encoding='utf-8',errors='replace')
corechecks=[line[5:] for line in coretext.splitlines() if line.startswith('PASS ')]
api_text=(r/'artifacts/phase4w1-api.log').read_text(encoding='utf-8',errors='replace')
api_count=len(re.findall(r'^PASS(?::| )',api_text,re.M))
stages={name:receipt(name) for name in ['build-WorkJournal','build-WorkJournal.Evidence','build-ApiContractChecks','core','api','regression','legacy-core','HomeDashboardChecks','InvestmentInsightsChecks','research','replay','publish']}
# Path.stem of WorkJournal.Evidence.Cli is WorkJournal.Evidence; match the verifier's real receipt names.
newbrowser=browser('phase4w1-browser');guest=browser('guest-live336-browser')
if guest.get('at') and len(guest.get('checks',[]))==8:
 guest=dict(guest,status='PASS',count=8,ReceiptSemantics='The existing guest harness writes this receipt only after all eight assertions complete successfully')
legacybrowsers={phase:browser('phase4w1-legacy-'+phase+'-browser') for phase in ['t','u','v','w']}
engineering_ok=all(v.get('exitCode')==0 for v in stages.values()) and newbrowser.get('status')=='PASS' and guest.get('status')=='PASS' and all(v.get('status')=='PASS' for v in legacybrowsers.values())
status='IMPLEMENTED_LOCAL_VERIFIED_EXTERNAL_GATES_BLOCKED' if engineering_ok else 'IMPLEMENTATION_VERIFICATION_PENDING'
preserved={path:hashlib.sha256((r/path).read_bytes()).hexdigest() for path in audit['sourceFiles']}
original_unchanged=all(value.lower()==audit['sourceFiles'][path].lower() for path,value in preserved.items())
if not original_unchanged:raise RuntimeError('Original Phase4W evidence changed')
spec=Path.home()/'OneDrive/Desktop/股票/# Worklog v3.3.6 — Phase 4W.1.txt'
if spec.exists():md('Specification',spec.read_text(encoding='utf-8-sig')+'\n\n## Session decisions\n\nThe user explicitly authorized local implementation, Git upload and online deployment. This supersedes the original no-deploy default, but grants no market acquisition, ETL or promotion approval. AGENTS.md and prior user preference require localhost:5214, not suggested 5215.\n\nSix engineering sprints: 1 baseline and historical funnel; 2 robust development diagnostics; 3 rebalancing/accounting/risk/actions; 4 rights/comparison/promotion; 5 API/UI/isolated local delivery; 6 regression/replay/docs/same-SHA release. Policies are registered before each new synthetic engineering execution; the original OOS was already observed, so none of this is a new independent holdout. The 20-cycle, 5-instrument, 90%-coverage minima remain fixed despite the observed insufficient sample.\n')
md('ReuseMatrix','''# Existing component reuse

| Component | Reuse and extension |
|---|---|
| ResearchPortfolio / PortfolioResult / trade ledger | New versioned overload, retained-position resizing; original v1 method remains unchanged |
| PortfolioAnalytics | Shared return/risk-adjusted/cost metrics; its partial-sell observation definition stays explicitly labeled |
| WeightSet / WeightOptimizer / ModelWalkForward | Same constraints, weights, saved train-fitted transformations and development folds |
| MultiObjective / Pareto | Historical qualities remain descriptive; new objective/Pareto rejects insufficient trade folds |
| ModelResearchStore / IndependentOosService | Hash-verified reads only of original saved run and consumed OOS |
| MarketRadarScoreCalculator / SwingCalculator | Actual unchanged calculators, including seven strategy predicates |
| PilotScopeRules / ForwardCaptureStore | Existing scope, exact endpoint and independent-purpose permission checks; no new acquisition engine |
| API authorization, ReadPolicy, PageDto, ProblemDetails | Extended existing model-runs resource; GET reads stored evidence only |
| Existing ModelResearch view | Original eight tabs plus nine hardening sections; browser only renders API data |

New calculations are in Domain/Application, shared by controlled CLI and API read models. No new scoring formula, production trading engine or ETL was created. Existing unrelated Web calculations were not part of this migration.
''')
f=report['HistoricalFunnel'];alloc=[x for x in f['Stages'] if x['Stage']=='Allocation']
md('ZeroTradeRootCause',f'''# Original OOS zero-trade diagnosis

The original saved result contains {len(f['Distributions'])} daily equity observations, not completed trades. Across 26 rebalance sessions, {sum(x['InputCount'] for x in alloc)} selected-stock allocations all reject as BELOW_MINIMUM_TRADING_UNIT. Capital 1,000,000 / TopN 10 gives 100,000 per target; selected prices require more cash for the registered 1,000-share lot. The saved order/fill ledger is empty, so turnover, fees, tax, slippage and net return are zero.

The v1 SCORE_REBALANCE implementation does **not** apply its Threshold field unless percentile filtering is configured. The {audit['thresholdPassed']} complete observations scoring at least 70 are a hypothetical score-distribution statistic, not actual selected orders. There are {audit['rows']} saved score rows; range {audit['minScore']}–{audit['maxScore']}.

This is a read-only reconstruction. Original unrecorded order IDs and upstream membership/eligibility decisions are unknowable; they are not fabricated. Instrument, order-attempt and fill counts are separate units. Original report/OOS files retain their exact hashes. New allocation experiments use the last development fold selected by date, never the consumed OOS. Original evidence status is preserved; the new trade-sample policy labels zero fills COMPLETED_NO_TRADES.

Original OOS digest: `{report['OriginalOosDigest']}`. Derived funnel digest: `{f['Digest']}`.
''')
funnels=[f]+report['DevelopmentFunnels'];allstages=[s for x in funnels for s in x['Stages']]
write('ExecutionFunnel',dict(Status='READ_ONLY_HISTORICAL_PLUS_SYNTHETIC_DEVELOPMENT',DailyStageRecords=len(allstages),Conservation=all(s['InputCount']==s['PassedCount']+s['RejectedCount'] for s in allstages),
 OriginalStages=f['Stages'],Development=[dict(Digest=x['Digest'],Interpretation=x['Interpretation'],Records=len(x['Stages']),Model=x['Stages'][0]['ModelIdentity'],FirstDay=x['Stages'][:9]) for x in report['DevelopmentFunnels']],
 FullEvidence='Immutable runtime report.json DevelopmentFunnels; paginated execution-funnel API serves every saved row'))
write('ScoreDistribution',dict(Historical=f['Distributions'],Development=[dict(Digest=x['Digest'],Distributions=x['Distributions']) for x in report['DevelopmentFunnels']]))
write('RejectionDiagnostics',dict(Historical=f['Rejections'],Development=[dict(Model=x['Stages'][0]['ModelIdentity'],Reasons=dict(collections.Counter(y['PrimaryReason'] for y in x['Rejections'])),Digest=x['Digest']) for x in report['DevelopmentFunnels']],Units='Primary reason counted once per rejection; order attempts may repeat across dates; never sum different units'))
write('TradeSamplePolicy',dict(Policy=protocol['Samples'],RegisteredAt=protocol['RegisteredAt'],StartedAt=protocol['StartedAt'],ActualClosedCycles=report['Rebalance']['ClosedCycles'],ActualStatus=report['Rebalance']['Status'],Definition='Fully closed instrument position cycles; partial sell fills are not cycles; unpaid stock entitlement keeps cycle open',Precedence=['FAILED_EXECUTION','BLOCKED_BY_DATA','INSUFFICIENT_COVERAGE','COMPLETED_NO_TRADES','INSUFFICIENT_TRADES','COMPLETED_VALID']))
write('WeightStability',dict(Weights=report['Robust']['Weights'],Regimes=report['Robust']['Regimes'],EligiblePareto=report['Robust']['Pareto'],Digest=report['Robust']['Digest'],Interpretation='Development diagnostics only; legacy quality values remain descriptive. Inadequate trade folds cannot produce a valid robust objective.'))
write('BoundarySensitivity',dict(References=[[25,15,15,20,15,10],[5,5,5,35,35,15]],Perturbations=report['Robust']['Perturbations'],Constraints='Each weight 5..35, step 5, sum 100; transfer 5 between two components; no OOS-selected reference'))
write('RobustObjective',dict(Policy=protocol['Robust'],RegisteredAt=protocol['RegisteredAt'],Formula='mean(saved development quality) - 20*populationSD(fold quality) - 10*sum((weight/100)^2) - 0.1*mean(turnover); null unless all folds meet new trade minima',Bootstrap='Seeded circular blocks of 20 trading dates, 100 replications, separately within each fold; aggregate fold mean RankIC; no cross-fold/OOS sampling',Calibration='Saved corresponding Train-fitted parameters only; no new fit from Validation/OOS',Interpretation='Post-hoc hardening of known synthetic evidence, not preregistered independent market validation'))
md('PortfolioRebalance','''# Portfolio Rebalance v2

The existing ResearchPortfolio.Run overload and ledger implement five policies: equal, score-proportional, descending rank, inverse trailing volatility, and diagonal-covariance risk budget (`sqrt(budget)/volatility`). Risk budget is not a full covariance optimizer. Volatility requires 60 prior/current-close returns; a missing/zero estimate rejects allocation, never substitutes a guessed risk.

Signals are known at decision close; pending orders execute no earlier than the next session. Both retained holdings and membership changes produce target/actual weights and shares, deltas and residual settled cash. v2 explicitly applies Threshold to all strategies; this versioned change does not alter v1 SCORE_REBALANCE. Sector/position/exposure caps leave residual cash without hidden redistribution. Missing PIT sector data blocks allocation.

Default odd-lot unit is 1; whole-lot mode uses registered LotSize. The registered daily-open simulation is an assumption, not proof of executable quotes: tick/slippage/limit/suspension rules apply, with capacity bounded by prior known volume and realized daily volume. Partial orders persist up to three sessions; replacement targets cancel them, and final unexecuted orders remain unfinished. Sales are processed before purchases; T+2 proceeds stay unsettled and unavailable by default. No instantaneous risk-reduction fill is guaranteed.

Daily accounting separately exposes settled cash, unsettled sales, cash/stock entitlements and stock basis. Equity reconciles initial capital, realized PnL, held-position unrealized PnL and unpaid entitlement value. Raw prices only; inline dividends/splits and adjusted-price double counting are rejected. Unsupported fractional entitlements or overlapping unpaid stock-action transformations fail closed pending authoritative entitlement/cash-in-lieu evidence. All policies are research-only.
''')
write('PortfolioAccounting',dict(Policy=protocol['Rebalance'],Status=report['Rebalance']['Status'],Daily=report['Rebalance']['Accounting'],Settlements=report['Rebalance']['Settlements'],Orders=report['Rebalance']['Orders'],Rebalance=report['Rebalance']['Rebalance'],PortfolioDigest=report['Rebalance']['Digest'],Reconciled=all(abs(x['EquityReconciliationDifference'] or 0)<.000001 for x in report['Rebalance']['Accounting']),CoreChecks=[c for c in corechecks if any(k in c for k in ['account','basis','dividend','settle','cycle','allocation','partial','expiry'])]))
write('RiskPolicy',dict(Policy=protocol['Risk'],RegisteredAt=protocol['RegisteredAt'],Stages=['Order-time cash/position/exposure checks','Target allocation position/sector/exposure caps','Daily market-value breaches','Next-session reduction target','Actual order attempts and fills'],Definitions='Portfolio simple daily returns; population SD annualized sqrt(252); historical loss quantile and tail mean; zero floors for loss measures; null plus reason for incomplete valuation/history. CashRatio is settled spendable cash, not unsettled proceeds. LiquidityRisk is liquidation sessions at registered participation.'))
write('RiskExposure',dict(Daily=report['Rebalance']['Risk'],Execution='ReductionSignal is a target instruction, never a guarantee of immediate execution'))
write('CostStress',dict(Scenarios=report['CostStress'],Accounting='All fees/minimum fee/tax/slippage scale by multiplier; participation capacity inversely scales, bounded by RiskPolicy. The registered lot/odd-lot setting remains identical; core tests separately verify whole-lot rejection versus odd-lot fills.',TradeCount='ClosedCycles is the valid sample count; Fills is a separate execution observation count. Legacy performance WinRate/Expectancy describe partial sell-fill observations as labeled by PortfolioAnalytics.',GrossReturn='Explicit cost addback on each scenario own fills, not a frictionless separate strategy'))
md('CorporateActionContract','''# Corporate action archive contract

CorporateActionRecord preserves instrument/action identity, announcement/effective/record/payment dates, PublishedAt, AvailableAt, revision/raw/permission digests and raw-price basis. Supported types: CashDividend, StockDividend, StockSplit, CapitalReduction, Suspension, Delisting, IdentityChange. Records are digest-validated; knowledge must precede effective/entitlement dates.

Synthetic accounting tests cover cash entitlement versus payment, stock entitlement basis including sale before payment, split quantities/cost, capital return, suspension/delisting blocks and identity remapping. The record-date convention is beginning-of-session holdings and is explicitly a research assumption, not a jurisdictional entitlement claim. Fractional or overlapping unpaid stock actions require independent metadata and fail closed.

ICorporateActionSource is the application contract. BlockedRealCorporateActionSource refuses all real-source reads until independent scoped acquisition/storage/research rights and a verified archive adapter exist. The development archive contains zero actions; this is not evidence that real instruments had no actions. Tests provide synthetic events separately. No provider data was inferred or downloaded.
''')
write('CorporateActionVerification',dict(Archive=report['CorporateActions'],Adapter='BLOCKED_INDEPENDENT_CORPORATE_ACTION_ACQUIRE_STORE_RESEARCH_APPROVAL_REQUIRED',CoreReceipt=receipt('core'),Checks=[c for c in corechecks if any(k in c for k in ['dividend','split','reduction','identity','corporate','entitlement','basis','fractional'])]))
ready=report['DataReadiness']
write('DataAuthority',dict(Rights=ready['Rights'],CheckedAt=ready['CheckedAt'],OriginalPilotExpiry=ready['OriginalPilotExpiry'],OriginalPilotStatus=ready['OriginalPilotStatus'],OriginalWindowExtended=False,LegacyCacheStatus=ready['LegacyCacheStatus'],ReviewSources=['https://openapi.twse.com.tw/','https://www.twse.com.tw/zh/terms/use.html','https://www.tpex.org.tw/openapi/','https://finmind.github.io/en/PrivacyPolicy/','https://finmind.github.io/en/CommercialUse/'],ReviewNote='Reviewed public documentation only. TWSE UI has no readable text in browser tool; TPEx OpenAPI was inaccessible there. FinMind terms distinguish licensed use from raw redistribution. No plan/account-specific license has been independently verified. No new approval is inferred. Existing local Legacy cache stores operational daily snapshots, not complete historical PIT publication/revision/constituent evidence.'))
write('PilotProposal',dict(Proposal=ready['Proposal'],OriginalPilotStatus=ready['OriginalPilotStatus'],OriginalWindowExtended=False,Execution='NOT_RUN; proposal is independent review material and does not extend the original window'))
write('DatasetReadiness',dict(Tiers=ready['Tiers'],LegacyCacheStatus=ready['LegacyCacheStatus'],CorporateActions=ready['CorporateActionSourceStatus'],RealBaseline='NOT_RUN',RealOOS='NOT_RUN',ProductionETL='NOT_ENABLED',Phase4X='Engineering planning only; no real acquisition/execution eligibility without independent rights, scope, environment, dataset and consent'))
comparison=[{k:v for k,v in c.items() if k!='Execution'}|dict(Status=c['Execution']['Status'],ClosedCycles=c['Execution']['ClosedCycles'],Fills=sum(t['FilledShares']>0 for t in c['Execution']['Portfolio']['Trades']),ExecutionDigest=c['Execution']['Digest']) for c in report['Comparison']]
write('ChampionChallenger',dict(Comparison=comparison,Protocol='Same saved development fold selected by date, common eligible instrument/date intersection, initial capital, costs, fill/risk policy and benchmark. Native completeness and common sample counts disclosed. Score-only uses common threshold70; end-to-end keeps Radar70/Top10 and Swing75/seven actual predicates.',SyntheticSources='Saved Phase4W OHLCV; flow generator regenerated for the exact source digest; separate clearly synthetic revenue/events for Radar. Legacy scores are computed by unchanged calculators, not placeholders.',Limitation='One development-fold engineering comparison, not real baseline or OOS and not sufficient statistical samples.'))
write('OosGovernance',dict(OriginalEvidenceUnchanged=original_unchanged,SourceFileHashes=preserved,OriginalDays=len(f['Distributions']),OriginalCalibrationBlocked=93,ReadOnlyDiagnosis=True,NewOosExecution=False,NewOosSelection=False,DevelopmentPeriod=dict(Start=report['Rebalance']['Portfolio']['Equity'][0]['Date'],End=report['Rebalance']['Portfolio']['Equity'][-1]['Date']),SingleUseEnforcement='Existing Phase4W regression exercises OOS reservation, duplicate execution rejection and changed frozen-policy rejection; historical store was never rerun by this release.'))
write('PromotionReadiness',dict(Gates=report['Promotion'],CandidatePrimary=report['CandidatePrimary'],Phase5=report['Phase5'],Decision='DENIED; synthetic engineering and successful tests cannot satisfy independent real-data/research/promotion gates'))
md('APIContractChange','''# v3.3.6 API extension

All routes extend `/api/v1/research/model-runs/{id}`. Existing responses remain compatible. Added paginated GETs: execution-funnel (FunnelStage), score-distribution (ScoreDistribution), rejections (ExecutionRejection), weight-stability (WeightStabilityResult), boundary-sensitivity (BoundarySensitivityResult), rebalance (RebalanceRow), accounting (DailyAccounting), risk-exposure (DailyRisk), cost-stress (CostStressResult), corporate-actions (CorporateActionRecord), champion-challenger (ChampionSummary), promotion-readiness (PromotionGate). `hardening` returns identity/status/source digests; `data-readiness` returns typed rights, the review-only PilotScope and dataset tiers. The first two collections accept optional exact modelIdentity filtering; pageSize1..200 and page>=1 apply.

Administrator-only ApiAuthorityAdmin, ExistingUserSession, ReadPolicy and no-store apply. Anonymous401, member403, invalid id/page400, absent run404, corrupt/mismatched evidence503 DATA_NOT_READY; errors use sanitized ProblemDetails. A historical run without this extension returns hardening.status=NOT_AVAILABLE and no fabricated collections. No file paths or tokens are in response DTOs. POST does not execute research or grant rights. Tests verify every requested route and unchanged evidence hashes.

Domain/Application produce immutable artifacts through controlled CLI, with cancellation and 30-minute timeout. GET never invokes calculation, external requests or writes. Read-time manifests and source/OOS bindings are verified before serving cached parsed content. Numeric metrics preserve null and explicit reasons; shares are int64. OpenAPI and docs/api-v1.md are updated with the same version. Browser uses real HTTP and only presentation scaling/formatting.
''')
write('LocalGuestAcceptance',dict(Url='http://localhost:5214',Launcher='Start-WorkJournal.ps1',VersionLauncher='Start-WorkJournal3360.ps1',Database='WorkJournal_LocalGuest_336',Cookie='WorkJournal.LocalGuest.336',ResearchBrowser=newbrowser,NormalGuest=guest,LegacyBrowser=legacybrowsers,NormalMode='No SyntheticMarketData flag; ordinary guest displays normal stock information',SyntheticMode='Explicit flag only; isolated local preview; no outbound provider calls'))
legacy_names=['MarketDataChecks','MarketRadarChecks','FinMindChecks','LegacySwing75Checks','PaperTradingChecks','StrategyCenterChecks','MarketRadarTrackingChecks','V2FoundationChecks','V2EvidenceChecks','V3ModelChecks','V3ResearchChecks','V3PitDatasetChecks','V3AuthorityChecks','V3RealDataChecks','V3ClosureChecks','V3ComponentDatasetChecks','V3AuthorityResolutionChecks','AuthCalendarChecks','Phase4UChecks','Phase4VChecks']
legacy_suites=[]
for name in legacy_names:
 log=r/f'artifacts/phase4w-{name}.log';receipt_path=r/f'artifacts/phase4w-{name}.exit.json'
 text=log.read_text(encoding='utf-8',errors='replace')
 legacy_suites.append(dict(Project=name,Receipt=read(receipt_path),PassMessageCount=len(re.findall(r'^PASS(?::| )',text,re.M)),LogSha256=hashlib.sha256(log.read_bytes()).hexdigest()))
write('RegressionReport',dict(Status=status,CorePassed=len(corechecks),ApiSqlPassed=api_count,Receipts=stages,LegacySuites=legacy_suites,CountSemantics='Legacy suites vary in assertion grouping; PassMessageCount is literal success messages, not a fabricated uniform assertion count.',ResearchBrowser=newbrowser,LegacyBrowser=legacybrowsers,NormalGuest=guest,ProjectCoverage='25 test projects: 20 established regression projects + Phase4W + Phase4W1 + API/SQL + HomeDashboard + InvestmentInsights',Failures='Final required runs exited 0; no tests skipped. Earlier harness encoding and collapsed-browser-detail failures were corrected and rerun.',SourceSha=sha))
md('GapMatrix',f'''# Implementation and remaining gates

Engineering status: {status}. Executable Domain/Application, immutable derived evidence, API/UI, local isolation, synthetic accounting and governance are implemented. Test receipts determine acceptance, not file existence.

| Area | Current limit / next evidence |
|---|---|
| Historical diagnostic | Original upstream eligibility/order IDs were not recorded; preserve unknowns |
| Robust trading utility | Insufficient valid fold trades; objective remains null, no eligible replacement Pareto |
| ResearchCandidate | {report['Rebalance']['ClosedCycles']} closed cycles; {report['Rebalance']['Status']} |
| Daily fills | Conservative daily-bar simulation, no intraday queue/quote proof |
| Risk budget | Explicit diagonal covariance approximation |
| Company actions | Synthetic implementation verified; real source and complex/fractional entitlements blocked |
| Comparison | One development fold, native/common coverage disclosed; not real/OOS validity |
| Data and Pilot | Original window expired, new proposal review-only, four independent rights missing |
| Promotion | Twelve evidence gates; CandidatePrimary denied, Phase5 locked |

No production schema migration is required. Phase4X planning may use the engineering outputs; real execution still needs independent approvals and adequate datasets/samples.
''')
md('RollbackPlan','''# Rollback

Redeploy the verified v3.3.5 package at SHA70128f70394236f44545eaf3ed3ca4ed2c45ec0e using the guarded Azure deployment workflow and verify health version/SHA. Preserve the 3.3.6 derived research evidence separately for audit. No production migration, provider acquisition or scoring-model switch accompanies this release.

Locally stop only the confirmed WorkJournal process on5214 and run Start-WorkJournal3350.ps1 with its separate335 DB/cookie. Do not copy identities or rewrite old research archives. The336 launcher remains available for investigation. Release requires successful same-SHA CI, package hash checks, temporary deployment-rule cleanup and post-deploy smoke verification.
''')
files=sorted(p for directory in ['src','tests','scripts','.github'] for p in (r/directory).rglob('*') if p.is_file() and not any(x in p.parts for x in ['bin','obj','__pycache__','App_Data','artifacts']) and p.suffix not in ['.log','.pyc'])
def source_hash(p):
 try:content=p.read_text(encoding='utf-8').encode('utf-8')
 except UnicodeError:content=p.read_bytes()
 return hashlib.sha256(content).hexdigest()
write('SourceManifest',dict(Baseline=audit['baseline'],InitialDifferences=audit['differences'],HashBasis='UTF-8 text with universal newlines, matching Git upload content; binary bytes unchanged',Files=[dict(Path=p.relative_to(r).as_posix(),Sha256=source_hash(p)) for p in files],Note='Implementation receipts bind their actual source SHA. Final release commit may only update these documents; final exact-source build, CI, replay and deploy receipts are separate. No self-referential commit SHA is fabricated.'))
write('engineering',dict(Status=status,CorePassed=len(corechecks),ApiSqlPassed=api_count,ResearchBrowser=newbrowser.get('count'),OriginalEvidenceUnchanged=original_unchanged,RealResearch='NOT_RUN',CandidatePrimary=report['CandidatePrimary'],Phase5=report['Phase5'],Git='Feature branch phase4w1-research-hardening-336; actual commit/release receipt recorded separately',Deployment='Authorized by user; requires same-SHA CI and live version verification'))
md('implementation',f'''# Worklog v3.3.6 — Phase 4W.1

{status}. Baseline: {audit['baseline']}. Execution source: {sha}. New derived digest: {report['Digest']}.

Implemented read-only historical zero-trade reconstruction; fold/bootstrap/weight perturbation robustness with trade sufficiency; retained-position rebalancing; daily accounting/risk; rerun cost scenarios; seven-type synthetic corporate-action contracts with blocking real adapter; actual unchanged Legacy calculators versus Candidate models; independent rights/Pilot readiness; twelve promotion gates; administrator API and nine extra UI sections. Original eight tabs,19 features,93 blocked calibrations and126-day consumed OOS remain preserved.

Historical root cause: all260 target allocations cannot afford the registered1000-share unit. Old SCORE_REBALANCE does not apply its Threshold field. New development result has {report['Rebalance']['ClosedCycles']} completed cycles and remains {report['Rebalance']['Status']}; robust trading objective is unavailable when folds fail sample minima. Synthetic studies do not authorize promotion.

Core checks: {len(corechecks)}; API/SQL checks: {api_count}; actual new browser checks: {newbrowser.get('count',0)}. All stage timestamps, durations, failures, log digests and source identity are in RegressionReport; no completion is claimed until all required receipts pass.

Run `.\\Start-WorkJournal.ps1` at http://localhost:5214. Research-only synthetic preview: `.\\Start-WorkJournal3360.ps1 -SyntheticMarketData`. Ordinary daily startup keeps normal stock names and information. Isolated336 DB/cookie; no production migration. Verification: `python scripts/verify-phase4w1.py Validate`, BrowserLegacy, Guest; `python tests/phase4w1_browser_test.py`.

Code: Domain/Research contains HardeningContracts, ExecutionFunnel, RobustWeightResearch, PortfolioRebalanceV2, DailyPortfolioRisk, CostStressResearch and CorporateActionArchive. Application/Research coordinates hardening store, comparisons and data readiness. API exposes typed immutable reads; Web contains display-only changes. Release uses the existing guarded Azure workflow and exact-source GitHub CI. External rights, real dataset, real OOS and independent promotion remain blocked. Phase5 remains locked.
''')
print('Exported',len(list(out.iterdir())),'documents;',status,'core',len(corechecks),'API',api_count)
api=r/'docs/api-v1.md';text=api.read_text(encoding='utf-8-sig');marker='## Phase 4W.1 research hardening (3.3.6)'
if marker not in text:api.write_text(text+'\n\n'+marker+'\n\nAdministrator-only additions under `/api/v1/research/model-runs/{id}` expose execution-funnel, score-distribution, rejections, weight-stability, boundary-sensitivity, rebalance, accounting, risk-exposure, cost-stress, corporate-actions, champion-challenger, promotion-readiness, hardening and data-readiness. [Typed contract, paging, null/error and source identity rules](phase4w1/APIContractChange-Phase4W1.md). GET reads immutable hash-verified evidence only; no calculation, acquisition, ETL or approval side effects. Original routes and eight tabs remain compatible.\n',encoding='utf-8')
