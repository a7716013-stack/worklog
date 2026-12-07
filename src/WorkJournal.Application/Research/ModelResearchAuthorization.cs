using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.Evidence;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;

// Constructed only by a controlled operator workflow, never by request JSON or a CLI flag.
public sealed class ModelResearchAuthorization(ComponentResearchAuthorization authorization,ComponentResearchRequest source)
{
    public void Require(ModelResearchInput input)
    {
        authorization.Require(source);
        if(input.EvidenceClass!="RealApproved"||source.EvidenceClass!="RealApproved"||source.Plan.Components.Length!=6||
            !input.ApprovalIds.Order().SequenceEqual(source.ApprovalIds.Order())||input.SourceDigest!=ResearchMath.Digest(source)||
            input.ParameterChecksum!=V3CandidateCalculator.ParameterChecksum(source.Source.Parameters)||input.FormulaDigest!=FormulaCatalog.Identity.FormulaDigest)
            throw new InvalidDataException("MODEL_APPROVAL_IDENTITY_MISMATCH");
        var snapshots=source.Source.Snapshots.ToDictionary(s=>s.Data.Identity.TradeDate);
        var keys=new[]{"Trend","Momentum","VolumePrice","Institutional","RelativeStrength","RiskQuality"};
        foreach(var row in input.Observations) {
            if(!snapshots.TryGetValue(row.Date,out var snapshot)||!Guid.TryParse(row.Instrument,out var id)||!snapshot.Data.UniverseMembers.Contains(id))throw new InvalidDataException("UNAPPROVED_MODEL_OBSERVATION");
            var trace=new V3CandidateCalculator().Calculate(snapshot.Data,id,source.Source.Parameters);
            var expected=keys.Select(k=>trace.Components.Single(c=>c.Evidence.Code.ToString()==k).Evidence.Value).ToArray();
            var anchor=snapshot.Data.Series.Single(s=>s.InstrumentId==id).Bars.SingleOrDefault(b=>b.Date==row.Date)?.Close;
            var outcome=ResearchOutcomeCalculator.Calculate(trace,input.Protocol.Horizon,source.Source.Outcomes,anchor);
            if(!row.Components.SequenceEqual(expected)||row.AvailableAt!=snapshot.Data.Identity.DataCutoff||row.Outcome!=outcome.FutureReturn||row.LabelEnd!=outcome.LabelEnd)
                throw new InvalidDataException("MODEL_FEATURE_OR_OUTCOME_BINDING_MISMATCH");
        }
        // Only raw price bars with independently verified metadata are accepted. Unsupported corporate actions
        // require extending the approved adapter; user-provided flags cannot bypass execution safety.
        foreach(var bar in input.Bars) {
            if(!snapshots.TryGetValue(bar.Date,out var snapshot)||!Guid.TryParse(bar.Instrument,out var id))throw new InvalidDataException("UNAPPROVED_EXECUTION_DATE");
            var b=snapshot.Data.Series.SingleOrDefault(s=>s.InstrumentId==id)?.Bars.SingleOrDefault(b=>b.Date==bar.Date);
            if(b is null||b.Close!=bar.Close||b.Volume!=bar.Volume||bar.PriceBasis!="Raw"||bar.CashDividend!=0||bar.SplitFactor!=1)
                throw new InvalidDataException("EXECUTION_BAR_APPROVAL_MISMATCH");
        }
        // CandidateBar has no Open: execution open, suspension, limits, delisting and product classification need an independently reviewed
        // execution-metadata receipt. Component approval alone does not certify those fields.
        if(executionMetadata is null)throw new InvalidOperationException("APPROVED_EXECUTION_METADATA_REQUIRED");
        executionMetadata(input);
    }
    private Action<ModelResearchInput>? executionMetadata;
    public ModelResearchAuthorization WithExecutionMetadataVerifier(Action<ModelResearchInput> verifier)
    {
        ArgumentNullException.ThrowIfNull(verifier);executionMetadata=verifier;return this;
    }
}
