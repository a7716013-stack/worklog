# Corporate action archive contract

CorporateActionRecord preserves instrument/action identity, announcement/effective/record/payment dates, PublishedAt, AvailableAt, revision/raw/permission digests and raw-price basis. Supported types: CashDividend, StockDividend, StockSplit, CapitalReduction, Suspension, Delisting, IdentityChange. Records are digest-validated; knowledge must precede effective/entitlement dates.

Synthetic accounting tests cover cash entitlement versus payment, stock entitlement basis including sale before payment, split quantities/cost, capital return, suspension/delisting blocks and identity remapping. The record-date convention is beginning-of-session holdings and is explicitly a research assumption, not a jurisdictional entitlement claim. Fractional or overlapping unpaid stock actions require independent metadata and fail closed.

ICorporateActionSource is the application contract. BlockedRealCorporateActionSource refuses all real-source reads until independent scoped acquisition/storage/research rights and a verified archive adapter exist. The development archive contains zero actions; this is not evidence that real instruments had no actions. Tests provide synthetic events separately. No provider data was inferred or downloaded.

