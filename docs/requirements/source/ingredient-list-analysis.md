# Ingredient Library: business requirements

**Area:** Ingredient master data (the "Ingredient List": INCI, CAS, regulatory and safety data), plus the supplier and document data that touches it
**Source system:** SampleLibraryRM (Next.js 16, Prisma, SQL Server), read-only analysis, 2026-12-11
**Target:** ASP.NET Core MVC modular monolith, Ingredient Library module

These requirements describe what the current system does and why. They do not describe how it does it. References point to where each rule lives in the code. Anything marked **Open question** has not been decided and should not be built as stated until someone confirms it.

---

## 1. Summary

### Purpose
This is a single master list of cosmetic ingredients, identified by **INCI name**. Each record holds the compliance and safety facts the lab needs when judging a raw material: EU and China regulatory status, CMR and endocrine-disruptor flags, toxicology values, environmental profile, and third-party consumer-app ratings.

Raw-material samples (Inventory) and sample orders (Orders) **link** to these records rather than copying them. Correcting an ingredient therefore updates everywhere it is shown.

### Users and roles
| Role | What they do |
|---|---|
| **Admin** | Maintains the list: create, edit and delete ingredients. Maintains the reference lists for Chemical Family, Regulatory Function and Supplier. |
| **Formulator** | Browses and searches the list, and opens an ingredient to see its data and which samples use it. Also creates placeholder ("stub") ingredients **indirectly**, by typing an INCI name that isn't in the list when raising a sample order. |
| Director, Supply Chain, CSS | No ingredient function. Hidden in the menu, but the list opens by URL. Supply Chain and CSS handle supplier documents in the Orders area. |

### In scope
- The ingredient record: identity, composition identifiers (CAS, molecular formula and weight), regulatory, safety and environmental fields, ratings and comments.
- The CAS numbers, several per ingredient.
- An automatic code `INCI####`.
- The "incomplete" flag for records with no safety data.
- Usage: which samples, and which orders, reference the ingredient.
- The reference lists the ingredient form reads from: Chemical Family and Regulatory Function.

### Shared with other areas, described here only as far as they touch this area
- **Suppliers:** currently only a **list of names**, used by samples and orders. There is no supplier master record (no contact details, approval status or documents).
- **Documents (CoA, SDS):** exist only **per supplier option on a sample order** (Orders area). Nothing is attached to the ingredient or to the sample.

### Out of scope
- Formulas, percentages in a formula, or costs. None of these exist in the current system.
- Raw-material trade names: the trade name lives on the **Sample** (RmName) in Inventory.

---

## 2. Entities

Notation for each field: name : type : required : unique : default : validation : notes.

### 2.1 Ingredient (IngredientListEntry)

**Identity**
| Field | Type | Req | Unique | Default | Validation | Notes |
|---|---|---|---|---|---|---|
| Id | id | yes | yes | generated | | |
| Uid (Code) | text | yes for new rows | **yes** | generated `INCI` + at least 4 digits, e.g. INCI0001 | not editable | Not reset by year. Nullable in the database: the seeded starter rows have **no code** (see §11). |
| InciName | text | **yes** | **no** (see B-1) | | non-empty, trimmed | The only required field. Search and the order form match names ignoring case. |
| ChemicalFamily | text | no | no | null | picked from the Chemical Family list | Stored as the **name**, not a link. Not checked against the list on save. |
| RegulatoryFunction | text | no | no | null | picked from the Regulatory Function list | Stored as the name. Not checked. |
| MolecularFormula | text | no | no | null | | Free text |
| MolecularWeight | text | no | no | null | | Free text, so ranges and units are allowed, e.g. "358.56 g/mol" |
| CasNumbers | list of text | no | no | none | each entry non-empty; duplicates removed ignoring case | **Several per ingredient**, because one INCI name can map to several CAS numbers. Each is searchable. **No CAS format or checksum check.** |

**Regulatory status**
| Field | Type | Req | Allowed values | Display rule |
|---|---|---|---|---|
| EuRegulation | Yes/No/blank | no | Yes, No, not recorded | Yes green, No red |
| EuAnnex | text | no | "No" or the annex reference | |
| Restriction | text | no | "No" or the restriction text | |
| EuOpinion | text | no | yes, no or free text (e.g. an SCCS opinion) | |
| ChinaListed | Yes/No/blank | no | | Yes green, No red |

**Safety and toxicology**
| Field | Type | Req | Allowed values | Display rule |
|---|---|---|---|---|
| EndocrineDisruptor | three-way | no | YES, NO, NA ("Not available") or blank | YES red, NO green, NA grey. **"Not available" is a real answer from a dossier, which is different from blank ("not filled in").** |
| Cmr | three-way | no | YES, NO, NA or blank | as above |
| DermalAbsorption (DAP) | text | no | free text | |
| Noael | text | no | free text; unit mg/kg bw/day (shown in the label) | |

**Environmental**
| Field | Type | Req | Allowed values | Display rule |
|---|---|---|---|---|
| Biodegradability | enum | no | NOT_BIODEGRADABLE, READILY_BIODEGRADABLE, NOT_APPLICABLE or blank | |
| Pbt | Yes/No/blank | no | | **Inverted:** Yes red, No green |
| AquaticToxicity | Yes/No/blank | no | | Inverted |
| AquaticHazardStatements | text | no | e.g. "H411" | |

**Ratings and notes**
| Field | Type | Req | Allowed values |
|---|---|---|---|
| YukaRating | int | no | 1–5 |
| InciBeautyRating | int | no | 1–5 |
| BeeslineRating | int | no | 1–5 (Beesline is the company's own scale. See Open questions.) |
| Comments | long text | no | |
| CreatedAt, UpdatedAt | datetime | yes | |

Blank text is always stored as null, never as an empty string.

**Relationships**
- Ingredient to CAS number: one-to-many. CAS numbers are deleted with the ingredient.
- Ingredient to Sample (Inventory): many-to-many. **A link blocks deleting the ingredient.**
- Ingredient to Sample order (Orders): many-to-many, for the INCI chosen on an order.

**Lifecycle**
There is no status field. The states are calculated:

| Calculated state | Condition |
|---|---|
| **Incomplete** | **All 16** safety and regulatory fields are blank (see §5) |
| Partially or fully documented | At least one of the 16 is filled in |
| In use | Linked to at least 1 sample |

There is no approval, versioning, archiving or effective-date handling. An edit overwrites the record in place, and **no change history is kept**.

### 2.2 CAS number (IngredientCasNumber)
| Field | Type | Req | Notes |
|---|---|---|---|
| Id | id | yes | |
| IngredientId | ref | yes | |
| Value | text | yes | Indexed for search. Not unique: the same CAS can appear under two ingredients. |

### 2.3 Ingredient code sequence
A single global counter for `INCI####` codes.

### 2.4 Reference lists used by the ingredient form
| List | Used by | Fields | Rules |
|---|---|---|---|
| Chemical Family | Ingredient.ChemicalFamily | Name (unique, 1–100 characters) | Admin creates, renames and deletes |
| Regulatory Function | Ingredient.RegulatoryFunction | Name (unique, 1–100 characters) | as above |

### 2.5 Supplier (shared reference list)
| Field | Type | Req | Unique | Notes |
|---|---|---|---|---|
| Name | text | yes | yes (ignoring case) | 1–100 characters |

**That is the whole supplier record.** Samples store the supplier **name**. Supplier names typed on a sample order are **added to the list automatically** if they are new.

### 2.6 Supplier document (Orders area; referenced here)
A file attached to one supplier option on one sample order. It is used for CoA and SDS.

| Field | Type | Req | Notes |
|---|---|---|---|
| FileName | text | yes | |
| Content | binary | yes | **Stored in the database**, so it is included in the database backups. |
| ContentType | text | no | Allowed types: PDF, PNG, JPEG, WebP, Word (.doc and .docx), Excel (.xls and .xlsx) |
| SizeBytes | int | no | Maximum 10 MB per file, 10 files per upload, 20 MB per upload |
| UploadedBy, UploadedAt | | | |

There is no document type field (CoA, SDS, TDS…), no issue or expiry date, no version, and no link to an ingredient or a sample.

---

## 3. Screens

### 3.1 Ingredient List: Admin, Formulator
- **Grid columns:** 22 are available and each user picks which to show; the choice is saved per user. Defaults are marked ★.
  - Code ★, INCI Name ★, Chemical Family ★, CAS Numbers ★, Regulatory Function ★, Beesline Rating ★
  - YUKA Rating, INCI Beauty Rating, Molecular Formula, Molecular Weight
  - EU Regulation, EU Annex, Restriction, EU Opinion, China Listed
  - Endocrine Disruptor, CMR, Dermal Absorption (DAP), NOAEL
  - Biodegradability, PBT, Aquatic Toxicity, Hazard Statements
  - **Used In**: the number of samples
- **Search:** one free-text box that matches INCI name, code, any CAS number, chemical family or regulatory function. Matching ignores case.
- **Filters:** none apart from search. There is no "incomplete only" filter (see Gaps).
- **Sort:** every column, including Used In (by count). Default: INCI name A–Z, with INCI name as the tie-breaker.
- **Row highlight:** **amber tint**, with a tooltip saying "Safety and regulatory data has not been filled in yet", when the record is incomplete.
- **The view is shareable:** search, sort and columns are in the URL. **Not paginated.**
- **Actions:** open an ingredient. Admins also get New Ingredient.

### 3.2 Ingredient detail: Admin, Formulator
The page is grouped into cards:
1. **Header:** INCI name and code. Admins also get Edit and Delete.
2. **Incomplete banner**, when it applies.
3. **Ratings:** YUKA, INCI Beauty and Beesline shown as 1–5 pips.
4. **Identity:** chemical family, regulatory function, molecular formula, molecular weight, CAS numbers.
5. **Regulatory:** EU Regulation, China listed, EU Annex, Restriction, EU Opinion.
6. **Safety:** endocrine disruptor, CMR, DAP, NOAEL (mg/kg bw/day).
7. **Environmental:** biodegradability, PBT, aquatic toxicity, hazard statements.
8. **Comments.**
9. **"Used in N samples":** a list of **up to 20** linked samples, each opening the sample.
   - When there are none: "Not referenced by any sample. It can be deleted."
   - The orders that reference the ingredient are **not** shown.

### 3.3 New and Edit Ingredient: Admin only
- **Form sections and fields:**
  - **Identity:** INCI Name (required), Molecular Formula, Molecular Weight, Chemical Family (list), Regulatory Function (list), CAS Numbers (add and remove several values)
  - **Regulatory status:** EU Regulation (Yes/No/blank), China Listed (Yes/No/blank), EU Annex, Restriction, EU Opinion
  - **Safety:** Endocrine Disruptor (Yes/No/Not available/blank), CMR (same), DAP, NOAEL
  - **Environment:** Biodegradability (3 values or blank), PBT (Yes/No), Aquatic Toxicity (Yes/No), Hazard Statements
  - **Ratings:** YUKA, INCI Beauty and Beesline (1–5 or blank)
  - **Comments**
- **Actions:** Save, which returns to the list. Cancel.

### 3.4 Delete Ingredient: Admin only
The delete button on the detail page is **disabled**, with a tooltip "Used by N samples. Unlink it from those samples before deleting", while any sample links to the ingredient.

### 3.5 Reference lists (System Settings): Admin only
One screen with a panel per list: Function, Physical Form, Supplier, Chemical Family, Regulatory Function and Project. Each panel can add, rename inline, and delete. Delete is blocked while the name is in use.

### 3.6 INCI picker (used by other areas)
- **Add or Edit Sample** (Inventory): a searchable checklist of ingredients. At least 1 is required.
- **New sample order** (Orders): a picker from the list, plus a free-text box "Other INCI not in the list" that takes several names separated by commas. Each typed name becomes a stub ingredient (rule ING-12).

---

## 4. Business rules

| # | Rule | Source |
|---|---|---|
| ING-01 | INCI name is required. Every other field is optional, because dossier data arrives in pieces. | `lib/validation.ts` (IngredientSchema) |
| ING-02 | Every new ingredient gets the next `INCI####` code from one global counter. Codes are at least 4 digits and keep growing past 9999. The code can't be edited. Two people saving at the same time cannot get the same code. | `lib/ingredient-code.ts`, `ingredients/actions.ts` |
| ING-03 | CAS numbers: any number per ingredient. Blank entries are dropped. Duplicates on the same ingredient are removed, ignoring case. On save, the full set is replaced. | `lib/validation.ts`, `ingredients/actions.ts` |
| ING-04 | Yes/No fields have three outcomes: Yes, No, or not recorded. Not recorded is stored as null. | `lib/ingredients.ts` |
| ING-05 | Endocrine Disruptor and CMR take YES, NO or NA. **NA ("Not available") counts as an answer** and is different from blank. | `lib/ingredients.ts`, schema comment |
| ING-06 | Biodegradability must be one of the three values or blank. | `lib/validation.ts` |
| ING-07 | Each rating must be a whole number 1–5 or blank. | `lib/validation.ts` |
| ING-08 | Blank text is stored as null. | `lib/validation.ts` |
| ING-09 | **An ingredient is "incomplete" when all 16 safety and regulatory fields are blank** (listed in §5). One filled field clears the flag. "No" on a Yes/No field and "NA" on a three-way field count as filled. Identity fields (formula, weight, family, CAS, regulatory function, comments) **don't count either way**. | `lib/ingredients.ts` |
| ING-10 | Being incomplete is **only a warning** (amber). It never blocks saving the ingredient or using it on a sample or order. | `lib/ingredients.ts` |
| ING-11 | An ingredient **cannot be deleted while any sample links to it**. The Admin has to unlink it from those samples first. | `ingredients/actions.ts`, `delete-ingredient.tsx` |
| ING-12 | When a sample order names an INCI not in the list (comma-separated), each name is looked up ignoring case. If it exists, the order links to it. If it doesn't, a **stub ingredient** (code + name only) is created and linked, and it shows as incomplete. | `orders/actions.ts` (`resolveTypedInci`) |
| ING-13 | Editing an ingredient updates every sample and order that shows it, because they link to it rather than copying it. | `ingredients/actions.ts` (comment) |
| ING-14 | Reference list names (Chemical Family, Regulatory Function, Supplier and the others) must be unique ignoring case and 1–100 characters long. | `settings/lists/actions.ts`, `lib/validation.ts` |
| ING-15 | A reference list entry cannot be deleted while any record uses its name. For Chemical Family and Regulatory Function that means ingredients; for Supplier, samples. | `settings/lists/actions.ts` |
| ING-16 | Renaming a reference list entry **does not** update the records that already hold the old name. | schema comment, `settings/lists/actions.ts` |
| ING-17 | A supplier named on a sample order is added to the Supplier list automatically if it isn't there. If adding it fails, the order is still saved. | `orders/actions.ts` (`ensureSupplierNamed`) |
| ING-18 | Supplier documents: allowed file types, 10 MB per file, at most 10 files and 20 MB per upload. They can be read by Admin, Supply Chain and CSS, and by the person who raised the order. Anyone else gets "Not found", so they can't tell whether the document exists. | `lib/orders.ts`, `api/order-documents/[id]/route.ts` |

---

## 5. Calculations

| # | What | Rule |
|---|---|---|
| C-1 | **Incomplete flag** | Incomplete when every one of these 16 fields is blank: EuRegulation, EuAnnex, Restriction, EuOpinion, ChinaListed, EndocrineDisruptor, Cmr, DermalAbsorption, Noael, Biodegradability, Pbt, AquaticToxicity, AquaticHazardStatements, YukaRating, InciBeautyRating, BeeslineRating. A value is blank when it is null or text containing only spaces. |
| C-2 | **Filled safety fields** | The list of those 16 fields that have a value. It is available for a completeness indicator but not shown on screen today. |
| C-3 | **Used In** | The number of samples linked to the ingredient. Orders are not counted. |
| C-4 | **Code** | `INCI` + the counter value, padded to at least 4 digits. |

The system has **no unit conversions or numeric calculations** for ingredients. Molecular weight, DAP and NOAEL are free text, so they cannot be compared, sorted numerically or validated. NOAEL is labelled mg/kg bw/day.

---

## 6. Permissions

| Action | Admin | Formulator | Director, Supply Chain, CSS |
|---|---|---|---|
| View list and detail | ✔ | ✔ | Hidden in the menu, but the page opens by URL (see B-7) |
| Create, edit ingredient | ✔ | ✖ | ✖ |
| Delete ingredient (only when unused) | ✔ | ✖ | ✖ |
| Create a stub ingredient by raising a sample order | ✔ | ✔ | Intended ✖. The server only checks that the user is logged in, so any role that reaches the order form can do it. |
| Maintain Chemical Family, Regulatory Function and Supplier lists | ✔ | ✖ | ✖ |
| Upload supplier documents (Orders) | Admin, Supply Chain | ✖ | Supply Chain ✔ |
| Read supplier documents | ✔ | Own orders only | Supply Chain and CSS ✔ |

Permissions are checked by role name in code. The Permission and RolePermission tables exist but are unused.

---

## 7. Workflows and notifications

- **No approval workflow.** Ingredient edits take effect straight away and are not reviewed.
- **No notifications** of any kind for ingredients: no alert when a stub ingredient is created, and no reminder for incomplete records. The amber row tint is the only signal.
- **No scheduled jobs.**
- **The implicit stub workflow:**
  1. A Formulator types an unknown INCI on an order.
  2. A stub ingredient is created and shows as incomplete in the list.
  3. An Admin is **expected** to notice the amber row and complete the record. Nothing prompts them.

---

## 8. Integrations, imports and exports
| Item | Current state |
|---|---|
| External regulatory databases (CosIng, ECHA, China IECIC, PubChem) | **None.** All regulatory data is typed in by hand. |
| YUKA, INCI Beauty | Ratings are typed in by hand. There is no feed. |
| Excel or CSV import or export | None. The seed script loads 15 starter ingredients. |
| Documents | Stored in the database, on orders only. Opened in the browser. No document management system. |
| ERP or supplier portal | None |

---

## 9. Reports
There are no reports on ingredients. The only aggregate figure is the **Used In** count in the grid and on the detail page.

---

## 10. Links to other areas

| Direction | Other area | Data that crosses | Notes |
|---|---|---|---|
| Inventory reads from the Ingredient Library | Inventory (Sample) | Ingredient ID, plus INCI name and chemical family for display | A sample needs at least 1 ingredient. Library search matches INCI names. |
| Inventory blocks deleting an ingredient | Inventory | Count of linked samples | |
| Orders read from the Ingredient Library | Orders (SampleOrder) | Ingredient IDs chosen on the order | |
| **Orders write to the Ingredient Library** | Orders | A **new stub ingredient** (name and code) for each INCI typed that isn't in the list | The only place outside this module that creates ingredients. |
| The Ingredient Library reads from Reference lists | Settings | Chemical Family and Regulatory Function **names** | Copied as text |
| Orders write to the Supplier list | Orders | New supplier names | |
| Inventory reads from the Supplier list | Inventory | Supplier name for the sample | Copied as text |
| Supplier documents | Orders only | CoA and SDS files per supplier option on an order | **There is no link from a document to an ingredient or sample.** Once the order is received, the documents stay with the order. |

---

## 11. Data migration notes

### Tables to migrate
| Table | Contents |
|---|---|
| `ingredient_list_entries` | Ingredients |
| `ingredient_cas_numbers` | CAS numbers |
| `ingredient_code_sequences` | Code counter |
| `chemical_families` | Chemical Family list |
| `regulatory_functions` | Regulatory Function list |
| `suppliers` | Supplier list |
| `sample_ingredients` | Links between samples and ingredients (shared with Inventory) |
| `sample_order_ingredients` | Links between orders and ingredients (shared with Orders) |
| `sample_order_supplier_documents` | Supplier documents (Orders; binary content, potentially large) |

### Data quality problems to expect
1. **Missing codes:** the 15 seeded starter ingredients were created **without a code** (`uid` is null). Give them codes during migration and set the counter above the highest code in use.
2. **Duplicate INCI names:** nothing stops two ingredients having the same name when they are created from the form. The order-stub path does check, ignoring case. Expect duplicates that differ only in case, spacing or punctuation.
3. **Stub ingredients** created from orders hold only a name. Spelling may be poor, and they may duplicate an existing ingredient under a slightly different name.
4. **Names that are really lists:** a typed INCI containing a comma is split into several stubs, so stub names may be fragments of a longer name.
5. **CAS numbers** are not format-checked. Expect invalid values, extra spaces, and the same CAS on different ingredients.
6. **Chemical family and regulatory function are free text against the lists.** The seed set family values (e.g. "Terpene", "Ester") **without** adding them to the Chemical Family list, so expect values that aren't in any list.
7. **Ratings and Yes/No fields:** check that ratings are within 1–5 and the enum fields within their allowed values. The database itself doesn't enforce either.
8. **Molecular weight, DAP and NOAEL are free text** with mixed units and notation. Decide whether to split them into a number and a unit.
9. **Documents** are database binary data, up to 10 MB each. Plan the storage target (database, blob storage or a DMS) and how to migrate them.
10. No personal data is held on ingredients. Supplier documents may contain supplier contact details, so treat them as confidential.

---

## 12. Open questions and suspected bugs

### Suspected bugs
| # | Observation | Source |
|---|---|---|
| B-1 | **INCI name is not unique**, and the create and edit form doesn't check for an existing ingredient with the same name. Only the order-stub path checks. Duplicates split usage and compliance data across two records. | schema, `ingredients/actions.ts` |
| B-2 | **Deleting an ingredient used only by an order** (not by any sample) passes the check, then fails at the database because of the order link. The user gets an error, not a message. When deletion is refused because of samples, the action does nothing and gives no feedback; only the disabled button explains. | `ingredients/actions.ts` (`deleteIngredient`) |
| B-3 | Chemical Family and Regulatory Function are not checked against their lists on save. Samples, by contrast, check Function, Physical Form and Supplier when created. | `ingredients/actions.ts` |
| B-4 | Typed INCI names on orders are split on commas, so a single INCI name that contains a comma would become two stubs. | `orders/actions.ts` (`resolveTypedInci`) |
| B-5 | Creating the stub ingredients isn't part of the same save as the order. If the order then fails to save, orphan stubs are left behind. | `orders/actions.ts` |
| B-6 | The supplier delete check counts **samples only**, not orders. Orders store the name as text, so nothing breaks, but the order then names a supplier that is no longer in the list. | `settings/lists/actions.ts` |
| B-7 | The list and detail pages only check that the user is logged in. Director, Supply Chain and CSS can open them by URL. Probably harmless, but it should be decided. | `ingredients/page.tsx`, `[id]/page.tsx` |
| B-8 | The detail page lists at most 20 linked samples, with no "show all" and no paging. The count above it is correct. | `ingredients/[id]/page.tsx` |

### Open questions
1. **Uniqueness:** should INCI name be unique, ignoring case and spacing? Should a CAS number be allowed under only one ingredient?
2. **What does "Beesline rating" measure**, and who sets it? Should it be internal-only?
3. **EU Opinion:** is it meant to be Yes/No or free text? The comment says both.
4. **Restriction and EU Annex:** should these be structured, with the annex number, entry number, maximum concentration %, product type (leave-on, rinse-off), and required label warnings? That would make automated formula checks possible.
5. **Who keeps the regulatory data current** when regulations change? There is no review date or source reference per field.
6. **Should edits be audited**, recording who changed which field, from what, to what, and when? Compliance data usually needs this.
7. **Should Formulators be able to suggest edits**, or complete stub records?
8. **Should supplier documents be linked to the ingredient or sample** after an order is received, so a CoA or SDS can be found from the material?
9. **Is a supplier master wanted:** contacts, approval status, country, and manufacturer as distinct from distributor?
10. Should "Used In" also count orders?

---

## 13. Feature-request drafts

### FR-ING-01: Ingredient master
- **Module:** Ingredient Library
- **Feature:** Ingredient list, detail, create, edit, delete
- **Entity:** Ingredient
- **Fields:**
  - Code, InciName, ChemicalFamily, RegulatoryFunction, MolecularFormula, MolecularWeight, CasNumbers
  - EuRegulation, EuAnnex, Restriction, EuOpinion, ChinaListed
  - EndocrineDisruptor, Cmr, DermalAbsorption, Noael
  - Biodegradability, Pbt, AquaticToxicity, AquaticHazardStatements
  - YukaRating, InciBeautyRating, BeeslineRating, Comments, audit fields
- **Grid columns:** default Code, INCI Name, Chemical Family, CAS Numbers, Regulatory Function, Beesline Rating. All the other fields are optional, plus Used In. The column choice is saved per user.
- **Filters:** free-text search (INCI, code, CAS, family, regulatory function). Recommended additions: Incomplete only, Chemical Family, EU-restricted, CMR = Yes.
- **Details tabs:** Overview (identity and ratings) · Regulatory · Safety · Environmental · Comments
- **Related panel:** samples using this ingredient (all of them, with paging); orders referencing it
- **Actions allowed:** Create, Edit, Delete (only when unused by any sample **or order**), Open
- **Permissions:** view for Admin and Formulator; create, edit and delete for Admin

### FR-ING-02: CAS numbers
- **Module:** Ingredient Library
- **Feature:** Several CAS numbers per ingredient
- **Entity:** IngredientCasNumber
- **Fields:** Value (suggested: CAS format and checksum validation)
- **Grid columns:** shown as chips in the ingredient grid
- **Filters:** covered by the ingredient search
- **Details tabs:** part of Overview
- **Related panel:** none
- **Actions allowed:** add and remove inside the ingredient form
- **Permissions:** Admin

### FR-ING-03: Completeness flag and stub intake
- **Module:** Ingredient Library
- **Feature:** Flag records with no safety data; take in stub ingredients created from orders
- **Entity:** Ingredient (calculated state)
- **Fields:** calculated IsIncomplete and filled-field count (C-1, C-2)
- **Grid columns:** amber row and an "Incomplete" badge
- **Filters:** Incomplete only (new)
- **Details tabs:** a banner on the detail page
- **Related panel:** the order that created the stub (new)
- **Actions allowed:** Edit to complete it; Merge into an existing ingredient (new, to handle duplicates)
- **Permissions:** Admin

### FR-ING-04: Reference lists for ingredients
- **Module:** Ingredient Library (shared Settings)
- **Feature:** Maintain the Chemical Family and Regulatory Function lists
- **Entities:** ChemicalFamily, RegulatoryFunction
- **Fields:** Name (unique ignoring case, 1–100 characters)
- **Grid columns:** Name, plus suggested: Usage count
- **Filters:** none
- **Details tabs:** none
- **Related panel:** none
- **Actions allowed:** Create, Rename (suggested: also update the records that hold the name, or link by ID), Delete (only when unused)
- **Permissions:** Admin

### FR-ING-05: Suppliers (minimal, as in the current system)
- **Module:** Ingredient Library or shared master data
- **Feature:** Supplier list
- **Entity:** Supplier
- **Fields:** Name
- **Grid columns:** Name
- **Filters:** none
- **Details tabs:** none
- **Related panel:** samples from this supplier (new)
- **Actions allowed:** Create, Rename, Delete (only when unused by samples **and orders**); added automatically from orders
- **Permissions:** Admin

---

## 14. Suggested additions: not in the current system

These are typical for a cosmetics ingredient library. **None of them exist today.** They are listed so the rebuild can decide on each one deliberately.

| # | Suggestion | Why |
|---|---|---|
| S-ING-1 | **Structured regulatory restrictions per market** (EU Annex II–VI entry, China, US, ASEAN…): maximum concentration %, product type and body area, and required label warnings. | Makes automatic formula compliance checks possible. Today it is free text. |
| S-ING-2 | **SDS and CoA document management linked to the ingredient and to the supplier and material**, with document type, version, issue date, **expiry or review date**, and alerts when out of date. | Documents currently exist only on orders and can't be found from the material. |
| S-ING-3 | **A supplier master:** contacts, approval status (approved, conditional, blocked), audit date, manufacturer vs distributor, country of origin. | |
| S-ING-4 | **Raw-material trade-name record** (supplier + trade name → INCI composition with %). | The library links a sample to INCI names but not to percentages. Allergen and restriction checks need percentages. |
| S-ING-5 | **Fragrance allergens** (the EU list of 26, extended to 80+) with label-declaration thresholds (0.001% leave-on, 0.01% rinse-off). | |
| S-ING-6 | **Field-level audit trail and data source** (dossier, CosIng, supplier SDS) with a "last reviewed" date per ingredient. | |
| S-ING-7 | **Approval workflow for ingredient changes** (maker and checker), at least for regulatory fields. | |
| S-ING-8 | **Duplicate detection and merge** (same INCI ignoring case and spacing, same CAS). | |
| S-ING-9 | **CAS format and checksum validation**; EC number; optional IUPAC name and synonyms. | |
| S-ING-10 | **Import from and sync with CosIng**, and **Excel import and export** of the ingredient list. | All data is typed in by hand today. |
| S-ING-11 | **Numeric fields with units** for molecular weight, NOAEL and DAP, so margin-of-safety (MoS) calculations become possible. | |
| S-ING-12 | **Notifications:** stub ingredient created, record incomplete for more than N days, document expiring. | |
| S-ING-13 | **GHS classification per ingredient** (H and P statements, pictograms), feeding sample hazard classes. | The sample hazard class is set by hand today. |
| S-ING-14 | **Natural, organic and vegan or COSMOS status, origin, and nanomaterial flag.** These are common claim-support fields in cosmetics. | |
