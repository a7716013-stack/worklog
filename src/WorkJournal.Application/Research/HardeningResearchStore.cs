using System.Security.Cryptography;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;
public interface ICorporateActionSource { CorporateActionArchive Read(); }
public sealed class BlockedRealCorporateActionSource : ICorporateActionSource
{
    public CorporateActionArchive Read()=>throw new InvalidOperationException("BLOCKED_INDEPENDENT_CORPORATE_ACTION_ACQUIRE_STORE_RESEARCH_APPROVAL_REQUIRED");
}
public sealed record PromotionGate(string Name,string Status,string Reason,string EvidenceDigest);
public sealed record HardeningReport(Guid RunId,string Version,string CodeCommitSha,string EvidenceClass,string SourceReportDigest,string OriginalOosDigest,
    HardeningProtocol Protocol,ExecutionFunnelReport HistoricalFunnel,RobustWeightReport Robust,HardenedPortfolio Rebalance,CostStressResult[] CostStress,
    ChampionComparison[] Comparison,ExecutionFunnelReport[] DevelopmentFunnels,CorporateActionArchive CorporateActions,PromotionGate[] Promotion,string CandidatePrimary,string Phase5,string Digest)
{
    public HardeningDataReadiness? DataReadiness {get;init;}
}
public sealed class HardeningResearchStore(string root)
{
    private static readonly Dictionary<string,(string Fingerprint,HardeningReport Report)> Cache=new();
    private static string Hash(string path){using var stream=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(stream));}
    private string Folder(Guid id)=>Path.Combine(Path.GetFullPath(root),id.ToString("N"));
    public HardeningReport Execute(string sourceRoot,string oosRoot,Guid id,string sha,CancellationToken cancellationToken=default)
    {
        if(sha.Length!=40||sha.Any(c=>!Uri.IsHexDigit(c)))throw new ArgumentException("CODE_COMMIT_SHA_REQUIRED");
        var source=new ModelResearchStore(sourceRoot).Read(id);var oos=new IndependentOosService(oosRoot).Read(id)??throw new InvalidDataException("ORIGINAL_OOS_EVIDENCE_REQUIRED");
        ModelRegistry.ValidateFreeze(source.Input,oos.Freeze);
        if(source.Input.EvidenceClass!="Synthetic"||oos.Result.EvidenceClass!="Synthetic")throw new InvalidOperationException("SYNTHETIC_ONLY_REAL_EXECUTION_NOT_AUTHORIZED");
        var target=Folder(id);if(Directory.Exists(target))throw new IOException("IMMUTABLE_HARDENING_RUN_EXISTS");
        Directory.CreateDirectory(Path.GetFullPath(root));var pending=Path.Combine(Path.GetFullPath(root),".pending-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(pending);
        var registered=DateTimeOffset.UtcNow;
        HistoricalDatasetStore.WriteNew(Path.Combine(pending,"registration.json"),new{Version="Phase4W1-v1",RegisteredAt=registered,CodeCommitSha=sha,
            Source=source.Report.OutputDigest,Oos=oos.Result.Digest,Interpretation="Retrospective synthetic engineering; no new holdout or promotion. All policy defaults fixed before this execution.",
            Samples=new TradeSamplePolicy(),Rebalance=new RebalancePolicy(),Risk=new RiskPolicy(),Robust=new RobustPolicy(),CostMultipliers=new[]{.5m,1m,1.5m,2m,3m}});
        var protocol=new HardeningProtocol("Phase4W1-v1",registered,DateTimeOffset.UtcNow,new(),new(),new(),new(),[.5m,1m,1.5m,2m,3m]);protocol.Validate();
        var oldSessions=oos.Result.Portfolio.Equity.Select(e=>e.Date).ToArray();
        var funnel=ExecutionFunnel.DiagnoseV1(source.Input,oos.Freeze,oos.Result.Portfolio,oldSessions);
        var robust=RobustWeightResearch.Run(source.Input,source.Report,protocol,cancellationToken);
        // Last development fold chosen by date before execution, not by performance; original OOS is read only above.
        var fold=source.Report.Folds.OrderBy(f=>f.Fold.Validation.End).Last();
        if(fold.Fold.Validation.End>=source.Report.Partitions.IndependentOos!.Start)throw new InvalidDataException("DEVELOPMENT_OOS_OVERLAP");
        var sessions=source.Input.Sessions.Where(d=>d>=fold.Fold.Validation.Start&&d<=fold.Fold.Validation.End).ToArray();
        var sectors=source.Input.Bars.Select(b=>b.Instrument).Distinct().Order(StringComparer.Ordinal).Select((s,i)=>new InstrumentSector(s,"SyntheticSector"+(i%4),source.Input.Sessions[0],source.Input.Sessions[^1],DateTimeOffset.UnixEpoch)).ToArray();
        var actions=CorporateActionValidation.Create("Synthetic",[]);
        var signals=HardeningComparison.Signals(source.Input,fold,cancellationToken);
        var comparison=HardeningComparison.Run(source.Input,fold,protocol,actions,sectors,signals,cancellationToken);
        var rebalance=comparison.Single(c=>c.Model=="ResearchCandidate"&&c.Mode=="EndToEnd").Execution;
        var stress=CostStressResearch.Run(source.Input.Strategy with{Version="Comparison-v2/EndToEnd"},source.Input.Costs,sessions,source.Input.Bars,
            signals["ResearchCandidate"],protocol,actions,sectors,source.Input.Benchmark,cancellationToken);
        var gates=new[]{
            new PromotionGate("FormulaIntegrity","REVIEW_REQUIRED","Unchanged Candidate-v1 formula identity; same-SHA regression receipt required",source.Input.FormulaDigest),
            new PromotionGate("ProviderRights","BLOCKED","No independent current ACQUIRE/STORE/RESEARCH/REDISTRIBUTE approvals for this research scope",source.Input.SourceDigest),
            new PromotionGate("HistoricalPITDataset","BLOCKED","Synthetic fixture is not real historical constituent and publication evidence",source.Input.DatasetSnapshotId),
            new PromotionGate("FullComponentCoverage","NOT_RUN","Real component dataset remains unapproved; original blocked calibrations retained",source.Report.OutputDigest),
            new PromotionGate("RealBaseline","NOT_RUN","Synthetic Legacy comparison does not establish a real baseline",source.Report.OutputDigest),
            new PromotionGate("WeightAndParameterStability","REVIEW_REQUIRED","Post-hoc development diagnostics do not establish generalization",robust.Digest),
            new PromotionGate("ValidTradeSamples",rebalance.Status=="COMPLETED_VALID"?"SYNTHETIC_ONLY":"BLOCKED",rebalance.Status,rebalance.Digest),
            new PromotionGate("PortfolioAccountingAndCorporateActions","BLOCKED","Synthetic accounting only; independent real archive unavailable",actions.Digest),
            new PromotionGate("ChampionChallenger","SYNTHETIC_ONLY","Actual unchanged legacy calculators; one preregistered development fold, not real OOS",ResearchMath.Digest(comparison)),
            new PromotionGate("IndependentOOS","NOT_RUN","Real OOS not authorized; historical 126-day synthetic result not rerun",oos.Result.Digest),
            new PromotionGate("ShadowAndProductAcceptance","NOT_RUN","No real shadow execution or product acceptance evidence",source.Report.OutputDigest),
            new PromotionGate("IndependentPromotionApprovalAndRollback","BLOCKED","No independent promotion approval; Legacy remains active",source.Report.OutputDigest)};
        var funnels=comparison.Select(c=>ExecutionFunnel.DiagnoseV2(c.Model+"/"+c.Mode,source.Input.DatasetSnapshotId,signals[c.Model],c.Execution,
            c.Mode=="EndToEnd"&&c.Model.StartsWith("LegacySwing",StringComparison.Ordinal)?75:70,c.Mode=="EndToEnd"&&c.Model.StartsWith("LegacySwingStrategy",StringComparison.Ordinal))).ToArray();
        var result=new HardeningReport(id,"3.3.6",sha,"Synthetic",source.Report.OutputDigest,oos.Result.Digest,protocol,funnel,robust,rebalance,stress,comparison,funnels,actions,gates,"DENIED_NOT_PROMOTED","LOCKED","");
        result=result with{DataReadiness=HardeningDataReadiness.Create(sha,protocol.StartedAt)};
        result=result with{Digest=ResearchMath.Digest(result)};
        if(new ModelResearchStore(sourceRoot).Read(id).Report.OutputDigest!=source.Report.OutputDigest||new IndependentOosService(oosRoot).Read(id)!.Value.Result.Digest!=oos.Result.Digest)
            throw new InvalidDataException("ORIGINAL_EVIDENCE_CHANGED");
        HistoricalDatasetStore.WriteNew(Path.Combine(pending,"report.json"),result);
        HistoricalDatasetStore.WriteNew(Path.Combine(pending,"manifest.json"),new[]{"registration.json","report.json"}.ToDictionary(f=>f,f=>Hash(Path.Combine(pending,f))));
        Directory.Move(pending,target);return result;
    }
    public HardeningReport Read(Guid id)
    {
        var folder=Folder(id);var manifest=HistoricalDatasetStore.Read<Dictionary<string,string>>(Path.Combine(folder,"manifest.json"));
        if(manifest.Count!=2||new[]{"registration.json","report.json"}.Any(f=>!manifest.TryGetValue(f,out var hash)||hash!=Hash(Path.Combine(folder,f))))throw new InvalidDataException("HARDENING_MANIFEST_MISMATCH");
        var fingerprint=manifest["registration.json"]+manifest["report.json"];
        lock(Cache)if(Cache.TryGetValue(folder,out var saved)&&saved.Fingerprint==fingerprint)return saved.Report;
        var report=HistoricalDatasetStore.Read<HardeningReport>(Path.Combine(folder,"report.json"));
        if(report.RunId!=id||report.EvidenceClass!="Synthetic"||report.Digest!=ResearchMath.Digest(report with{Digest=""}))throw new InvalidDataException("HARDENING_IDENTITY_MISMATCH");
        report.Protocol.Validate();lock(Cache){if(Cache.Count>=4)Cache.Clear();Cache[folder]=(fingerprint,report);}return report;
    }
    public bool Exists(Guid id)=>Directory.Exists(Folder(id));
    public string Replay(string sourceRoot,string oosRoot,Guid id,CancellationToken cancellationToken=default)
    {
        var saved=Read(id);var source=new ModelResearchStore(sourceRoot).Read(id);var oos=new IndependentOosService(oosRoot).Read(id)??throw new InvalidDataException("MISSING_ORIGINAL_OOS");
        if(saved.SourceReportDigest!=source.Report.OutputDigest||saved.OriginalOosDigest!=oos.Result.Digest)throw new InvalidDataException("REPLAY_SOURCE_MISMATCH");
        ModelRegistry.ValidateFreeze(source.Input,oos.Freeze);
        var historical=ExecutionFunnel.DiagnoseV1(source.Input,oos.Freeze,oos.Result.Portfolio,oos.Result.Portfolio.Equity.Select(e=>e.Date).ToArray());
        var robust=RobustWeightResearch.Run(source.Input,source.Report,saved.Protocol,cancellationToken);
        var fold=source.Report.Folds.OrderBy(f=>f.Fold.Validation.End).Last();
        var sessions=source.Input.Sessions.Where(d=>d>=fold.Fold.Validation.Start&&d<=fold.Fold.Validation.End).ToArray();
        var sectors=source.Input.Bars.Select(b=>b.Instrument).Distinct().Order(StringComparer.Ordinal).Select((s,i)=>new InstrumentSector(s,"SyntheticSector"+(i%4),source.Input.Sessions[0],source.Input.Sessions[^1],DateTimeOffset.UnixEpoch)).ToArray();
        var signals=HardeningComparison.Signals(source.Input,fold,cancellationToken);
        var comparison=HardeningComparison.Run(source.Input,fold,saved.Protocol,saved.CorporateActions,sectors,signals,cancellationToken);
        var stress=CostStressResearch.Run(source.Input.Strategy with{Version="Comparison-v2/EndToEnd"},source.Input.Costs,sessions,source.Input.Bars,
            signals["ResearchCandidate"],saved.Protocol,saved.CorporateActions,sectors,source.Input.Benchmark,cancellationToken);
        var funnels=comparison.Select(c=>ExecutionFunnel.DiagnoseV2(c.Model+"/"+c.Mode,source.Input.DatasetSnapshotId,signals[c.Model],c.Execution,
            c.Mode=="EndToEnd"&&c.Model.StartsWith("LegacySwing",StringComparison.Ordinal)?75:70,c.Mode=="EndToEnd"&&c.Model.StartsWith("LegacySwingStrategy",StringComparison.Ordinal))).ToArray();
        if(historical.Digest!=saved.HistoricalFunnel.Digest||robust.Digest!=saved.Robust.Digest||ResearchMath.Digest(comparison)!=ResearchMath.Digest(saved.Comparison)||
            ResearchMath.Digest(stress)!=ResearchMath.Digest(saved.CostStress)||ResearchMath.Digest(funnels)!=ResearchMath.Digest(saved.DevelopmentFunnels))throw new InvalidDataException("HARDENING_REPLAY_MISMATCH");
        return saved.Digest;
    }
}
