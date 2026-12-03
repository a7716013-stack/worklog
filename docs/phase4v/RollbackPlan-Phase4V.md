# Rollback

Retain the previously verified 3.3.3 package and main commit 39d31f3337c56294f8c8fed002185a7716caada5. A production rollback uses that exact CI-passed package and verifies public health version/SHA; it does not modify research approvals, production data, trading rules or v1 formulas. No schema migration is introduced by Phase 4V.

Locally stop only the process confirmed to serve port 5214 and use Start-WorkJournal3330.ps1. Keep the 334 database and immutable evidence for audit; do not copy 334 visitors into 333 or production. Normal daily entry remains Start-WorkJournal.ps1 pointing to 334 after successful delivery. Disable research projection by pointing Research4V:Root to an empty isolated directory when necessary; do not mutate completed evidence.
