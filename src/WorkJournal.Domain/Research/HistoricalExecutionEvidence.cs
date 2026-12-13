using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;

public sealed record HistoricalSourceRow(string Provider,string Dataset,string SourceUrl,string PermanentInstrumentId,DateOnly TradeDate,
    DateTimeOffset PublishedAt,DateTimeOffset AvailableAt,DateTimeOffset CapturedAt,DateTimeOffset DecisionCutoff,string RevisionId,
    string ArchiveId,string RawContentDigest,string SchemaVersion,string PermissionDigest,string ApprovalId,string UniverseSnapshotId,
    string BenchmarkSnapshotId,string TradingCalendarVersion,string PriceBasis,string SourceCodeSha,string PayloadDigest);
public sealed record ExecutionMetadataEvidence(HistoricalSourceRow Source,ResearchBar Bar,decimal? High,decimal? Low,int TradingUnit,
    string MarketRulesVersion,bool SuspensionVerified,bool PriceLimitsVerified,bool DelistingVerified,bool ProductTypeVerified);
public sealed record HistoricalUniverseMember(string PermanentInstrumentId,string SourceSymbol,DateOnly From,DateOnly To,DateTimeOffset AvailableAt,string ArchiveDigest);
public sealed record HistoricalBenchmarkEvidence(BenchmarkReturn Value,HistoricalSourceRow Source);
public sealed record HistoricalResearchEvidence(HistoricalSourceRow[] Sources,ExecutionMetadataEvidence[] Execution,
    HistoricalUniverseMember[] Universe,CorporateActionRecord[] CorporateActions,InstrumentSector[] Sectors,string CalendarVersion,string Digest)
{
    public HistoricalBenchmarkEvidence[] Benchmark {get;init;}=[];
}
public static class HistoricalExecutionValidator
{
    public static void Require(HistoricalResearchEvidence evidence,ModelResearchInput input)
    {
        if(evidence.Digest!=ResearchMath.Digest(evidence with{Digest=""})||evidence.Sources.Length==0||string.IsNullOrWhiteSpace(evidence.CalendarVersion))
            throw new InvalidDataException("HISTORICAL_EVIDENCE_DIGEST_INVALID");
        if(evidence.Sources.GroupBy(s=>(s.Provider,s.Dataset,s.PermanentInstrumentId,s.TradeDate)).Any(g=>g.Count()>1))throw new InvalidDataException("DUPLICATE_HISTORICAL_SOURCE");
        foreach(var s in evidence.Sources) {
            if(new[]{s.Provider,s.Dataset,s.PermanentInstrumentId,s.RevisionId,s.ArchiveId,s.SchemaVersion,s.ApprovalId,s.UniverseSnapshotId,s.BenchmarkSnapshotId,s.TradingCalendarVersion}.Any(string.IsNullOrWhiteSpace)||
                !Uri.TryCreate(s.SourceUrl,UriKind.Absolute,out var uri)||uri.Scheme!="https"||
                new[]{s.RawContentDigest,s.PermissionDigest,s.PayloadDigest}.Any(x=>x.Length!=64||!x.All(Uri.IsHexDigit))||s.SourceCodeSha.Length!=40||!s.SourceCodeSha.All(Uri.IsHexDigit))
                throw new InvalidDataException("HISTORICAL_SOURCE_IDENTITY_INCOMPLETE");
            if(s.PublishedAt>s.AvailableAt||s.PublishedAt>s.CapturedAt||s.AvailableAt>s.DecisionCutoff||s.TradingCalendarVersion!=evidence.CalendarVersion||
                s.UniverseSnapshotId!=input.UniverseSnapshotId||s.BenchmarkSnapshotId!=input.BenchmarkSnapshotId||!input.ApprovalIds.Contains(s.ApprovalId))
                throw new InvalidDataException("PIT_AVAILABLE_AT_UNVERIFIABLE");
        }
        foreach(var row in input.Observations) {
            if(!evidence.Universe.Any(m=>m.PermanentInstrumentId==row.Instrument&&m.From<=row.Date&&m.To>=row.Date&&m.AvailableAt<=row.AvailableAt&&m.ArchiveDigest.Length==64))
                throw new InvalidDataException("HISTORICAL_UNIVERSE_UNVERIFIABLE");
        }
        foreach(var member in evidence.Universe) {
            var payload=ResearchMath.Digest(new{member.PermanentInstrumentId,member.SourceSymbol,member.From,member.To,member.AvailableAt});
            if(!evidence.Sources.Any(s=>s.PermanentInstrumentId==member.PermanentInstrumentId&&s.RawContentDigest==member.ArchiveDigest&&s.PayloadDigest==payload&&s.AvailableAt<=member.AvailableAt))
                throw new InvalidDataException("UNIVERSE_RAW_LINEAGE_UNVERIFIABLE");
        }
        if(evidence.Execution.Length!=input.Bars.Length||evidence.Execution.GroupBy(e=>(e.Bar.Date,e.Bar.Instrument)).Any(g=>g.Count()>1))throw new InvalidDataException("EXECUTION_METADATA_COVERAGE_INCOMPLETE");
        var execution=evidence.Execution.ToDictionary(e=>(e.Bar.Date,e.Bar.Instrument));var sourceSet=evidence.Sources.ToHashSet();
        foreach(var bar in input.Bars) {
            var metadata=execution.GetValueOrDefault((bar.Date,bar.Instrument));
            if(metadata is null||ResearchMath.Digest(metadata.Bar)!=ResearchMath.Digest(bar)||!sourceSet.Contains(metadata.Source)||
                metadata.Source.TradeDate!=bar.Date||metadata.Source.PermanentInstrumentId!=bar.Instrument||metadata.Source.PayloadDigest!=ResearchMath.Digest(bar)||
                metadata.Source.PriceBasis!="Raw"||bar.PriceBasis!="Raw"||metadata.TradingUnit!=input.Costs.LotSize||
                string.IsNullOrWhiteSpace(metadata.MarketRulesVersion)||!metadata.SuspensionVerified||!metadata.PriceLimitsVerified||!metadata.DelistingVerified||!metadata.ProductTypeVerified||
                metadata.High is null||metadata.Low is null||metadata.High<metadata.Low||bar.Open is null||bar.Close is null||
                metadata.High<bar.Open||metadata.High<bar.Close||metadata.Low>bar.Open||metadata.Low>bar.Close)
                throw new InvalidDataException("APPROVED_EXECUTION_METADATA_REQUIRED");
        }
        foreach(var action in evidence.CorporateActions)
            if(!evidence.Sources.Any(s=>s.RawContentDigest==action.RawDigest&&s.PermissionDigest==action.PermissionDigest&&s.PermanentInstrumentId==action.Instrument&&s.PayloadDigest==ResearchMath.Digest(action)))
                throw new InvalidDataException("CORPORATE_ACTION_SOURCE_UNVERIFIABLE");
        if(input.Benchmark.GroupBy(b=>b.Date).Any(g=>g.Count()>1)||input.Bars.Select(b=>b.Date).Distinct().Any(d=>!input.Benchmark.Any(b=>b.Date==d)))throw new InvalidDataException("BENCHMARK_CALENDAR_INCOMPLETE");
        if(evidence.Benchmark.Length!=input.Benchmark.Length||evidence.Benchmark.GroupBy(b=>b.Value.Date).Any(g=>g.Count()!=1))throw new InvalidDataException("BENCHMARK_LINEAGE_INCOMPLETE");
        foreach(var benchmark in input.Benchmark) {
            var item=evidence.Benchmark.SingleOrDefault(b=>b.Value==benchmark);
            if(item is null||!sourceSet.Contains(item.Source)||item.Source.TradeDate!=benchmark.Date||item.Source.PriceBasis!="Raw"||item.Source.PayloadDigest!=ResearchMath.Digest(benchmark)||
                item.Source.DecisionCutoff>new DateTimeOffset(benchmark.Date.ToDateTime(TimeOnly.MaxValue),TimeSpan.Zero))throw new InvalidDataException("BENCHMARK_PIT_OR_BASIS_UNVERIFIABLE");
        }
    }
}
