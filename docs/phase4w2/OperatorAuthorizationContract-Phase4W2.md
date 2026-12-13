# OperatorAuthorizationContract — Phase 4W.2

Implementation identity: `37c7baf8f3d47761e16b45c07a3b86de7829b2af`. Generated 2026-12-13T14:20:31.396176+00:00.

TrustedResearchOperator loads WORKLOG_RESEARCH_TRUST from the host environment, not a request argument. Settings pin reviewer public keys, approved grant digests, revocations, operator, isolated environment, archive roots, component authority, global holdout root and separate sealed OOS inputs. RSA-SHA256/PSS grants bind purpose, evidence class, payload, reviewer, operator and validity. Operator equals reviewer is denied. A JSON RealApproved label cannot grant access.

CLI: --phase4w2-reserve <scope> <review> <receipt>; --phase4w2-run <request> <root>; --phase4w2-replay <root> <run-id>; --phase4w2-freeze <root> <run-id> <weight-id> <review> <receipt>; --phase4w2-oos <root> <freeze> <consent>. Thirty-minute timeout and cancellation preserve failed evidence. Global reservation root is host configuration, not the output folder. No HTTP grants or execution endpoints exist. Actual grant provisioning is NOT_RUN.
