# Rollback

Redeploy verified v3.3.4 commit39f7df71f77ff2818484c386245fc7046f157264 package artifacts/worklog-3.3.4-azure.zip through the existing guarded Azure release workflow; confirm health version3.3.4 and matching SHA. No production database migrations or trading/model configuration changes are included. Preserve immutable research directories and335 guest database for audit. Locally stop only the confirmed5214 WorkJournal process, use Start-WorkJournal3340.ps1 and its separate334 database/cookie. Do not copy guest identities between versions.
