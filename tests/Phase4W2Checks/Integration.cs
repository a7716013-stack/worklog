using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WorkJournal.Application.Research;
using WorkJournal.Domain.Research;
using WorkJournal.Web.Models;
using WorkJournal.Web.Services.Research;

static class Integration
{
    public static void Run(Action<bool,string> check,Action<Action,string> reject)
    {
        Console.WriteLine("INFO constructing isolated signed synthetic integration fixture");
        var now=new DateTimeOffset(2026,12,12,0,0,0,TimeSpan.Zero);var clock=new FixedClock(now);
        var original=Scenario.Create() with{CodeCommitSha=Environment.GetEnvironmentVariable("EXPECTED_SHA")??new string('a',40)};
        original=original with{Observations=original.Observations.Select(o=>o with{Components=Enumerable.Repeat((decimal?)((Array.IndexOf(original.Sessions,o.Date)/3+int.Parse(o.Instrument))%12+1)/13m,6).ToArray()}).ToArray()};
        var plan=ModelWalkForward.Partition(original.Protocol,original.Sessions);var last=plan.Folds.Max(f=>f.Validation.End);
        var input=original with {ApprovalIds=["engineering-only"],Bars=original.Bars.Where(b=>b.Date<=last).ToArray(),
            Observations=original.Observations.Where(o=>o.Date<=last).Select(o=>o.LabelEnd>last?o with{Outcome=null}:o).ToArray(),
            Benchmark=original.Benchmark.Where(b=>b.Date<=last).ToArray(),Searches=original.Searches.Select(s=>s with{Method="FixedBaseline"}).ToArray(),
            Strategy=original.Strategy with{TopN=5,RebalanceSessions=1,Threshold=45}};
        var protocol=new HardeningProtocol("Phase4W2-Engineering-v1",now.AddMinutes(-2),now.AddMinutes(1),new(),new(),new(),new(Replications:2),[1]);
        using var key=RSA.Create(2048);var approved=new HashSet<string>();var revoked=new HashSet<string>();
        var archives=new Dictionary<string,byte[]>();var sources=new List<HistoricalSourceRow>();var execution=new List<ExecutionMetadataEvidence>();
        DateTimeOffset At(DateOnly date)=>new(date.ToDateTime(new TimeOnly(18,0)),TimeSpan.Zero);
        foreach(var bar in input.Bars) {
            var raw=JsonSerializer.SerializeToUtf8Bytes(bar);var hash=Convert.ToHexString(SHA256.HashData(raw));archives[hash]=raw;
            var source=new HistoricalSourceRow("IsolatedFixture","Price","https://example.invalid/engineering",bar.Instrument,bar.Date,At(bar.Date),At(bar.Date),At(bar.Date),At(bar.Date),
                "fixture-v1",hash,hash,"FixtureSchema-v1",new string('c',64),"engineering-only",input.UniverseSnapshotId,input.BenchmarkSnapshotId,"FixtureCalendar-v1","Raw",input.CodeCommitSha,ResearchMath.Digest(bar));
            sources.Add(source);execution.Add(new(source,bar,Math.Max(bar.Open!.Value,bar.Close!.Value)+1,Math.Min(bar.Open.Value,bar.Close.Value)-1,input.Costs.LotSize,"FixtureRules-v1",true,true,true,true));
        }
        var evidence=new HistoricalResearchEvidence(sources.ToArray(),execution.ToArray(),input.Bars.Select(b=>b.Instrument).Distinct().Select(id=>
            new HistoricalUniverseMember(id,id,input.Sessions[0],input.Sessions[^1],At(input.Sessions[0]).AddDays(-1),sources[0].RawContentDigest)).ToArray(),[],
            input.Bars.Select(b=>b.Instrument).Distinct().Select(id=>new InstrumentSector(id,"sector-"+id,input.Sessions[0],input.Sessions[^1],At(input.Sessions[0]).AddDays(-1))).ToArray(),"FixtureCalendar-v1","");
        HistoricalResearchEvidence Supplement(HistoricalResearchEvidence value,ModelResearchInput identity) {
            var all=value.Sources.ToList();var members=new List<HistoricalUniverseMember>();var benchmark=new List<HistoricalBenchmarkEvidence>();
            foreach(var member in value.Universe) {
                var payload=new{member.PermanentInstrumentId,member.SourceSymbol,member.From,member.To,member.AvailableAt};var raw=JsonSerializer.SerializeToUtf8Bytes(payload);
                var hash=Convert.ToHexString(SHA256.HashData(raw));archives[hash]=raw;members.Add(member with{ArchiveDigest=hash});
                all.Add(sources[0] with{Dataset="Universe",PermanentInstrumentId=member.PermanentInstrumentId,TradeDate=member.From,PublishedAt=member.AvailableAt,AvailableAt=member.AvailableAt,
                    CapturedAt=member.AvailableAt,DecisionCutoff=member.AvailableAt,ArchiveId=hash,RawContentDigest=hash,PayloadDigest=ResearchMath.Digest(payload)});
            }
            foreach(var b in identity.Benchmark) {
                var raw=JsonSerializer.SerializeToUtf8Bytes(b);var hash=Convert.ToHexString(SHA256.HashData(raw));archives[hash]=raw;
                var source=sources[0] with{Dataset="Benchmark",PermanentInstrumentId="benchmark",TradeDate=b.Date,PublishedAt=At(b.Date),AvailableAt=At(b.Date),CapturedAt=At(b.Date),DecisionCutoff=At(b.Date),
                    ArchiveId=hash,RawContentDigest=hash,PayloadDigest=ResearchMath.Digest(b)};all.Add(source);benchmark.Add(new(b,source));
            }
            value=value with{Sources=all.ToArray(),Universe=members.ToArray(),Benchmark=benchmark.ToArray(),Digest=""};return value with{Digest=ResearchMath.Digest(value)};
        }
        evidence=Supplement(evidence,input);
        var legacy=new List<ApprovedLegacyObservation>();var indexed=input.Bars.GroupBy(b=>b.Instrument).ToDictionary(g=>g.Key,g=>g.OrderBy(b=>b.Date).ToArray());
        foreach(var row in input.Observations.Where(o=>plan.Folds.Any(f=>o.Date>=f.Validation.Start&&o.Date<=f.Validation.End))) {
            var bars=indexed[row.Instrument].Where(b=>b.Date<=row.Date).TakeLast(70).ToArray();var bar=bars[^1];
            var history=new RadarHistory(bars.Select(b=>new SwingBar(b.Date,b.Open,b.Close+1,b.Close-1,b.Close,b.Volume)).ToArray(),
                bars.Select(b=>new SwingFlow(b.Date,100,50,20)).ToArray(),10,row.Date.AddMonths(-1));
            legacy.Add(new(row.Instrument,row.AvailableAt,row.AvailableAt,new(new(row.Instrument,"Engineering fixture","TWSE",false),row.Date,bar.Close!.Value,.1m,bar.Volume),history,
                [new(row.Instrument,"Synthetic published event","營收",row.AvailableAt,"Fixture","https://example.invalid/fixture","Unknown","Engineering only")],ResearchMath.Digest(bar)));
        }
        var trust=new TrustedResearchConfiguration("operator","IsolatedEngineering",new Dictionary<string,string>{{"key",key.ExportSubjectPublicKeyInfoPem()}},revoked,approved);
        var authority=new ControlledResearchAuthority(()=>trust,id=>archives[id],clock);
        IndependentResearchGrant Grant(string purpose,string payload,string evidenceClass="Synthetic") {
            var value=new IndependentResearchGrant(Guid.NewGuid().ToString(),"independent-fixture-reviewer","operator","IsolatedEngineering",purpose,evidenceClass,payload,now.AddDays(-1),now.AddDays(1),"key","");
            value=value with{Signature=Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(ResearchMath.Digest(value)),HashAlgorithmName.SHA256,RSASignaturePadding.Pss))};approved.Add(ResearchMath.Digest(value));return value;
        }
        var root=Path.Combine(Path.GetTempPath(),"phase4w2-integration-"+Guid.NewGuid().ToString("N"));
        var registry=new GlobalHoldoutRegistry(Path.Combine(root,"holdouts"),clock);
        var calendar=input.Sessions.Concat(Enumerable.Range(1,80).Select(i=>input.Sessions[^1].AddDays(i)).Where(d=>d.DayOfWeek is not(DayOfWeek.Saturday or DayOfWeek.Sunday))).ToArray();
        var allBars=original.Bars.ToDictionary(b=>(b.Date,b.Instrument));
        var scope=new HoldoutScope(input.RunId,"Synthetic",input.DatasetSnapshotId,"4W2Engineering","fixture",plan.IndependentOos!.Start,plan.IndependentOos.End,20,20,calendar,
            calendar.SelectMany(d=>indexed.Keys.Select(id=>new HoldoutEvidencePoint("IsolatedFixture","Price",id,d,allBars.TryGetValue((d,id),out var b)?ResearchMath.Digest(b):ResearchMath.Digest(new{d,id})))).ToArray());
        var holdoutGrant=Grant("HOLDOUT",ResearchMath.Digest(scope));var reservation=registry.Reserve(scope,()=>authority.Require(holdoutGrant,"HOLDOUT","Synthetic",ResearchMath.Digest(scope)));
        clock.Now=now.AddMinutes(2);
        var request=new ControlledResearchRequest(input,protocol,evidence,Grant("DATASET",ResearchMath.Digest(new{Input=input,Protocol=protocol,evidence.Digest})),
            Grant("EXECUTION_METADATA",ResearchMath.Digest(evidence.Execution)),Grant("CORPORATE_ACTION",ResearchMath.Digest(evidence.CorporateActions)),
            ControlledLegacyAdapter.Calculate(legacy.ToArray()),Grant("LEGACY_INPUT",ResearchMath.Digest(legacy.ToArray())))
            {LegacyObservations=legacy.ToArray(),Holdout=reservation,HoldoutGrant=holdoutGrant};
        var pipeline=new ControlledResearchPipeline(authority,clock,registry);
        pipeline.Require(request,null);check(true,"approved synthetic fixture traverses current grants archive PIT and actual legacy calculators");
        var realAdapterFixture=request with{Input=request.Input with{EvidenceClass="RealApproved"},CorporateActionGrant=Grant("CORPORATE_ACTION",ResearchMath.Digest(evidence.CorporateActions),"RealApproved")};
        var realArchive=new ApprovedCorporateActionAdapter(authority).Adapt(realAdapterFixture);CorporateActionValidation.Require(realArchive);
        check(realArchive.EvidenceClass=="RealApproved","isolated adapter contract preserves approved identity without relabeling synthetic");
        reject(()=>CorporateActionValidation.Require(JsonSerializer.Deserialize<CorporateActionArchive>(JsonSerializer.Serialize(realArchive))!),"RealApproved JSON cannot manufacture transient corporate action capability");
        reject(()=>pipeline.Require(realAdapterFixture,null),"adapter test capability cannot bypass real component authorization");
        reject(()=>pipeline.Develop(request with{Holdout=null}),"development requires prior seal");
        reject(()=>pipeline.Develop(request with{Protocol=protocol with{Samples=new(MinimumClosedCycles:1)}}),"development cannot lower sample floor");
        var invalid=evidence with{Execution=evidence.Execution.Skip(1).ToArray(),Digest=""};invalid=invalid with{Digest=ResearchMath.Digest(invalid)};
        reject(()=>HistoricalExecutionValidator.Require(invalid,input),"missing execution row denied");
        var late=evidence.Sources[0] with{AvailableAt=evidence.Sources[0].DecisionCutoff.AddSeconds(1)};
        invalid=evidence with{Sources=[late,..evidence.Sources.Skip(1)],Digest=""};invalid=invalid with{Digest=ResearchMath.Digest(invalid)};
        reject(()=>HistoricalExecutionValidator.Require(invalid,input),"late availability denied");
        invalid=evidence with{Benchmark=[],Digest=""};invalid=invalid with{Digest=ResearchMath.Digest(invalid)};
        reject(()=>HistoricalExecutionValidator.Require(invalid,input),"benchmark source lineage required");
        invalid=evidence with{Universe=evidence.Universe.Select(m=>m with{ArchiveDigest=new string('e',64)}).ToArray(),Digest=""};invalid=invalid with{Digest=ResearchMath.Digest(invalid)};
        reject(()=>HistoricalExecutionValidator.Require(invalid,input),"historical universe raw lineage required");
        var store=new ControlledResearchStore(Path.Combine(root,"runs"));
        Console.WriteLine("INFO executing controlled V2 development and unchanged legacy comparisons");
        var report=store.Execute(request,pipeline);
        check(report.Development.Folds.Length>=4&&report.Gates.Count>0&&report.Gates.Values.All(g=>g.Gates.Length==12),"four folds and twelve evidence gates per candidate executed");
        check(report.Comparison.Any(c=>c.Model=="LegacySwingStrategy7")&&report.Comparison.Any(c=>c.Model=="LegacyRadar"),"all original calculators compared");
        check(report.CandidatePrimary=="DENIED_NOT_PROMOTED"&&report.Phase5=="LOCKED"&&report.EvidenceClass=="Synthetic","engineering report cannot promote or claim real evidence");
        check(report.Gates.Values.All(g=>g.Gates.All(x=>x.Status=="PASS"))&&report.Robust.Weights.All(w=>w.ValidTradeFolds>=4),"sufficient rotating engineering samples pass all actual gates");
        Console.WriteLine("INFO replaying immutable controlled development");
        check(store.Replay(input.RunId,pipeline).Digest==report.Digest,"canonical input gates ledger statistics replay deterministically");
        var oosInput=input with{Bars=original.Bars.Where(b=>b.Date>=plan.IndependentOos.Start).ToArray(),
            Observations=original.Observations.Where(o=>o.Date>=plan.IndependentOos.Start).ToArray(),Benchmark=original.Benchmark.Where(b=>b.Date>=plan.IndependentOos.Start).ToArray()};
        var oosSources=new List<HistoricalSourceRow>();var oosExecution=new List<ExecutionMetadataEvidence>();
        foreach(var bar in oosInput.Bars) {
            var raw=JsonSerializer.SerializeToUtf8Bytes(bar);var hash=Convert.ToHexString(SHA256.HashData(raw));archives[hash]=raw;
            var source=sources[0] with{PermanentInstrumentId=bar.Instrument,TradeDate=bar.Date,PublishedAt=At(bar.Date),AvailableAt=At(bar.Date),CapturedAt=At(bar.Date),DecisionCutoff=At(bar.Date),ArchiveId=hash,RawContentDigest=hash,PayloadDigest=ResearchMath.Digest(bar)};
            oosSources.Add(source);oosExecution.Add(new(source,bar,Math.Max(bar.Open!.Value,bar.Close!.Value)+1,Math.Min(bar.Open.Value,bar.Close.Value)-1,input.Costs.LotSize,"FixtureRules-v1",true,true,true,true));
        }
        var oosEvidence=Supplement(evidence with{Sources=oosSources.ToArray(),Execution=oosExecution.ToArray(),Digest=""},oosInput);
        var oosRequest=request with{Input=oosInput,Evidence=oosEvidence,DatasetGrant=Grant("DATASET",ResearchMath.Digest(new{Input=oosInput,Protocol=protocol,oosEvidence.Digest})),ExecutionGrant=Grant("EXECUTION_METADATA",ResearchMath.Digest(oosEvidence.Execution))};
        var weight=report.Robust.Weights.Single().WeightSetId;
        var review=Grant("MODEL_FREEZE",ResearchMath.Digest(new{Development=report.Digest,weightId=weight,Policy=protocol.Digest,Reservation=reservation.Digest}));
        var oos=new ControlledIndependentOos(authority,registry,clock);var frozen=oos.Freeze(request,report,weight,reservation,review);
        int disclosed=0;ControlledResearchRequest Unseal(){disclosed++;return oosRequest;}
        reject(()=>oos.Execute(request,report,frozen,reservation,review,Unseal,pipeline),"freeze review cannot substitute execution consent");check(disclosed==0,"rejected consent never opens sealed data");
        var consent=Grant("OOS_EXECUTION",frozen.Digest);var result=oos.Execute(request,report,frozen,reservation,consent,Unseal,pipeline);
        check(result.Status=="COMPLETED_REVIEW_REQUIRED"&&result.Portfolio.ClosedCycles>=20&&result.CandidatePrimary=="DENIED_NOT_PROMOTED","independent engineering OOS V2 sufficient samples remains review only");
        check(registry.State(reservation).Result?.Digest==result.Digest,"immutable OOS result digest readable");
        reject(()=>oos.Execute(request,report,frozen,reservation,consent,Unseal,pipeline),"successful OOS cannot be repeated");check(disclosed==1,"OOS unseal callback executes exactly once");
        revoked.Add(request.DatasetGrant.Id);reject(()=>store.Replay(input.RunId,pipeline),"replay revalidates current revocation");revoked.Clear();
        reject(()=>store.Execute(request,pipeline),"completed run cannot be overwritten");
        var file=Path.Combine(root,"runs",input.RunId.ToString("N"),"report.json");File.AppendAllText(file," ");
        reject(()=>store.Read(input.RunId),"immutable manifest catches byte tampering");
        Console.WriteLine("INFO engineering output "+root);
    }
}
