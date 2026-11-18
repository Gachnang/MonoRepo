# DOC-STYLE.md

The style of every `.md` file in this repository: how markdown is written, what belongs in which document, how a `README.md` is structured, and how the set of documents is kept current.
Read it before filling or extending documentation.

## Markdown

Documentation is written in markdown in `.md` files. Markdown is the only supported markup; use what it provides instead of HTML.

- Use `#` for headings, `##` for subheadings, `###` for sub-subheadings. Do not skip a level.
  Root documents and every `README.md` have exactly one `#`, the title, and start their sections at `##`.
  - Heading text is a keyword-searchable noun phrase, sentence-cased ("Tables and relationships", not "Tables and Relationships"), with no trailing punctuation.
  - Write a new heading without `&`, backticks or angle brackets - they end up in its anchor; an existing heading with them stays as it is, since its anchor is already linked.
- Once written, a heading is an anchor other files link to: renaming it means fixing every link that points at it (`git grep -n '#<old-anchor>' -- '*.md'`). Prefer adding a heading over rewording one.
- Use `**` for bold, `_` for italic, `~~` for strikethrough. 
- Use `-` for unordered and `1.` for ordered lists, sub-bullets indented by two spaces (Depth times two for deeper)
  - One point per bullet: an item that needs three sentences is a topic, give it its own heading.
- Use code blocks for code, fenced with a language from this closed list: `csharp` (never `c#`), `powershell`, `bash`, `json`, `xml`, `yaml`, `http`, `markdown`, `text`. A fence without a language is a defect.
- Inline code in backticks for identifiers, file and folder paths, config keys, ports, env variables, HTTP methods, literals and command names: `AddGachnangCoreApi`, `appsettings.json`, `8020`, `DbContextMigrationOption:MigrateOnStartup`.
- Use links in markdown format: `[text](url)`. You MUST NOT use `[text][reference]` with the reference at the bottom of the file.
  - Link anything useful to the reader - types, methods, files, folders, other READMEs - especially when the target is not in the same file.
  - Repository files are linked with a relative path from the file you are writing. A relative link MUST resolve: a link to a moved or deleted file is a defect.
  - External links point at the canonical source (the library's docs, not a blog post about it).
- Use tables for structured data, not lists or paragraphs.
  - A header row and a `| --- |` separator on every table.
  - One fact per cell, a cell holds a phrase, not a paragraph.
- A paragraph, a list item and a table row occupy exactly one physical line. Breaking text at 80, 100 or 120 columns is forbidden, however long the line gets - line length is not a concern. Markdown renders a single newline as a space: a break inside a sentence changes nothing on the page, but splits the text for anyone reading the raw file and splits every later diff of that paragraph.
  - The line breaks inside a fenced code block are the code's own and stay as written.
  - A real break in the output is a new paragraph or a new list item, never two trailing spaces or `<br>`.
  - Documents written before this rule are wrapped: reflow the lines you edit, do not reflow a whole file as a side effect of an edit.
- One blank line between paragraphs; no trailing whitespace; file ends with a newline.
- No screenshots or images: describe a layout, pipeline or screen in words, a list or a table.

## Writing style

- *Terse*: Omit needless words. Lead with the answer or the link.
- *Direct*: Instructions in the imperative ("Register the client with `AddGachnangCoreApiClient()`"); facts in the present indicative ("The gateway routes by audience").
  No filler such as "In order to...", "It should be noted that...", and no first-person narration of decisions ("we need to", "let's") - state the rule and its reason.
- *Expert-to-expert*: Skip basic explanations; assume reader competence. Do not explain what a source generator, a reverse proxy or EF Core is - say what ours does.
- *Scannable*: Use headings, lists, and code blocks. A reader should find what they need in under 30 seconds.
- *Searchable*: Use clear, descriptive headings and keywords. Link to related content instead of repeating it.
  Avoid synonyms for a term another document already fixed - pick the domain word and use it everywhere.
- *Accurate*: Verify every command, link, path and type name against the code before writing. Write from the code you just read, never from how such a project is usually built.
- *Consistent*: Use a consistent style and voice throughout the documentation; match the neighbouring documents.
- *English, Swiss spelling*: (no `ß`; `ae/oe/ue` only inside an existing name or identifier).
- *Avoid tutorial-style prose*: redundant context and narrative about the design history. When in doubt, write less.
  A reason belongs in the document only when the reader would otherwise undo the decision.

## Requirement keywords

"MUST", "MUST NOT", "SHOULD", "MAY" and their synonyms mean what [AGENTS.md - Requirement keywords](AGENTS.md#requirement-keywords) defines for the whole repository.
Use them in all documentation according to those definitions, especially when describing how to use a project or library, how to use or implement something.

- In this file and in [CODE-STYLE.md](CODE-STYLE.md) the imperative IS the requirement: "Use tables for structured data" is a MUST.
  Write the keyword out where a sentence mixes rule and description, or where the rule is a SHOULD or a MAY.
- In a project `README.md` rules and description share a page, so there a rule MUST carry its keyword; a bare sentence there describes behaviour.
- If a documented rule and the code disagree, both are wrong until someone decides:
  fix the document, or file the defect in that project's `## TODOs` as a `- [ ]` item.

## Document structure

### Root documents

Uppercase name at the repository root (`AGENTS.md`, `CODE-STYLE.md`, `CONVENTION.md`, `DOC-STYLE.md`), `# ` title equal to the file name, then one or two sentences saying what the file governs and where its neighbours end - they route to each other.

### A README.md

One `README.md` per leaf project folder. An aggregate folder - `Modules/<Module>/`, `Orchestrations/` - carries one README for everything below it on purpose; its layer projects get none.

```markdown
# <Name>

_<Tagline: one line, at most 120 characters, what this is.>_

<Body: two to five sentences saying what it does, who uses it, and the one thing a consumer must not get wrong.>

## <Topic sections, one concern each>

## TODOs

<Optional: open product work and known limits found while documenting. Not doc work.>
```

- The tagline belongs to the project; the "What it answers" cells of [README.md](README.md#documentation) and [AGENTS.md](AGENTS.md#module-and-project-documentation) are index locators pointing at it. No wording sync is required:
  the link is the contract, so an index row MUST stay a locator, never a second source of fact.
- `Modules/*`, `Servers/*`, `Clients/*` and `Orchestrations/` READMEs start with `## Introduction` (what the thing is for, in the domain); `Core/*` READMEs go straight to their topic sections (`## How to use`, `## Contents`).
- Section order: what it is for, how to use it, the details that change how you use it, `Configuration`, `TODOs`.
- Cover what a consumer must know, nothing more: purpose, entry points (`Program.cs`, `ServiceRegistration*.cs`), public types, routes and ports, config keys, tables, and known limits.
  Behaviour a caller can observe is documentation; how a method achieves it is not.
- `## TODOs` holds `- [ ]` items: open product work and known limits found. Documentation gaps never go there - they are inline `TODO:` lines, see [Keeping the documentation current](#keeping-the-documentation-current).
- A module `README.md` covers all its layer projects (`Domain`, `Application`, `Api`, `Application.Contract.*`) on purpose - one document per module, not per sub-project.
- Length is a symptom, not a target: a `README.md` past ~200 lines repeats another document or covers two topics.
  Cut the duplication into a link, move what applies to more than one project to [CONVENTION.md](CONVENTION.md).
  Never add a second `.md` beside a `README.md`; a folder that truly needs one MUST link it from that README's first lines.

## Keeping the documentation current

The binding rules are [AGENTS.md - Keep the documentation current](AGENTS.md#keep-the-documentation-current) - it wins over this table. The table is the document-side view: which file you open for which change.

| Change | Documents to update in the same change |
| --- | --- |
| New project, module, server or client | Its own `README.md`; its entry in [README.md](README.md) and in [AGENTS.md](AGENTS.md#module-and-project-documentation); its row in the maintenance map below, and drop it from [Not documented on purpose](#not-documented-on-purpose) if it is listed there |
| Removed or renamed project | Delete or rename the `README.md`; fix both index rows, the maintenance-map row and every link and anchor pointing at it |
| Renamed or moved file that other docs link to | Every link and anchor pointing at it (`git grep -n <old-name> -- '*.md'`) |
| Changed a rule | the owner document of that rule and, for a code rule, the matching entry in [.opencodereview/rule.json](.opencodereview/rule.json) |
| Changed behaviour a consumer sees | That project's `README.md`, in the same commit; otherwise name the reason in the commit message |
| New ports, routes, config keys, tables | The table of that project's `README.md` that already lists them |

Unknowns are marked, not guessed:

- Inline gap: `TODO: <what is not known and why>` on its own line where the sentence belongs.
  A documentation gap is only ever recorded there - never in a project's `## TODOs`, which is product backlog, and never in a separate work-list  file.
- Missing project: keep its row in the index with a `TODO` instead of dropping the row - a dropped row hides the gap.

## Before you finish

No markdown linter runs on this repository, so this list is run by hand.

- Every link resolves: `git grep -n '](' <file>`, then check each target exists.
- Every `#anchor` matches a heading, and a heading this change renamed still resolves everywhere: `git grep -n '#<old-anchor>' -- '*.md'`.
- No rule stated twice in two files; the second place links to the first.
- The index rows and the maintenance map cover what the change added, removed or renamed.
- One blank line between blocks, no double blank line, no trailing whitespace, file ends with a newline. `.gitattributes` normalizes endings on commit - do not reflow a file's endings as a side effect of an edit.
- No block spans several lines: a line whose text continues on the next line is joined into one.
- The document reads as if the neighbouring ones wrote it: same terms, same section names, same shape.
- Nothing invented: a type, route, port or option that is not in the code is removed, not kept with a hedge.
