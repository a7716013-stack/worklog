using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;

namespace WorkJournal.Application.Scoring;

public sealed record ScoringRunInput(Guid RunId, DateTimeOffset CreatedAt, string SourceSha, string WorkingTreeDigest,
    string DataMode, CandidateDataset Dataset, V3EvidenceCandidateV1ParameterSet Parameters, string Mode,
    LegacyRadarObservation[]? RadarEvidence=null, string LegacyModel="Swing");
public sealed record ScoringRunSnapshot(Guid RunId, string Version, DateTimeOffset CreatedAt, string SourceSha,
    string WorkingTreeDigest, string DataMode, string InputDigest, string OutputDigest, RankingReport Ranking, string LegacyModel="Swing");

// Separate append-only scoring artifacts beside ResearchStore. No new database or approval authority.
public sealed class ScoringRunStore(string root)
{
    public ScoringRunSnapshot Execute(ScoringRunInput input, ScoringDataset source, bool researchRole, bool enabled)
    {
        if (input.RunId == Guid.Empty || input.SourceSha.Length != 40 || !input.SourceSha.All(Uri.IsHexDigit) ||
            input.WorkingTreeDigest.Length != 64 || !input.WorkingTreeDigest.All(Uri.IsHexDigit) || input.DataMode != source.DataMode ||
            ResearchMath.Digest(input.Dataset) != ResearchMath.Digest(source.Data) ||
            WorkJournal.Web.Services.Evidence.V3CandidateCalculator.ParameterChecksum(input.Parameters) != WorkJournal.Web.Services.Evidence.V3CandidateCalculator.ParameterChecksum(source.Parameters))
            throw new InvalidDataException("SCORING_RUN_BINDING_INVALID");
        if(ResearchMath.Digest(input.RadarEvidence??[])!=ResearchMath.Digest(source.RadarEvidence.ToArray()))throw new InvalidDataException("LEGACY_SUPPLEMENT_BINDING_INVALID");
        var result = new CandidateScoringExecutor().Rank(source, input.Mode, researchRole, enabled,input.LegacyModel);
        var snapshot = new ScoringRunSnapshot(input.RunId, "3.3.3", input.CreatedAt, input.SourceSha, input.WorkingTreeDigest,
            input.DataMode, ResearchMath.Digest(input), ResearchMath.Digest(result), result,input.LegacyModel);
        Directory.CreateDirectory(root);
        var pending = Path.Combine(root, ".pending-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(pending);
        HistoricalDatasetStore.WriteNew(Path.Combine(pending, "input.json"), input);
        HistoricalDatasetStore.WriteNew(Path.Combine(pending, "snapshot.json"), snapshot);
        Directory.Move(pending, Path.Combine(root, input.RunId.ToString("N")));
        return snapshot;
    }
    public ScoringRunSnapshot Read(Guid runId)
    {
        var dir = Path.Combine(root, runId.ToString("N"));
        var input = HistoricalDatasetStore.Read<ScoringRunInput>(Path.Combine(dir, "input.json"));
        var saved = HistoricalDatasetStore.Read<ScoringRunSnapshot>(Path.Combine(dir, "snapshot.json"));
        if (input.RunId != runId || saved.RunId != runId || saved.InputDigest != ResearchMath.Digest(input) ||
            saved.OutputDigest != ResearchMath.Digest(saved.Ranking) || saved.DataMode != input.DataMode ||
            saved.SourceSha != input.SourceSha || saved.WorkingTreeDigest != input.WorkingTreeDigest || saved.CreatedAt != input.CreatedAt || saved.Version != "3.3.3" || saved.LegacyModel!=input.LegacyModel)
            throw new InvalidDataException("SCORING_ARCHIVE_CHANGED");
        return saved;
    }
    public ScoringRunSnapshot Replay(Guid runId, ScoringDataset? approvedSource = null)
    {
        var saved = Read(runId);
        var input = HistoricalDatasetStore.Read<ScoringRunInput>(Path.Combine(root, runId.ToString("N"), "input.json"));
        var source = input.DataMode == "Synthetic" ? ScoringDataset.Synthetic(input.Dataset, input.Parameters, System.Collections.Immutable.ImmutableArray.CreateRange(input.RadarEvidence??[])) :
            approvedSource ?? throw new InvalidOperationException("CURRENT_APPROVAL_REQUIRED_FOR_REAL_REEXECUTION");
        if (source.DataMode != input.DataMode || ResearchMath.Digest(source.Data) != ResearchMath.Digest(input.Dataset) ||
            WorkJournal.Web.Services.Evidence.V3CandidateCalculator.ParameterChecksum(source.Parameters) != WorkJournal.Web.Services.Evidence.V3CandidateCalculator.ParameterChecksum(input.Parameters))
            throw new InvalidDataException("REPLAY_INPUT_MISMATCH");
        if (ResearchMath.Digest(new CandidateScoringExecutor().Rank(source, input.Mode, true, true,input.LegacyModel)) != saved.OutputDigest)
            throw new InvalidDataException("SCORING_REPLAY_MISMATCH");
        return saved;
    }
}
