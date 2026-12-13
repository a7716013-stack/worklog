using System.Text.Json;
using System.Security.Cryptography;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Services.Research;
namespace WorkJournal.Application.Research;

public sealed record HoldoutReservation(string Id,HoldoutScope Scope,DateTimeOffset ReservedAt,string Status,string Digest);
public sealed record HoldoutAudit(string ReservationId,string Status,string ReasonCode,DateTimeOffset At,string Digest);
public sealed class GlobalHoldoutRegistry(string root,TimeProvider clock)
{
    private string Root=>Path.GetFullPath(root);
    private static T Read<T>(string file)=>JsonSerializer.Deserialize<T>(File.ReadAllText(file))??throw new InvalidDataException("HOLDOUT_STORE_INVALID");
    private static void Write<T>(string file,T value) {
        using var stream=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough);
        JsonSerializer.Serialize(stream,value);stream.Flush(true);
    }
    private FileStream Lock(CancellationToken token) {
        Directory.CreateDirectory(Root);var started=System.Diagnostics.Stopwatch.StartNew();
        while(true) {
            token.ThrowIfCancellationRequested();
            try{return new FileStream(Path.Combine(Root,"registry.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
            catch(IOException)when(started.Elapsed<TimeSpan.FromSeconds(15)){token.WaitHandle.WaitOne(25);}
        }
    }
    public HoldoutReservation Reserve(HoldoutScope scope,Action requireCurrentAuthority,CancellationToken token=default)
    {
        scope.ContaminationWindow();using var gate=Lock(token);requireCurrentAuthority();
        foreach(var path in Directory.GetFiles(Root,"reservation-*.json")) {
            var previous=Read<HoldoutReservation>(path);
            if(previous.Digest!=ResearchMath.Digest(previous with{Digest=""}))throw new InvalidDataException("HOLDOUT_MANIFEST_MISMATCH");
            if(previous.Scope.RunId==scope.RunId||HoldoutScope.Overlaps(previous.Scope,scope))throw new InvalidOperationException("HOLDOUT_OVERLAP");
        }
        // An intent survives a crash before the final receipt. Ambiguous intents remain consumed, never silently deleted.
        foreach(var path in Directory.GetFiles(Root,"intent-*.json")) {
            var previous=Read<HoldoutReservation>(path);
            if(previous.Digest!=ResearchMath.Digest(previous with{Digest=""}))throw new InvalidDataException("HOLDOUT_INTENT_INVALID");
            if(previous.Scope.RunId==scope.RunId||HoldoutScope.Overlaps(previous.Scope,scope))throw new InvalidOperationException("HOLDOUT_OVERLAP");
        }
        var id=Guid.NewGuid().ToString("N");var receipt=new HoldoutReservation(id,scope,clock.GetUtcNow(),"RESERVED_SEALED","");
        receipt=receipt with{Digest=ResearchMath.Digest(receipt)};
        Write(Path.Combine(Root,"intent-"+id+".json"),receipt);
        Write(Path.Combine(Root,"reservation-"+id+".json"),receipt);return receipt;
    }
    public void Record(HoldoutReservation reservation,string status,string reason)
    {
        if(status is not ("DISCLOSED" or "COMPLETED_REVIEW_REQUIRED" or "FAILED_CONSUMED" or "CANCELLED_CONSUMED"))throw new ArgumentException("INVALID_HOLDOUT_STATE");
        using var gate=Lock(default);
        var saved=Read<HoldoutReservation>(Path.Combine(Root,"reservation-"+Guid.ParseExact(reservation.Id,"N").ToString("N")+".json"));
        if(saved.Digest!=reservation.Digest||saved.Digest!=ResearchMath.Digest(saved with{Digest=""}))throw new InvalidDataException("HOLDOUT_IDENTITY_MISMATCH");
        var audit=new HoldoutAudit(reservation.Id,status,reason,clock.GetUtcNow(),"");audit=audit with{Digest=ResearchMath.Digest(audit)};
        Write(Path.Combine(Root,"audit-"+reservation.Id+"-"+Guid.NewGuid().ToString("N")+".json"),audit);
    }
    public HoldoutReservation[] ReadReservations()
    {
        if(!Directory.Exists(Root))return [];
        return Directory.GetFiles(Root,"reservation-*.json").Order().Select(path=>{
            var value=Read<HoldoutReservation>(path);
            if(value.Digest!=ResearchMath.Digest(value with{Digest=""}))throw new InvalidDataException("HOLDOUT_MANIFEST_MISMATCH");return value;
        }).ToArray();
    }
    public void BeginDisclosure(HoldoutReservation reservation)
    {
        using var gate=Lock(default);
        var saved=Read<HoldoutReservation>(Path.Combine(Root,"reservation-"+Guid.ParseExact(reservation.Id,"N").ToString("N")+".json"));
        if(saved.Digest!=reservation.Digest||saved.Digest!=ResearchMath.Digest(saved with{Digest=""}))throw new InvalidDataException("HOLDOUT_IDENTITY_MISMATCH");
        Write(Path.Combine(Root,"disclosed-"+saved.Id+".json"),new{saved.Id,saved.Digest,At=clock.GetUtcNow(),Status="DISCLOSED_CONSUMED"});
    }
    public void Complete(HoldoutReservation reservation,ControlledOosResult result)
    {
        using var gate=Lock(default);
        if(!File.Exists(Path.Combine(Root,"disclosed-"+reservation.Id+".json"))||result.ReservationDigest!=reservation.Digest||result.Digest!=ResearchMath.Digest(result with{Digest=""}))throw new InvalidDataException("OOS_RESULT_BINDING_MISMATCH");
        Write(Path.Combine(Root,"result-"+reservation.Id+".json"),result);
    }
    public (string Status,ControlledOosResult? Result) State(HoldoutReservation reservation)
    {
        var id=Guid.ParseExact(reservation.Id,"N").ToString("N");
        var saved=ReadReservations().Single(r=>r.Id==id);
        if(saved.Digest!=reservation.Digest)throw new InvalidDataException("HOLDOUT_IDENTITY_MISMATCH");
        var path=Path.Combine(Root,"result-"+id+".json");
        if(File.Exists(path)) {
            var result=Read<ControlledOosResult>(path);
            if(result.ReservationDigest!=saved.Digest||result.RunId!=saved.Scope.RunId||result.EvidenceClass!=saved.Scope.EvidenceClass||
                result.Digest!=ResearchMath.Digest(result with{Digest=""}))throw new InvalidDataException("OOS_RESULT_BINDING_MISMATCH");
            return(result.Status,result);
        }
        return(File.Exists(Path.Combine(Root,"disclosed-"+id+".json"))?"DISCLOSED_CONSUMED":"RESERVED_SEALED",null);
    }
}
