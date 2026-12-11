# Prompt — New feature

Copy, fill the `<...>` parts, paste into any AI tool (Claude Code users can run `/new-feature` instead).

```
Context: BeeSample — ASP.NET Core MVC (.NET 10), modular monolith.
Follow AI_GUIDELINES.md and docs/FEATURE_STANDARD.md exactly.
Reference implementation: src/Modules/Ingredients + Areas/Ingredients (Ingredients feature). Copy its shape.

Module: <Module, e.g. MasterData>
Feature: <Feature plural, e.g. Suppliers>   Entity: <singular, e.g. Supplier>
Stage: <A = prototype with Fake service | B = functional>

Fields (name : type : required : notes):
- <Code : string(20) : yes : unique>
- <Name : string(200) : yes>
- <...>

Grid columns: <Code, Name, Status, ...>
Filters: <Status, search on Code/Name, ...>
Details tabs: General, <feature-specific>, Documents, History, Approvals
Related panel: <e.g. Samples from this supplier>
Actions allowed: <Create, Edit, Delete?, Submit, Approve, Export>
Permissions: <View / Edit / Approve policy names>

Rules:
- Create exactly the files listed in FEATURE_STANDARD §2 for this stage — nothing else.
- Controller actions and view models exactly as in §3 and §4.
- Views use only the shared components in §5; no custom CSS/HTML layout.
- Register the sidebar entry, search provider and record links (§6).
- No new NuGet/client packages. Manual mapping. Result pattern. decimal for qty/%/money.

Output: first list every file you will create or change and wait for my OK. Then generate.
```
