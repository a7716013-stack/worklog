# Rollback plan

Legacy remains the runtime default; CandidatePrimary denies, research feature stays disabled, production scheduler stays Disabled. To stop the local preview, stop only the process started by Start-WorkJournal322Phase4T.ps1. Relaunch the preserved 3.3.1 package with Start-WorkJournal3310.ps1 when needed. Phase 4T has its own WorkJournal_LocalGuest_322_Phase4T database and WorkJournal.LocalGuest.322.Phase4T cookie/data-protection application; the old 331 DB/cookie is untouched. Do not restore or delete the ordinary WorkJournal database.

No new DB migration or economic behavior means no production data rollback is required. If removing Phase 4T code, restore only its branch/package; do not overwrite user changes or older immutable snapshots. Optional comparison metadata is additive and null/absent-compatible. Never reuse this lower numeric delivery version as proof of release chronology: use phase plus exact commit SHA. Historical 3.2.2 launchers/reports remain intact. No existing PR merge, tag, Release or deployment is part of this task.

Formal product/rollback acceptance remains blocked pending independent production evidence; successful local rollback/default tests are not that evidence.
