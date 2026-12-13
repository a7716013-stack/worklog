using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using System.Diagnostics;
using WorkJournal.Domain.Research;
using WorkJournal.Application.Research;
using WorkJournal.Web.Services.Research;

if(args.Length==2&&args[0]=="--reservation-child") {
 var childScope=JsonSerializer.Deserialize<HoldoutScope>(File.ReadAllText(Path.Combine(args[1],"scope.json")))!;
 try{new GlobalHoldoutRegistry(Path.Combine(args[1],"registry"),TimeProvider.System).Reserve(childScope with{RunId=Guid.NewGuid()},()=>{});return 0;}
 catch(InvalidOperationException){return 23;}
}
var started=Stopwatch.StartNew();int count=0;
void Check(bool ok,string name){if(!ok)throw new Exception("FAIL "+name);count++;Console.WriteLine("PASS "+name);}
void Reject(Action action,string name){try{action();}catch(Exception e)when(e is ArgumentException or InvalidOperationException or IOException or InvalidDataException or CryptographicException){Check(true,name);return;}throw new Exception("FAIL accepted "+name);}
var now=new DateTimeOffset(2026,12,12,0,0,0,TimeSpan.Zero);var clock=new FixedClock(now);
var protocol=new HardeningProtocol("Phase4W2-v1",now.AddMinutes(-2),now.AddMinutes(-1),new(),new(),new(),new(),[.5m,1,1.5m,2,3]);
foreach(var policy in new[]{new TradeSamplePolicy(MinimumClosedCycles:19),new TradeSamplePolicy(MinimumInstruments:4),new TradeSamplePolicy(MinimumCoverage:.899m),new TradeSamplePolicy(MinimumClosedCycles:1,MinimumInstruments:1,MinimumCoverage:.1m)}) {
 Reject(()=>TradeSamplePolicyFloor.RequirePolicyFloor(policy),"floor rejects "+ResearchMath.Digest(policy)[..8]);
 Reject(()=>(protocol with{Samples=policy}).Validate(),"protocol rejects low floor");
 Reject(()=>TradeSamplePolicyFloor.Classify(policy,100,100,100,1),"classification rejects low floor");
 Reject(()=>TradeSamplePolicyFloor.RequirePolicyFloor(JsonSerializer.Deserialize<TradeSamplePolicy>(JsonSerializer.Serialize(policy))!),"JSON cannot bypass floor");
 var low=new ControlledResearchRequest(null!,protocol with{Samples=policy},null!,null!,null!,null!,null!,null!);
 var pipeline=new ControlledResearchPipeline(null!,clock);
 Reject(()=>pipeline.Require(low,null),"application rejects low floor");
 Reject(()=>pipeline.ExecutePortfolio(low,[],[],[]),"portfolio entry rejects low floor");
 Reject(()=>new ControlledResearchStore("unused").Execute(low,pipeline),"store rejects low floor before IO");
 var oos=new ControlledIndependentOos(null!,null!,clock);
 Reject(()=>oos.Freeze(low,null!,"weight",null!,null!),"selection and freeze reject low floor");
 Reject(()=>oos.Execute(low,null!,null!,null!,null!,()=>throw new Exception("must not unseal"),pipeline),"OOS rejects low floor before unseal");
}
protocol.Validate();Check(TradeSamplePolicyFloor.Classify(new(),100,11,12,1)=="INSUFFICIENT_TRADES","historical 11 of 20 remains insufficient");
Check(TradeSamplePolicyFloor.Classify(new(),100,20,5,.9m)=="COMPLETED_VALID","exact floor with actual sufficient samples");
Check(TradeSamplePolicyFloor.Classify(new(),0,0,0,1)=="COMPLETED_NO_TRADES","zero trading not valid");
Check(TradeSamplePolicyFloor.Classify(new(),100,20,5,.899m)=="INSUFFICIENT_COVERAGE","actual coverage gate");
Check(TradeSamplePolicyFloor.Classify(new(),100,20,5,1,failed:true)=="FAILED_EXECUTION","execution failure");
Check(TradeSamplePolicyFloor.Classify(new(),100,20,5,1,dataBlocked:true)=="BLOCKED_BY_DATA","data block");
var id=Guid.NewGuid();var digest=new string('A',64);
Reject(()=>ResearchGateVerifier.Verify("UNKNOWN",id,"Synthetic",digest,now,()=>true,[digest]),"unknown gate denied");
foreach(var code in ResearchGateVerifier.Required) {
 Check(ResearchGateVerifier.Verify(code,id,"Synthetic",digest,now,null,[]).Status=="BLOCKED","missing "+code);
 Check(ResearchGateVerifier.Verify(code,id,"Synthetic",digest,now,()=>false,[digest]).Status=="FAIL","failed "+code);
}
var gates=ResearchGateVerifier.Assemble(id,"Synthetic",digest,ResearchGateVerifier.Required.Select(c=>ResearchGateVerifier.Verify(c,id,"Synthetic",digest,now,()=>true,[digest])).ToArray());
ResearchGateVerifier.RequireEligible(gates,new(),"Synthetic");Check(true,"complete engineering receipts");
Reject(()=>ResearchGateVerifier.RequireEligible(gates,new(),"RealApproved"),"synthetic cannot qualify real research");
Reject(()=>ResearchGateVerifier.RequireEligible(gates with{SourceDigest="tamper"},new(),"Synthetic"),"gate identity tamper");
var dates=Enumerable.Range(0,520).Select(i=>new DateOnly(2020,1,1).AddDays(i)).ToArray();
HoldoutScope Scope(int start,int end)=>new(Guid.NewGuid(),"Synthetic","dataset","family","model",dates[start],dates[end],20,20,dates,
 dates.Select(d=>new HoldoutEvidencePoint("Fixture","Price","permanent-A",d,ResearchMath.Digest(new{d}))).ToArray());
var scope=Scope(30,155);var folder=Path.Combine(Path.GetTempPath(),"phase4w2-"+Guid.NewGuid().ToString("N"));
var registry=new GlobalHoldoutRegistry(folder,clock);var reservation=registry.Reserve(scope,()=>{});
foreach(var other in new[]{Scope(30,155),Scope(31,156),Scope(155,279),Scope(156,280),scope with{RunId=Guid.NewGuid(),DatasetSnapshotId="renamed"},scope with{RunId=Guid.NewGuid(),ResearchFamily="renamed"},scope with{RunId=Guid.NewGuid(),ModelIdentity="newweights"},scope with{RunId=Guid.NewGuid(),Lineage=scope.Lineage.Reverse().ToArray()}})
 Reject(()=>registry.Reserve(other,()=>{}),"overlap and alias rejected");
Check(registry.Reserve(Scope(230,355),()=>{}).Id!=reservation.Id,"separate contamination windows accepted");
Reject(()=>registry.Reserve(scope with{RunId=Guid.NewGuid(),Lineage=scope.Lineage.Select(p=>p with{Provider="repackaged",Dataset="renamed",PermanentInstrumentId="alias"}).ToArray()},()=>{}),"canonical raw content catches instrument alias repackaging");
Reject(()=>registry.Reserve(scope with{RunId=Guid.NewGuid(),Lineage=[]},()=>{}),"unknown lineage denied");
Reject(()=>registry.Reserve(Scope(1,126),()=>{}),"incomplete contamination calendar denied");
registry.BeginDisclosure(reservation);Reject(()=>registry.BeginDisclosure(reservation),"single disclosure");
registry.Record(reservation,"FAILED_CONSUMED","TEST_FAILURE");Reject(()=>registry.Reserve(scope with{RunId=Guid.NewGuid()},()=>{}),"failed holdout consumed");
var concurrentRoot=Path.Combine(folder,"concurrent");int won=0;
Parallel.For(0,4,_=>{try{new GlobalHoldoutRegistry(concurrentRoot,clock).Reserve(scope with{RunId=Guid.NewGuid()},()=>{});Interlocked.Increment(ref won);}catch(InvalidOperationException){}});
Check(won==1,"concurrent reservation one winner");
var processRoot=Path.Combine(folder,"processes");Directory.CreateDirectory(processRoot);File.WriteAllText(Path.Combine(processRoot,"scope.json"),JsonSerializer.Serialize(scope));
var children=Enumerable.Range(0,4).Select(_=>{
 var info=new ProcessStartInfo("dotnet"){UseShellExecute=false,CreateNoWindow=true};info.ArgumentList.Add(typeof(FixedClock).Assembly.Location);info.ArgumentList.Add("--reservation-child");info.ArgumentList.Add(processRoot);return Process.Start(info)!;
}).ToArray();
foreach(var child in children)child.WaitForExit();
Check(children.Count(p=>p.ExitCode==0)==1&&children.Count(p=>p.ExitCode==23)==3,"four independent processes atomically reserve one holdout");
var crashRoot=Path.Combine(folder,"crash");var crashRegistry=new GlobalHoldoutRegistry(crashRoot,clock);var intent=crashRegistry.Reserve(scope,()=>{});
File.Delete(Path.Combine(crashRoot,"reservation-"+intent.Id+".json"));
Reject(()=>crashRegistry.Reserve(scope with{RunId=Guid.NewGuid()},()=>{}),"durable intent consumes holdout after interrupted reservation");
using var key=RSA.Create(2048);var approved=new HashSet<string>();var revoked=new HashSet<string>();var bytes=Encoding.UTF8.GetBytes("approved fixture archive");
var trust=new TrustedResearchConfiguration("operator","IsolatedEngineering",new Dictionary<string,string>{{"review-key",key.ExportSubjectPublicKeyInfoPem()}},revoked,approved);
var authority=new ControlledResearchAuthority(()=>trust,_=>bytes,clock);
IndependentResearchGrant Grant(string purpose,string payload,string evidence="Synthetic") {
 var g=new IndependentResearchGrant(Guid.NewGuid().ToString(),"reviewer","operator","IsolatedEngineering",purpose,evidence,payload,now.AddDays(-1),now.AddDays(1),"review-key","");
 g=g with{Signature=Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(ResearchMath.Digest(g)),HashAlgorithmName.SHA256,RSASignaturePadding.Pss))};approved.Add(ResearchMath.Digest(g));return g;
}
var grant=Grant("DATASET",digest);Check(authority.Require(grant,"DATASET","Synthetic",digest).Reviewer=="reviewer","pinned signed independent grant accepted");
foreach(var bad in new[]{grant with{Reviewer="operator"},grant with{ExpiresAt=now},grant with{PayloadDigest="different"},grant with{Environment="Production"},grant with{EvidenceClass="RealApproved"},grant with{Signature="fake"}})
 Reject(()=>authority.Require(bad,"DATASET","Synthetic",digest),"mutated grant denied");
revoked.Add(grant.Id);Reject(()=>authority.Require(grant,"DATASET","Synthetic",digest),"live revocation");revoked.Remove(grant.Id);
Reject(()=>authority.Require(grant,"OOS_EXECUTION","Synthetic",digest),"grant purpose cannot expand");
Reject(()=>authority.Require(grant,"DATASET","RealApproved",digest),"fixture grant cannot approve real data");
var limitations=new ResearchModelLimitations();Check(!limitations.BrokerFillValidated&&!limitations.IntradayOrderBookValidated&&!limitations.GuaranteedExecution&&!limitations.FullCovarianceValidated&&!limitations.CrossAssetCovarianceOptimization,"daily OHLCV and diagonal approximation disclosed");
if(args.Contains("--integration"))Integration.Run(Check,Reject);
Console.WriteLine($"PASS {count} checks; FAIL 0; SKIP 0; elapsed {started.Elapsed.TotalSeconds:F3}s");
return 0;
sealed class FixedClock(DateTimeOffset now):TimeProvider {public DateTimeOffset Now {get;set;}=now;public override DateTimeOffset GetUtcNow()=>Now;}
