using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Scoring;

public sealed record FeatureDataRequirement(string Feature, string Component, string RequiredDataset, string[] RequiredFields,
    string RequiredLookback, string HistoricalInstrumentIdentity, string TradingCalendar, string Benchmark, string HistoricalUniverse,
    string SourcePermission, string PriceBasis, string Revision, string Availability, string PitStatus, string? ApprovedDatasetReference,
    string DatasetStatus, decimal? Coverage, string[] BlockingReasons);
public sealed record ComponentResearchProgress(string Component, int Weight, string FormulaStatus, string DatasetStatus,
    string CoverageStatus, decimal? Coverage, int AvailableWeight, string ParameterStatus, string BaselineStatus, string OosStatus,
    string PromotionStatus, string ResearchStatus, string[] BlockingReasons);
public sealed record ModelAcceptanceCheck(string Code, string Status, string Authority, string[] BlockingReasons);
public sealed record CandidateWindowReview(string Status, string WindowStatus, string PreviousScopeId, PilotScope CandidateScope,
    bool ReplacesExpiredProposal, string[] BlockingReasons);
public sealed record ModelAcceptanceReport(string SchemaVersion, string Version, string SpecificationVersion, string SourceCodeSha,
    string ParentDigest, string[] InputVersions, DateTimeOffset GeneratedAt, string EvidenceClass, string FormulaDigest,
    FeatureDataRequirement[] Coverage, ComponentResearchProgress[] Research, ModelAcceptanceCheck[] Acceptance,
    CandidateWindowReview Activation, RightsEvidenceNote[] Rights, SamplePolicy SamplePolicy, ReadinessCheck[] ProductionEtlGates,
    string CandidatePrimary, string DefaultMode, string Baseline, string Oos, string Promotion, string Phase5, string Digest);

// A read projection of the existing blocked publication. Not an approval store or a second governance engine.
public static class ModelAcceptanceProjection
{
    public const string ExpectedFormula = "81C788B359568B2B058EC92EDFE2F30A3593D7C2A23B3BE8C126BA026D06CBFB";
    private static readonly string[] Gaps = ["NO_APPROVED_COMPONENT_DATASET", "HISTORICAL_IDENTITY_CALENDAR_UNIVERSE_UNPROVEN",
        "SOURCE_RIGHTS_PUBLICATION_REVISION_PRICE_BASIS_UNPROVEN", "PARAMETERS_REQUIRE_TRAIN_ONLY_SELECTION"];
    public static FeatureDataRequirement[] Requirements() => CandidateFeatureCatalog.Create(Guid.Empty).Select(f => new FeatureDataRequirement(
        f.Code, f.Domain.ToString(), f.Domain switch { EvidenceCode.Institutional => "Price+Institutional+HistoricalUniverse",
            EvidenceCode.RelativeStrength => "Price+Benchmark+HistoricalUniverse", _ => "Price+HistoricalUniverse" },
        Fields(f), f.LookbackDefinition, "REQUIRED_UNPROVEN: versioned instrument/exchange/listing intervals", "REQUIRED_UNPROVEN: historical sessions",
        f.Domain == EvidenceCode.RelativeStrength ? "REQUIRED_UNPROVEN: historical benchmark membership and return basis" : "REQUIRED_FOR_RESEARCH_OUTCOME; not a direct feature input",
        "REQUIRED_UNPROVEN: contemporaneous eligible universe; no survivor-only sample", "ACQUIRE/STORE/RESEARCH/REDISTRIBUTE independently unapproved",
        "REQUIRED_UNPROVEN: one versioned adjustment and unit policy", "REQUIRED_UNPROVEN: immutable revision lineage",
        "UNKNOWN: publication and availability proof missing", "BLOCKED", null, "BLOCKED_BY_DATA", null, Gaps.ToArray())).ToArray();
    private static string[] Fields(FeatureDefinition f)
    {
        var price = f.Code switch {
            "Trend.Structure" or "VolumePrice.Breakout" or "Risk.ATR" => new[]{"Close", "High", "Low"},
            "VolumePrice.RVOLLog" => new[]{"VolumeShares"},
            "VolumePrice.PVC" or "Risk.Liquidity" => new[]{"Close", "VolumeShares"},
            _ => new[]{"Close"}
        };
        if(f.Domain == EvidenceCode.Institutional) price = ["VolumeShares", "ForeignShares", "TrustShares", "DealerShares", "SelectedPersistenceGroup"];
        if(f.Domain == EvidenceCode.RelativeStrength) price = ["Close", "BenchmarkClose", "HistoricalBenchmarkMembership"];
        return price.Concat(new[]{"InstrumentId", "TradeDate", "ObservedAt", "PublishedAt", "RetrievedAt", "AvailableAt",
            "SourceVersion", "RawDigest", "RevisionId", "PermissionDigest", "QualityStatus"}).ToArray();
    }
    public static CandidateWindowReview Window(PilotScope previous, string sha, DateTimeOffset now)
    {
        PilotScopeRules.Validate(previous);
        if(now.Offset != TimeSpan.Zero || sha.Length != 40 || !sha.All(Uri.IsHexDigit)) throw new InvalidDataException("INVALID_PROJECTION_IDENTITY");
        var expired = now >= previous.ExpiresAt || now >= previous.ForwardEnd;
        var candidate = Phase4ROperations.DraftScope(sha);
        if(expired) {
            var start = new DateTimeOffset(now.UtcDateTime.Date.AddDays(1), TimeSpan.Zero);
            candidate = candidate with { Id="", ForwardStart=start, ForwardEnd=start.AddDays(7), ExpiresAt=start.AddDays(7), RightsDigests=[] };
            candidate = candidate with { Id=PilotScopeRules.Id(candidate) };
        }
        PilotScopeRules.Validate(candidate);
        return new("REVIEW_ONLY_NOT_APPROVED", expired ? "EXPIRED_NEW_CANDIDATE_REQUIRES_REVIEW" : now < previous.ForwardStart ? "NOT_STARTED" : "WITHIN_CANDIDATE_WINDOW_NOT_AUTHORIZED",
            previous.Id, candidate, expired, ["NO_RIGHTS_SCOPE_ENVIRONMENT_OR_RUN_CONSENT", "NO_REAL_DOWNLOAD_AUTHORIZED", "CANDIDATE_WINDOW_IS_NOT_APPROVAL"]);
    }
    public static ModelAcceptanceReport Create(Phase4RReport parent, string sha, DateTimeOffset now)
    {
        // The API validates the complete existing parent chain first. Refuse to project unknown/new authority as the known empty state.
        if(parent.Digest != ResearchMath.Digest(parent with { Digest="" }) || parent.Pit.ApprovedDatasetCount != 0 ||
            parent.Baseline != "NOT_RUN" || parent.Oos != "NOT_RUN" || parent.Promotion != "NOT_PROMOTED" || parent.Phase5 != "LOCKED" ||
            parent.FormulaDigest != ExpectedFormula || FormulaCatalog.Identity.FormulaDigest != ExpectedFormula || parent.SchedulerMode != "Disabled")
            throw new InvalidDataException("AUTHORITY_SNAPSHOT_REQUIRES_REVIEW");
        var research = FullEvidenceModel.Weights.Select(w => new ComponentResearchProgress(w.Key.ToString(), w.Value,
            FormulaLifecycle.FROZEN_CANDIDATE.ToString(), DatasetLifecycle.BLOCKED.ToString(), "UNKNOWN_DENOMINATOR", null, 0,
            "UNRESOLVED_NOT_CALIBRATED", parent.Baseline, parent.Oos, parent.Promotion, ResearchLifecycle.BLOCKED_BY_DATA.ToString(), Gaps.ToArray())).ToArray();
        ModelAcceptanceCheck blocked(string code, string authority, params string[] reasons) => new(code, "BLOCKED", authority, reasons);
        ModelAcceptanceCheck[] gates = [
            blocked("ProviderRights", "CapturePermission/PilotTrust", "FOUR_SCOPED_PURPOSES_UNAPPROVED"),
            blocked("DatasetEligibility", "ComponentDatasetStore/ComponentDatasetGate", "SIX_COMPONENT_APPROVALS_MISSING"),
            new("FormulaIntegrity", "VERIFIED", "FormulaCatalog/CandidateFeatureCatalog", []),
            blocked("RealBaseline", "Existing research run receipts", "NOT_RUN"),
            blocked("IndependentOos", "CandidateGovernance freeze and independent OOS", "NOT_RUN"),
            blocked("ShadowComparison", "UnifiedStockScoringService", "NO_COMPARABLE_APPROVED_DATA"),
            blocked("ProductAcceptanceRollback", "Independent deployment acceptance evidence", "LOCAL_FIXTURE_IS_NOT_PRODUCTION_ACCEPTANCE"),
            blocked("IndependentPromotionEnableApproval", "CandidateGovernance; no new promotion authority", PromotionLifecycle.NOT_ELIGIBLE.ToString())];
        var r = new ModelAcceptanceReport("Phase4T-v1", "3.2.2", "3.3.2", sha, parent.Digest,
            ["Phase4R-v1", "V3EvidenceCandidate-v1", "CandidateFeatureCatalog", "TrendSample-v1", "Phase4T-Protocol-v1"], now,
            "Published evidence projection; not live data or real research", ExpectedFormula, Requirements(), research, gates,
            Window(parent.Proposal.Scope, sha, now), parent.Rights.Purposes, parent.SamplePolicy, parent.Production,
            "DENIED_NOT_PROMOTED", "Legacy", parent.Baseline, parent.Oos, parent.Promotion, parent.Phase5, "");
        return r with { Digest=ResearchMath.Digest(r) };
    }
}
