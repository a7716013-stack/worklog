using WorkJournal.Domain.Research;
using WorkJournal.Web.Models;
using WorkJournal.Web.Services;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;
public sealed record ApprovedLegacyObservation(string PermanentInstrumentId,DateTimeOffset AvailableAt,DateTimeOffset DecisionAt,
    MarketQuote Quote,RadarHistory History,MarketEvent[] Events,string SourceDigest);
public static class ControlledLegacyAdapter
{
    public static Dictionary<string,ModelSignal[]> Calculate(ApprovedLegacyObservation[] observations)
    {
        if(observations.GroupBy(o=>(o.PermanentInstrumentId,o.Quote.Date)).Any(g=>g.Count()>1))throw new InvalidDataException("LEGACY_COHORT_DUPLICATE");
        var signals=new Dictionary<string,List<ModelSignal>>{{"LegacyRadar",[]},{"LegacySwing",[]}};
        for(int j=1;j<=7;j++)signals["LegacySwingStrategy"+j]=[];
        foreach(var o in observations) {
            if(o.AvailableAt>o.DecisionAt||o.Events.Any(e=>e.PublishedAt>o.DecisionAt)||o.History.Bars.Any(b=>b.Date>o.Quote.Date)||
                o.History.Flows.Any(f=>f.Date>o.Quote.Date)||o.SourceDigest.Length!=64||!o.SourceDigest.All(Uri.IsHexDigit))throw new InvalidDataException("LEGACY_PIT_INPUT_UNVERIFIABLE");
            var radar=MarketRadarScoreCalculator.Calculate(o.Quote,o.History,o.Events);var swing=SwingCalculator.Calculate(o.History.Bars,o.History.Flows);
            ModelSignal Signal(decimal? score,bool? eligible=null)=>new(o.Quote.Date,o.PermanentInstrumentId,score,null,eligible,o.AvailableAt);
            signals["LegacyRadar"].Add(Signal(radar.Score));signals["LegacySwing"].Add(Signal(swing.Score));
            for(int j=0;j<7;j++)signals["LegacySwingStrategy"+(j+1)].Add(Signal(swing.Score,swing.Strategies[j].Passed));
        }
        return signals.ToDictionary(p=>p.Key,p=>p.Value.ToArray());
    }
}
