using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Models.Evidence;
using WorkJournal.Web.Models.HistoricalResearch;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.HistoricalResearch;
using WorkJournal.Web.Services.Research;

namespace WorkJournal.Application.Scoring;

// Receipts/trust are supplied by the existing operator boundary, never by HTTP input.
public sealed record CurrentResearchRights(CapturePlan[] Plans, CapturePermission[] Permissions, PilotTrust Trust,
    string RequestedBy, PilotScope? Pilot = null, PilotAuthorization? PilotAuthorization = null);
public sealed record ApprovedScoreRequest(Guid[] ApprovalIds, CandidateIdentity Identity, string FormulaDigest,
    V3EvidenceCandidateV1ParameterSet Parameters);

public sealed class ApprovedDatasetAdapter(ComponentDatasetStore store, Func<CurrentResearchRights> rights, TimeProvider clock)
{
    public ScoringDataset Adapt(ApprovedScoreRequest request)
    {
        CandidateDataset Load()
        {
            if (request.FormulaDigest != FormulaCatalog.Identity.FormulaDigest ||
                request.Identity.ParameterChecksum != V3CandidateCalculator.ParameterChecksum(request.Parameters) ||
                request.Parameters.CandidateVersion != V3CandidateCalculator.Version)
                throw new InvalidDataException("FORMULA_OR_PARAMETER_MISMATCH");
            if (request.ApprovalIds.Length != 6 || request.ApprovalIds.Distinct().Count() != 6)
                throw new InvalidOperationException("SIX_COMPONENT_APPROVALS_REQUIRED");
            var archives = request.ApprovalIds.Select(store.Current).ToArray();
            if (!archives.Select(a => a.Receipt.Component).Order().SequenceEqual(FullEvidenceModel.Weights.Keys.Order()))
                throw new InvalidDataException("COMPONENT_APPROVAL_SCOPE_MISMATCH");
            CandidateDataset? result = null;
            foreach (var a in archives)
            {
                var receipt = a.Receipt;
                if (a.Input.DataMode != WorkJournal.Web.Models.HistoricalResearch.Components.ComponentDataMode.RealApproved ||
                    receipt.CandidateVersion != V3CandidateCalculator.Version || receipt.ParameterSetId != request.Identity.ParameterSetId ||
                    !receipt.UniverseSnapshotIds.Contains(request.Identity.UniverseSnapshotId) || receipt.PriceBasisVersion != request.Identity.PriceBasisVersion ||
                    request.Identity.TradeDate < receipt.CoverageStart || request.Identity.TradeDate > receipt.CoverageEnd)
                    throw new InvalidDataException("APPROVAL_IDENTITY_MISMATCH");
                var input = a.Input.Closure.Dataset.Source.Dataset;
                if (input.Archives.IsEmpty || input.Archives.Any(x => x.Synthetic)) throw new InvalidDataException("SYNTHETIC_NOT_REAL_APPROVED");
                RequireRights(input, rights(), clock.GetUtcNow());
                var build = new HistoricalDatasetBuilder().Build(input);
                if (build.DatasetSnapshotId != receipt.DatasetSnapshotId || build.DatasetChecksum != receipt.DatasetDigest)
                    throw new InvalidDataException("APPROVED_BUILD_CHANGED");
                var snapshot = build.Snapshots.SingleOrDefault(s => s.Data.Identity == request.Identity);
                if (snapshot is null || snapshot.Evidence.Synthetic) throw new InvalidDataException("APPROVED_SNAPSHOT_NOT_FOUND");
                if (result is not null && ResearchMath.Digest(result) != ResearchMath.Digest(snapshot.Data))
                    throw new InvalidDataException("COMPONENT_INPUT_SCOPE_MISMATCH");
                result = snapshot.Data;
            }
            return result!;
        }
        var data = Load(); var digest = ResearchMath.Digest(data);
        return new(data, request.Parameters, "RealApproved", () => {
            if (ResearchMath.Digest(Load()) != digest) throw new InvalidDataException("APPROVED_DATASET_CHANGED");
        });
    }

    public static void RequireRights(HistoricalBuildRequest input, CurrentResearchRights rights, DateTimeOffset now)
    {
        if (!rights.Trust.Isolated || string.IsNullOrWhiteSpace(rights.Trust.Environment) || string.IsNullOrWhiteSpace(rights.RequestedBy))
            throw new InvalidOperationException("ISOLATED_RESEARCH_ENVIRONMENT_REQUIRED");
        if (rights.Pilot is {} pilot)
            PilotScopeRules.Require(pilot, rights.PilotAuthorization ?? throw new InvalidOperationException("PILOT_AUTHORIZATION_REQUIRED"), rights.Trust, now, "STORE", "RESEARCH");
        foreach (var archive in input.Archives)
        {
            var facts = input.Facts.Where(f => f.ArchiveId == archive.ArchiveId).ToArray();
            if (facts.Length == 0) throw new InvalidDataException("ARCHIVE_SCOPE_UNVERIFIABLE");
            foreach (var fact in facts)
            {
                var plans = rights.Plans.Where(p => !p.Fixture && p.Provider == archive.Provider && p.Dataset == archive.DatasetType.ToString() &&
                    p.SourceUrl == archive.SourceUri && p.Instrument == fact.SourceInstrumentKey && p.CoverageStart <= fact.TradeDate && p.CoverageEnd >= fact.TradeDate).ToArray();
                if (plans.Length != 1) throw new InvalidOperationException("SOURCE_PERMISSION_SCOPE_REQUIRED");
                var plan = plans[0];
                // Archive reuse is not acquisition. A reviewed benchmark archive need not be an enabled
                // live download endpoint; the existing approval gate verifies its authority and bytes.
                if(plan.Id!=ForwardCaptureStore.PlanId(plan)||plan.SourceCodeSha.Length!=40||!plan.SourceCodeSha.All(Uri.IsHexDigit)||
                    string.IsNullOrWhiteSpace(plan.SchemaVersion)||string.IsNullOrWhiteSpace(plan.RetentionPolicy)||plan.MinimumRetentionDays is <1 or >3650)
                    throw new InvalidDataException("ARCHIVE_PERMISSION_PLAN_INVALID");
                if (rights.Pilot is {} s && !s.Requests.Any(p => p.Id == plan.Id)) throw new InvalidOperationException("OUTSIDE_PILOT_SCOPE");
                foreach (var purpose in new[] { "ACQUIRE", "STORE", "RESEARCH" })
                    if (!rights.Permissions.Any(p => p.PlanId == plan.Id && p.Purpose == purpose && p.Status == "GRANTED" &&
                        p.ValidFrom <= now && p.ExpiresAt > now && (purpose != "ACQUIRE" || p.ValidFrom <= archive.ObservedAt) &&
                        p.ValidFrom.Offset == TimeSpan.Zero && p.ExpiresAt.Offset == TimeSpan.Zero && p.RetentionDays >= plan.MinimumRetentionDays &&
                        !string.IsNullOrWhiteSpace(p.Reviewer) && !string.Equals(p.Reviewer, rights.RequestedBy, StringComparison.OrdinalIgnoreCase) &&
                        PilotScopeRules.Digest(p.EvidenceReference) && p.Digest == ResearchMath.Digest(p with { Digest = "" }) &&
                        rights.Trust.PermissionDigests.Contains(p.Digest) && !rights.Trust.RevokedDigests.Contains(p.Digest)))
                        throw new InvalidOperationException("SOURCE_" + purpose + "_RIGHT_REQUIRED");
            }
        }
        // REDISTRIBUTE is not implied. Real raw data is never included in the read API.
    }
}
