# Gachnang.Core.Analyzers

_Why each analyzer rule exists - what breaks when you ignore it._

Three rules are implemented in `Rules/`, all `Usage` / `Warning`, tracked in `AnalyzerReleases.Shipped.md` for release
1.0. The id groups are fixed by `RuleIdentifiers` and the release file: `GA001XXX` Common, `GA002XXX` Domain,
`GA003XXX` Persistence, `GA004XXX` Application, `GA005XXX` Api, `GA006XXX` ApiClient - pick the group of the layer the
rule belongs to, even when that group has no rule yet.

## Rules

### GA001001

**Primary constructors should not be used on class**

In general, to use a function you should understand its intended usage. In [langversion
csharp-9](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-9) we got [
records](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) to create structs in a
fast and easy way.
The community requested to have the same functionality for classes, this is the reason why we got in [langversion
csharp-12](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-12) the new [Primary
Constructors](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/instance-constructors#primary-constructors).
The usage of records and classes with primary constructors is to encapsulating data.

By using a class to encapsulating data, you lose speed and memory:
The reason is that the class is a reference type and the data is stored in the heap, while structs can be stored in the
stack.
For only encapsulating data you should use records.

In case you use the primary constructors for not intended purposes, there are even more reasons why you should not use
them:

- Lack of access-modifier
  Properties are always public, making them private or protected is not possible.
- Lack of readonly modifier
  Properties are always writeable which could lead to unwanted changes.
- Breaking of parameter/field naming convention
  Naming of method parameters, private properties and public properties are different to identify the scope of the
  variable. This gets lost by using primary constructors.
- Code-Documentation on the field or class itself is not possible
  The documentation of the field is not possible, because the field is not declared in the class, but in the primary
  constructor. The documentation only applies to the parameter of the constructor.
  Also the class has only one description, which is the description of the primary constructor, so the class itself
  loses its description.

### GA001002

**Results should always be checked if it is a failure or success**

When using the Result pattern, it is important to always check if the result is a success or a failure.
Without the Result pattern, you would use exceptions to handle errors: Not handling the result is like a empty catch-block.

### GA003001

**The use of GetMaxConcurrencyToken with entities of type ISoftDelete should disable the DatabaseFilterForSoftDelete**

The Extension "QueryableExtensions.GetMaxConcurrencyTokenAsync" is used to get the maximum concurrency token of a table, allowing to detect changes in the data.
While some database filters like IDatabaseFilterForOwnedByTenant and IDatabaseFilterForOwnedByUser help distinguishing the right set of data, the IDatabaseFilterForSoftDelete does quite the opposite.
If the IDatabaseFilterForSoftDelete is enabled, the GetMaxConcurrencyTokenAsync will only return the maximum concurrency token of the non-deleted data, resulting in a cache mismatch because an entity got deleted.

### GA004001

**Not implemented.** The id is declared in `AnalyzerReleases.Shipped.md` and referenced by `CODE-STYLE.md`,
`AGENTS.md` and `README.md`, but there is no analyzer for it: `RuleIdentifiers` has no `Application` group and
`Rules/` contains no matching `DiagnosticAnalyzer`. Nothing reports it, so the rule below is a convention enforced by
review only. Either implement it or drop the id from the shipped release - leaving it shipped claims a mechanical check
that does not run.

**The Validation of the ConcurrencyToken should be done before saving of the Entity**

When using optimistic concurrency control, it is important to validate the concurrency token before saving an entity to ensure that no other changes have been made to the entity since it was last read.
Because we want to use Result-Pattern, we can't use the built-in concurrency control of Entity Framework Core, because it will throw a DbUpdateConcurrencyException after the SaveChangesAsync method is called.
Because we want to return a 409 Conflict, we can't use Validators like FluentValidation, because they will return a 400 Bad Request.
Therefore, we need to validate the concurrency token manually before saving the entity and return the appropriate problem.

This is what `ShortUrlService.UpdateAsync` does today, and why `CONVENTION.md` describes the pattern by hand rather than
pointing at a diagnostic.
