using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using WorkJournal.Application.Research;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Models.HistoricalResearch;
using WorkJournal.Web.Models.Research;
using WorkJournal.Web.Models.V2;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;

namespace WorkJournal.Application.Scoring;

public sealed record ScoringResearchFixture(HistoricalBuildRequest Input, HistoricalBuildResult Build, ResearchRequest Research);

// Explicit synthetic engineering fixture, never a real parameter calibration or source approval.
public static class Phase4USyntheticFixture
{
    public static Guid Id(int n) => Guid.Parse($"33300000-0000-0000-0000-{n:000000000000}");
    public static DateTimeOffset At(DateOnly date) => new(date.ToDateTime(new TimeOnly(18, 0)), TimeSpan.Zero);
    public static ImmutableArray<LegacyRadarObservation> Radar(CandidateDataset data) => data.UniverseMembers.Select((id,i)=>
        new LegacyRadarObservation(id,data.Identity.TradeDate,data.Identity.DataCutoff.AddMinutes(-1),i*3-10,data.Identity.TradeDate.AddMonths(-1),
            [new(id.ToString(),"合成營收事件","營收",data.Identity.DataCutoff.AddMinutes(-1),"fixture","fixture://event","合成測試","非真實公告")])).ToImmutableArray();
    public static ScoringResearchFixture Create()
    {
        var p = new V3EvidenceCandidateV1ParameterSet {
            SlopeHorizon=5, StructureHorizon=10, AlignmentBounds=new(-.1m,.1m), PositionBounds=new(-.1m,.1m), SlopeBounds=new(-.1m,.1m),
            RocHorizon=5, MacdBounds=new(-.01m,.01m), RocBounds=new(-.1m,.1m), VolumeHorizon=5, ReturnHorizon=5, BreakoutHorizon=5,
            RvolLogBounds=new(-1,1), PvcBounds=new(-.1m,.1m), BreakoutBounds=new(-.1m,.1m), InstitutionalHorizons=[2,3,5],
            PersistenceHorizon=5, Persistence=PersistenceGroup.Combined, RelativeStrengthHorizons=[2,3,5], VolatilityHorizon=5,
            Variance=VarianceDefinition.Population, DrawdownHorizon=5, AtrPeriod=5, Atr=AtrDefinition.SimpleMean, LiquidityHorizon=5, LiquidityPrice="Close"
        };
        var start = new DateOnly(2024, 1, 1);
        // Explicit fixture sessions: not inferred from provider bars and not presented as an exchange calendar.
        var dates = Enumerable.Range(0, 290).Select(start.AddDays).Where(d => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)).Take(205).ToImmutableArray();
        var ids = Enumerable.Range(1, 12).Select(Id).ToImmutableArray(); var benchmark = Id(13);
        var created = At(dates[^1]).AddDays(1); var published = At(dates[0]).AddDays(-1);
        var archives = Enum.GetValues<HistoricalDatasetType>().Select(t => {
            var bytes = Encoding.UTF8.GetBytes("Phase4U SYNTHETIC SOURCE " + t);
            return new SourceArchive(t.ToString(), "fixture", t, "fixture://phase4u/" + t, created, created,
                Convert.ToBase64String(bytes), Convert.ToHexString(SHA256.HashData(bytes)), "fixture-v1", true);
        }).ToImmutableArray();
        var policies = Enum.GetValues<HistoricalDatasetType>().Select(t => new FrozenAvailabilityPolicy(Id(20+(int)t), "fixture", t,
            "fixture-v1", start, null, AvailabilityRule.SourceTimestamp, "UTC", null, "fixture://publication", "Synthetic publication",
            "fixture-review", published, published, FoundationStatus.Finalized)).ToImmutableArray();
        var facts = new List<HistoricalFact>();
        foreach (var type in Enum.GetValues<HistoricalDatasetType>())
        foreach (var instrument in type == HistoricalDatasetType.Benchmark ? new[] { benchmark } : ids.ToArray())
        foreach (var (date, day) in dates.Select((d, i) => (d, i)))
        {
            var k = ids.IndexOf(instrument) + 1;
            var close = 100 + (k - 5) * day * .018m + (decimal)Math.Sin((day + k * 3) / (8d + k)) * (1 + k * .1m);
            var archive = archives.Single(a => a.DatasetType == type);
            var value = type == HistoricalDatasetType.Institutional ? new HistoricalValue(Foreign:k*10+day%3, Trust:8-k, Dealer:1) :
                new HistoricalValue(close, close+1, close-1, close, 100000+day*(k+1)*17, close*(100000+day*(k+1)*17));
            var f = new HistoricalFact("fixture", type, instrument.ToString(), date, At(date).AddHours(-18), At(date), created, created,
                "fixture-revision-1", $"{type}/{instrument}/{date:yyyy-MM-dd}", archive.ArchiveId, value, "Shares", "TWD", EvidenceStatus.Available,
                archive.SourceChecksum, "", Id(20+(int)type), AvailabilityConfidence.Known, "fixture publication", "fixture revision", "fixture-raw-v1");
            facts.Add(f with { FactChecksum = HistoricalAvailability.FactChecksum(f) });
        }
        var decisions = dates.Skip(130).Take(57).Select(d => new HistoricalResearchDate(d, At(d).AddHours(1))).ToImmutableArray();
        var universes = decisions.Select((d, i) => {
            var u = new HistoricalUniverse(Id(100+i), "fixture-universe-v1", d.TradeDate, published, ids, "synthetic membership",
                "fixture://historical-listing", true, "");
            return u with { Checksum = HistoricalAvailability.UniverseChecksum(u) };
        }).ToImmutableArray();
        var input = new HistoricalBuildRequest("phase4u-synthetic-v1", "pit-builder-v1", created, Id(30), Id(31), V3CandidateCalculator.ParameterChecksum(p),
            new("fixture-calendar-v1", dates, published, "fixture://calendar"), new("fixture-raw-v1", "Raw", "fixture-actions-v1", "fixture://actions", "fixture-review", true),
            decisions, archives, facts.ToImmutableArray(), policies,
            ids.Append(benchmark).Select(id => new HistoricalInstrumentMapping("fixture", id.ToString(), id, start, null, published, "fixture://identity", "fixture-v1")).ToImmutableArray(),
            universes, ids.Select(id => new HistoricalBenchmarkMapping(id, benchmark, Id(32), start, null, published, "fixture-v1", "fixture://benchmark")).ToImmutableArray());
        var build = new HistoricalDatasetBuilder().Build(input);
        var outcomeSeries = ids.Select(id => new OutcomeSeries(id, "fixture-raw-v1", facts.Where(f => f.SourceInstrumentKey == id.ToString() && f.DatasetType == HistoricalDatasetType.Price)
            .Select(f => new OutcomeClose(f.TradeDate, f.Value.Close!.Value, f.AvailableAt, f.QualityStatus)).ToImmutableArray())).ToImmutableArray();
        var outcomes = new OutcomeDataset("phase4u-synthetic-outcomes-v1", "fixture-revision-1", created, dates, outcomeSeries);
        var protocol = new ResearchProtocol("phase4u-synthetic-protocol-v1", [new("F1", new(dates[130],dates[156]), new(dates[160],dates[186]), new(dates[190],dates[200]))], [3], 5, 3);
        var research = new ResearchRequest(Id(500), created, V3CandidateCalculator.Version, "ResearchCandidate-3.3.3", "CandidateFeatures-v1", p,
            protocol, build.Snapshots, outcomes, [], []);
        return new(input, build, research);
    }
    public static PilotFeatureOutcome Prepare(ScoringResearchFixture fixture, string sourceSha)
        => PilotFeatureOutcomeFactory.Build(fixture.Build, fixture.Research, sourceSha, ResearchMath.Digest("SYNTHETIC_PROVENANCE_NOT_APPROVAL"));
}
