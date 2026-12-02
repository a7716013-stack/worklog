using System.Collections.Immutable;
using WorkJournal.Domain.Scoring;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Models;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Models.V2;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.Research;

namespace WorkJournal.Application.Scoring;

public sealed record ScoringCoverage(int? ExpectedPriceRows, int ObservedPriceRows, int EligiblePriceRows,
    decimal? DataCoverage, decimal? PitEligibility, decimal? FeatureCompleteness, int AvailableWeight,
    int? ExpectedInputRows, int ObservedInputRows, int EligibleInputRows, decimal? PriceCoverage);
public sealed record ExecutedScore(Guid InstrumentId, CandidateIdentity Identity, string DataMode,
    VersionedScore Score, ScoringCoverage Coverage, string InputDigest);
public sealed record LegacyRadarObservation(Guid InstrumentId, DateOnly TradeDate, DateTimeOffset AvailableAt,
    decimal RevenueYoY, DateOnly RevenueMonth, ImmutableArray<MarketEvent> Events);
public sealed record RankedComparison(Guid InstrumentId, ScoreComparison Scores, ScoringCoverage Coverage,
    int? LegacyRank, int? CandidateRank, int? RankDifference, string[] Exclusions);
public sealed record RankingReport(string TieBreak, int UniverseCount, int ComparableCount, decimal? ComparableCoverage,
    decimal? MissingScoreRate, decimal? Top10Overlap, decimal? Spearman, ResearchDistribution LegacyDistribution,
    ResearchDistribution CandidateDistribution, RankedComparison[] Rows);

// The constructor is deliberately internal: production inputs can only be made by the approval adapter.
// The synthetic entry point is explicit, permanently labelled and cannot enter real research.
public sealed class ScoringDataset
{
    public CandidateDataset Data { get; }
    public V3EvidenceCandidateV1ParameterSet Parameters { get; }
    public string DataMode { get; }
    public ImmutableArray<LegacyRadarObservation> RadarEvidence { get; }
    private readonly Action revalidate;
    internal ScoringDataset(CandidateDataset data, V3EvidenceCandidateV1ParameterSet parameters, string mode, Action revalidate,
        ImmutableArray<LegacyRadarObservation> radarEvidence = default)
        => (Data, Parameters, DataMode, this.revalidate, RadarEvidence) = (data, parameters, mode, revalidate, radarEvidence.IsDefault ? [] : radarEvidence);
    internal void RequireCurrent() => revalidate();
    public static ScoringDataset Synthetic(CandidateDataset data, V3EvidenceCandidateV1ParameterSet parameters, ImmutableArray<LegacyRadarObservation> radarEvidence = default)
        => new(data, parameters, "Synthetic", () => { }, radarEvidence);
}

public sealed class CandidateScoringExecutor
{
    public ExecutedScore Execute(ScoringDataset source, Guid instrument)
    {
        source.RequireCurrent();
        var d = source.Data;
        if (!d.UniverseMembers.Contains(instrument)) throw new InvalidDataException("INSTRUMENT_OUTSIDE_HISTORICAL_UNIVERSE");
        var trace = new V3CandidateCalculator().Calculate(d, instrument, source.Parameters);
        var score = new VersionedScore(trace.CandidateVersion, FormulaCatalog.Identity.FormulaDigest,
            trace.Identity.ParameterSetId.ToString(), trace.Score.TotalScore, trace.Score.AvailableWeight,
            trace.Score.Status.ToString(), trace.Score.Components.Select(c => new ScoreComponent(c.Code.ToString(), c.Weight,
                c.WeightedPoints, c.Status.ToString(), c.ReasonCode)).ToArray(),
            trace.Components.SelectMany(c => c.Features).Select(f => new ScoreFeature(f.Code, f.RawValue, f.NormalizedValue)).ToArray(),
            d.Identity.DatasetSnapshotId.ToString(), d.Identity.DataCutoff,
            trace.Score.Components.Where(c => c.WeightedPoints is null).Select(c => c.ReasonCode).Distinct().ToArray(),
            source.DataMode == "Synthetic" ? "SYNTHETIC_FIXTURE_NOT_REAL_VALIDATION" : "REAL_APPROVED_RESEARCH_NOT_VALIDATED");
        var sessions = d.Sessions.Where(s => s <= d.Identity.TradeDate).Distinct().ToHashSet();
        var bars = d.Series.Where(s => s.InstrumentId == instrument).SelectMany(s => s.Bars).Where(b => sessions.Contains(b.Date)).ToArray();
        int? expected = sessions.Count == 0 || d.UniverseAvailableAt is null || d.UniverseAvailableAt > d.Identity.DataCutoff ? null : sessions.Count;
        var observed = bars.Select(b => b.Date).Distinct().Count();
        var universeKnown=d.UniverseAvailableAt is {} universeAt && universeAt<=d.Identity.DataCutoff;
        var benchmarkKnown=d.BenchmarkMappingAvailableAt is {} benchmarkAt && benchmarkAt<=d.Identity.DataCutoff;
        var eligible = bars.GroupBy(b => b.Date).Count(g => universeKnown && g.Count() == 1 && g.Single().Status == EvidenceStatus.Available &&
            g.Single().AvailableAt is {} at && at <= d.Identity.DataCutoff && g.Single().Close > 0);
        var flows=d.Series.Where(s=>s.InstrumentId==instrument).SelectMany(s=>s.Flows).Where(f=>sessions.Contains(f.Date)).ToArray();
        var benchmark=d.Benchmark.Where(b=>sessions.Contains(b.Date)).ToArray();
        var observedInput=observed+flows.Select(f=>f.Date).Distinct().Count()+benchmark.Select(b=>b.Date).Distinct().Count();
        var eligibleInput=eligible+flows.GroupBy(f=>f.Date).Count(g=>universeKnown&&g.Count()==1&&g.Single().Status==EvidenceStatus.Available&&g.Single().AvailableAt is {} at&&at<=d.Identity.DataCutoff)+
            benchmark.GroupBy(b=>b.Date).Count(g=>universeKnown&&benchmarkKnown&&g.Count()==1&&g.Single().Status==EvidenceStatus.Available&&g.Single().AvailableAt is {} at&&at<=d.Identity.DataCutoff&&g.Single().Close>0);
        return new(instrument, d.Identity, source.DataMode, score,
            new(expected, observed, eligible, Ratio(observedInput, expected*3), Ratio(eligibleInput, observedInput), score.FeatureTrace.Length / 19m, score.AvailableWeight,
                expected*3,observedInput,eligibleInput,Ratio(observed,expected)), trace.InputDigest);
    }
    private static decimal? Ratio(int numerator, int? denominator) => denominator is > 0 ? (decimal)numerator / denominator : null;

    // Both engines consume exactly the same PIT-visible series, calendar, permanent identity and universe.
    // Legacy rules/thresholds are unchanged. No outcomes can enter this method.
    public RankedComparison Compare(ScoringDataset source, Guid instrument, string mode, bool researchRole, bool enabled, string legacyModel="Swing")
    {
        if (mode == "CandidatePrimary") throw new InvalidOperationException("CANDIDATE_NOT_PROMOTED");
        if (mode is not ("Legacy" or "Shadow" or "Preview")) throw new ArgumentException("UNKNOWN_MODEL_MODE");
        if (mode != "Legacy" && !researchRole) throw new UnauthorizedAccessException("RESEARCH_ROLE_REQUIRED");
        if (mode != "Legacy" && !enabled) throw new InvalidOperationException("RESEARCH_FEATURE_DISABLED");
        if (legacyModel is not ("Swing" or "Radar")) throw new ArgumentException("UNKNOWN_LEGACY_MODEL");
        source.RequireCurrent();
        var d = source.Data; var id = d.Identity;
        var series = d.Series.SingleOrDefault(s => s.InstrumentId == instrument);
        bool Visible(DateOnly date, DateTimeOffset? at, EvidenceStatus status) => date <= id.TradeDate && d.Sessions.Contains(date) && at is not null && at <= id.DataCutoff && status == EvidenceStatus.Available;
        var bars = series?.Bars.Where(b => Visible(b.Date, b.AvailableAt, b.Status)).OrderBy(b => b.Date)
            .Select(b => new SwingBar(b.Date, b.Close, b.High, b.Low, b.Close, b.Volume)).ToArray() ?? [];
        var flows = series?.Flows.Where(f => Visible(f.Date, f.AvailableAt, f.Status)).OrderBy(f => f.Date)
            .Select(f => new SwingFlow(f.Date, f.Foreign, f.Trust, f.Dealer)).ToArray() ?? [];
        var legacy = new UnifiedStockScoringService().Swing(new(new(instrument.ToString(), "Historical universe member", "Research", false), bars, flows, "PIT research comparison")).Scoring!.Legacy
            with { DatasetSnapshotId = id.DatasetSnapshotId.ToString(), DataCutoff = id.DataCutoff };
        if (legacyModel=="Radar") {
            var current=bars.SingleOrDefault(b=>b.Date==id.TradeDate);
            var prior=bars.LastOrDefault(b=>b.Date<id.TradeDate);
            var supplement=source.RadarEvidence.SingleOrDefault(r=>r.InstrumentId==instrument&&r.TradeDate==id.TradeDate&&r.AvailableAt<=id.DataCutoff&&r.RevenueMonth<=id.TradeDate);
            if(current?.Close is {} close && current.Volume is {} volume) {
                var quote=new MarketQuote(new(instrument.ToString(),"Historical universe member","Research",false),id.TradeDate,close,close-prior?.Close,volume);
                var events=supplement?.Events.Where(e=>e.PublishedAt<=id.DataCutoff).ToArray()??[];
                var radar=WorkJournal.Web.Services.MarketRadarScoreCalculator.Calculate(quote,new(bars,flows,supplement?.RevenueYoY,supplement?.RevenueMonth),events);
                legacy=UnifiedStockScoringService.RadarScore(radar,id.DataCutoff) with { DatasetSnapshotId=id.DatasetSnapshotId.ToString() };
            } else legacy=UnifiedStockScoringService.Blocked("PIT_CURRENT_PRICE_REQUIRED") with { ModelVersion=UnifiedStockScoringService.RadarVersion, FormulaDigest=UnifiedStockScoringService.RadarDigest, DatasetSnapshotId=id.DatasetSnapshotId.ToString(), DataCutoff=id.DataCutoff };
        }
        var execution = Execute(source, instrument);
        var candidate = mode == "Legacy" ? UnifiedStockScoringService.Blocked("CANDIDATE_NOT_REQUESTED") : execution.Score;
        var reasons = candidate.BlockingReasons.Concat(legacy.BlockingReasons).Distinct().ToArray();
        var comparison = new ScoreComparison(mode, legacy, candidate, candidate.TotalScore - legacy.TotalScore, "NOT_RUN", "NOT_RUN", "NOT_PROMOTED") {
            Comparison = new(instrument.ToString(), id.TradeDate, id.DataCutoff, legacy.ModelVersion, candidate.ModelVersion,
                candidate.FormulaDigest, candidate.ParameterSetId, legacy.TotalScore, candidate.TotalScore, candidate.TotalScore - legacy.TotalScore,
                null, null, null, candidate.AvailableWeight, candidate.DatasetSnapshotId, candidate.ResearchStatus,
                candidate.TotalScore.HasValue && legacy.TotalScore.HasValue ? "COMPARABLE" : "INCOMPLETE", id.UniverseSnapshotId.ToString(), reasons)
        };
        return new(instrument, comparison, execution.Coverage, null, null, null, reasons);
    }

    public RankingReport Rank(ScoringDataset source, string mode, bool researchRole, bool enabled, string legacyModel="Swing")
        => Rank(source.Data.UniverseMembers.Select(id => Compare(source, id, mode, researchRole, enabled, legacyModel)).ToArray());

    public static RankingReport Rank(RankedComparison[] rows)
    {
        if (rows.Select(r => r.InstrumentId).Distinct().Count() != rows.Length) throw new InvalidDataException("DUPLICATE_INSTRUMENT");
        var scopes = rows.Select(r => r.Scores.Comparison).ToArray();
        if (scopes.Any(s => s is null || s.TradeDate is null || s.DataCutoff is null || s.UniverseSnapshotId is null || s.DatasetSnapshotId is null) ||
            scopes.Select(s => new { s!.TradeDate, s.DataCutoff, s.UniverseSnapshotId, s.DatasetSnapshotId, s.FormulaDigest, s.ParameterSetId, s.LegacyModelVersion, s.CandidateModelVersion }).Distinct().Count() > 1)
            throw new InvalidDataException("COMPARISON_SCOPE_MISMATCH");
        var comparable = rows.Where(r => r.Scores.Legacy.TotalScore.HasValue && r.Scores.Candidate.TotalScore.HasValue && r.Exclusions.Length == 0).ToArray();
        var legacy = comparable.OrderByDescending(r => r.Scores.Legacy.TotalScore).ThenBy(r => r.InstrumentId.ToString("N"), StringComparer.Ordinal).Select((r, i) => (r.InstrumentId, Rank: i + 1)).ToDictionary(x => x.InstrumentId, x => x.Rank);
        var candidate = comparable.OrderByDescending(r => r.Scores.Candidate.TotalScore).ThenBy(r => r.InstrumentId.ToString("N"), StringComparer.Ordinal).Select((r, i) => (r.InstrumentId, Rank: i + 1)).ToDictionary(x => x.InstrumentId, x => x.Rank);
        var ranked = rows.OrderBy(r => r.InstrumentId.ToString("N"), StringComparer.Ordinal).Select(r => {
            int? l = legacy.TryGetValue(r.InstrumentId, out var lr) ? lr : null;
            int? c = candidate.TryGetValue(r.InstrumentId, out var cr) ? cr : null;
            return r with { LegacyRank = l, CandidateRank = c, RankDifference = c - l,
                Exclusions = l is null && r.Exclusions.Length == 0 ? ["SCORE_UNAVAILABLE"] : r.Exclusions,
                Scores = r.Scores with { Comparison = r.Scores.Comparison! with { LegacyRank = l, CandidateRank = c, RankDifference = c - l } } };
        }).ToArray();
        return new("ScoreDescending/PermanentInstrumentIdOrdinal-v1", rows.Length, comparable.Length, Ratio(comparable.Length, rows.Length),
            Ratio(rows.Length - comparable.Length, rows.Length), Ratio(legacy.Where(x => x.Value <= 10).Count(x => candidate[x.Key] <= 10), Math.Min(10, comparable.Length)),
            comparable.Length < 2 ? null : ResearchMath.RankIc(comparable.Select(r => r.Scores.Legacy.TotalScore!.Value).ToArray(), comparable.Select(r => r.Scores.Candidate.TotalScore!.Value).ToArray()),
            ResearchMath.Distribution(rows.Select(r => r.Scores.Legacy.TotalScore)), ResearchMath.Distribution(rows.Select(r => r.Scores.Candidate.TotalScore)), ranked);
    }
}
