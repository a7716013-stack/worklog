using WorkJournal.Web.Services.Research;
namespace WorkJournal.Domain.Research;

public sealed record WeightConstraints(int Minimum=5,int Maximum=35,int Step=5);
public sealed record WeightSet(string Id,string Version,int[] Values,string Checksum)
{
    public static WeightSet Create(int[] values,WeightConstraints constraints)
    {
        if(values.Length!=6||values.Sum()!=100||values.Any(x=>x<0||x<constraints.Minimum||x>constraints.Maximum)||
            constraints.Minimum<0||constraints.Maximum>100||constraints.Minimum>constraints.Maximum||constraints.Step<=0||values.Any(x=>(x-constraints.Minimum)%constraints.Step!=0))
            throw new ArgumentException("INVALID_WEIGHT_CONSTRAINTS");
        var digest=ResearchMath.Digest(new{Version="WeightSet-v1",Values=values});
        return new("weight-"+digest[..24],"WeightSet-v1",values.ToArray(),digest);
    }
    public void Validate(WeightConstraints c)
    {
        var expected=Create(Values,c);
        if(expected.Id!=Id||expected.Version!=Version||expected.Checksum!=Checksum)throw new InvalidDataException("WEIGHT_CHECKSUM_MISMATCH");
    }
    public decimal? Score(decimal?[] components)
    {
        if(components.Length!=6||components.Any(x=>x is null))return null;
        if(components.Any(x=>x is <0 or >1))throw new ArgumentException("COMPONENT_OUTSIDE_UNIT_RANGE");
        return components.Select((x,i)=>x!.Value*Values[i]).Sum();
    }
}
public sealed record WeightSearchRequest(string Method,WeightConstraints Constraints,int Budget,int Seed,DateTimeOffset RegisteredAt,DateTimeOffset StartedAt);
public sealed record WeightAttempt(int Sequence,WeightSet Weights,decimal? Objective,string Status,string? Reason);
public sealed record WeightSearchResult(WeightSearchRequest Request,WeightAttempt[] Attempts,string? BestWeightId,string Digest);
public static class WeightOptimizer
{
    public static readonly int[][] Presets=[[25,15,15,20,15,10],[30,15,15,15,15,10],[20,25,20,15,15,5],
        [20,10,15,30,15,10],[20,10,10,15,15,30],[20,15,15,20,15,15]];
    public static WeightSearchResult Search(WeightSearchRequest request,Func<WeightSet,decimal?> evaluate)
    {
        if(request.Budget is <1 or >10000||request.RegisteredAt>=request.StartedAt)throw new ArgumentException("PREREGISTERED_SEARCH_BUDGET_REQUIRED");
        if(request.Method is not ("FixedBaseline" or "PresetComparison" or "ConstrainedGridSearch" or "CoordinateSearch" or "SeededRandomSearch" or "LocalSensitivity"))throw new ArgumentException("UNKNOWN_WEIGHT_SEARCH_METHOD");
        var c=request.Constraints;var baseline=WeightSet.Create(Presets[0],c);var attempts=new List<WeightAttempt>();var seen=new HashSet<string>();
        WeightSet best=baseline;decimal? bestValue=null;
        bool Add(int[] vector) {
            var w=WeightSet.Create(vector,c);
            if(attempts.Count>=request.Budget||!seen.Add(w.Checksum))return false;
            decimal? value;try{value=evaluate(w);}catch(Exception e)when(e is ArgumentException or InvalidOperationException or OverflowException){attempts.Add(new(attempts.Count+1,w,null,"FAILED",e.GetType().Name));return true;}
            attempts.Add(new(attempts.Count+1,w,value,value.HasValue?"EVALUATED":"INSUFFICIENT",value.HasValue?null:"NO_ELIGIBLE_OBJECTIVE"));
            if(value.HasValue&&(!bestValue.HasValue||value>bestValue)){best=w;bestValue=value;}
            return true;
        }
        Add(baseline.Values);
        switch(request.Method) {
            case "FixedBaseline":break;
            case "PresetComparison":foreach(var v in Presets.Skip(1))Add(v);break;
            case "ConstrainedGridSearch":
                var vector=new int[6];
                void Grid(int index,int remaining) {
                    if(attempts.Count>=request.Budget)return;
                    if(index==5){if(remaining>=c.Minimum&&remaining<=c.Maximum&&(remaining-c.Minimum)%c.Step==0){vector[index]=remaining;Add(vector);}return;}
                    for(int v=c.Minimum;v<=c.Maximum;v+=c.Step){vector[index]=v;var rest=remaining-v;if(rest<(5-index)*c.Minimum||rest>(5-index)*c.Maximum)continue;Grid(index+1,rest);}
                }
                Grid(0,100);break;
            case "CoordinateSearch":
            case "LocalSensitivity":
                bool changed;
                do {
                    var center=best;var count=attempts.Count;
                    for(int i=0;i<6;i++)for(int j=0;j<6;j++)if(i!=j){var v=center.Values.ToArray();v[i]+=c.Step;v[j]-=c.Step;
                        if(v[i]<=c.Maximum&&v[j]>=c.Minimum)Add(v);}
                    changed=best.Checksum!=center.Checksum&&attempts.Count>count;
                }while(request.Method=="CoordinateSearch"&&changed&&attempts.Count<request.Budget);
                break;
            case "SeededRandomSearch":
                // Explicit xorshift32, independent of runtime Random implementation.
                uint state=unchecked((uint)request.Seed);if(state==0)state=0x9e3779b9;
                uint Next(){state^=state<<13;state^=state>>17;state^=state<<5;return state;}
                var current=baseline.Values.ToArray();
                for(int n=0;n<request.Budget*200&&attempts.Count<request.Budget;n++) {
                    int i=(int)(Next()%6),j=(int)(Next()%6);if(i==j)continue;
                    var v=current.ToArray();v[i]+=c.Step;v[j]-=c.Step;
                    if(v[i]>c.Maximum||v[j]<c.Minimum)continue;current=v;Add(v);
                }
                break;
            default:throw new ArgumentException("UNKNOWN_WEIGHT_SEARCH_METHOD");
        }
        var result=new WeightSearchResult(request,attempts.ToArray(),bestValue.HasValue?best.Id:null,"");
        return result with{Digest=ResearchMath.Digest(result)};
    }
}
