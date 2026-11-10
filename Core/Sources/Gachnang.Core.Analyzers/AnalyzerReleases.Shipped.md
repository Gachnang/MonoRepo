; Shipped analyzer releases
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

## Release 1.0

### New Rules

 Rule ID    | Category | Severity | Notes
------------|----------|----------|--------------------------------------------------
; GA001XXX    | Group    |          | - Common
 GA001001     | Usage    | Warning  | Primary constructors should not be used on class
 GA001002     | Usage    | Warning  | Results should always be checked if it is a failure or success
; GA002XXX    | Group    |          | - Domain
; GA003XXX    | Group    |          | - Persistence
 GA003001     | Usage    | Warning  | The use of GetMaxConcurrencyToken with entities of type ISoftDelete should disable the DatabaseFilterForSoftDelete
; GA004XXX    | Group    |          | - Application
 GA004001     | Usage    | Warning  | The Validation of the ConcurrencyToken should be done before saving of the Entity
; GA005XXX    | Group    |          | - Api
; GA006XXX    | Group    |          | - ApiClient
