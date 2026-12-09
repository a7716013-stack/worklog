# Rollback

Redeploy the verified v3.3.5 package at SHA70128f70394236f44545eaf3ed3ca4ed2c45ec0e using the guarded Azure deployment workflow and verify health version/SHA. Preserve the 3.3.6 derived research evidence separately for audit. No production migration, provider acquisition or scoring-model switch accompanies this release.

Locally stop only the confirmed WorkJournal process on5214 and run Start-WorkJournal3350.ps1 with its separate335 DB/cookie. Do not copy identities or rewrite old research archives. The336 launcher remains available for investigation. Release requires successful same-SHA CI, package hash checks, temporary deployment-rule cleanup and post-deploy smoke verification.

