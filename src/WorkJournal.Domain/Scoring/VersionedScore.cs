namespace WorkJournal.Domain.Scoring;
public sealed record ScoreComponent(string Code, int Weight, decimal? Points, string Status, string Reason);
public sealed record ScoreFeature(string Code, decimal RawValue, decimal NormalizedValue);
public sealed record VersionedScore(string ModelVersion, string FormulaDigest, string? ParameterSetId,
    decimal? TotalScore, int AvailableWeight, string ScoreStatus, ScoreComponent[] ComponentScores,
    ScoreFeature[] FeatureTrace, string? DatasetSnapshotId, DateTimeOffset? DataCutoff,
    string[] BlockingReasons, string ResearchStatus);
public sealed record ScoreComparison(string Mode, VersionedScore Legacy, VersionedScore Candidate,

    decimal? Difference, string BaselineStatus, string OosStatus, string PromotionStatus)
{
    // Additive optional metadata; absent old snapshots are never backfilled.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ShadowComparisonRow? Comparison { get; init; }
}
public sealed record ShadowComparisonRow(string? StockId, DateOnly? TradeDate, DateTimeOffset? DataCutoff,
    string LegacyModelVersion, string CandidateModelVersion, string FormulaDigest, string? ParameterSetId,
    decimal? LegacyScore, decimal? CandidateScore, decimal? ScoreDifference, int? LegacyRank, int? CandidateRank,
    int? RankDifference, int AvailableWeight, string? DatasetSnapshotId, string ResearchStatus, string Status,
    string? UniverseSnapshotId, string[] BlockingReasons);
// Compatibility envelope only: no schema migration, signal generation or execution policy change.
public sealed record DecisionModelMetadata(string ModelVersion, string FormulaDigest, string? ParameterSetId,
    string DecisionPolicyVersion, string? DatasetSnapshotId, DateTimeOffset? DataCutoff);

