# APIContractChange — Phase 4W.2

Implementation identity: `UNCOMMITTED_WORKING_TREE`. Generated 2026-12-13T14:09:34.203897+00:00.

Existing /api/v1/research/model-runs gains six GET resources: {id}/controlled-readiness, source-lineage, rights-evaluation, real-baseline, trade-sample-validity, holdout-governance. Typed DTOs expose evidence class, counts, digests, status and model limitations. List responses use existing PageDto/PageQuery (maximum 200); unknown IDs 404; malformed input 400; corrupt storage sanitized 503 ProblemDetails. ApiAuthorityAdmin and ReadPolicy apply; all responses no-store. Ordinary guests receive 403 and anonymous clients 401. No provider download, approval, calibration or execution write is exposed. OpenAPI is generated from actual controllers. The existing 8+9 UI tabs remain and six readiness views consume the new endpoints.
