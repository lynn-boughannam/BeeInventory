# Inventory: business requirements

**Area:** Raw-material sample inventory (the "Sample Library", "Requests & Checkouts" and "Locations & Stock")
**Source system:** SampleLibraryRM (Next.js 16, Prisma, SQL Server), read-only analysis, 2026-12-11
**Target:** ASP.NET Core MVC modular monolith, Inventory module

These requirements describe what the current system does and why. They do not describe how it does it. References to source files point to where each rule lives, so it can be checked. Anything marked **Open question** has not been decided and should not be built as stated until someone confirms it.

---

## 1. Summary

### Purpose
The lab keeps a physical library of raw-material (RM) samples on a numbered rack. Each sample arrives as one or more weighed containers ("pieces"). The system answers five questions:

- What samples do we have, and what are they?
- Where exactly is each one on the rack?
- How much is left, counted per container?
- Who is holding a container right now, and for how long?
- What has happened to each container since it arrived?

### Users and roles
| Role | What they do in Inventory |
|---|---|
| **Admin** (lab or library keeper) | Owns the library. Creates, edits, discards and deletes samples. Hands containers out and logs them back in with the amount used. Restocks, discards containers, receives ordered material, and sees reports. |
| **Formulator** | Browses the library and the rack. Asks for a specific container, cancels their own request, and sees what they are holding. |
| Director, Supply Chain, CSS | No Inventory function. The menu hides Inventory from them, but the pages can still be opened by URL (see Open questions). |

### In scope
- The sample master record: identity, classification, supplier, hazard, expiry, batch or lot, and its INCI composition (linked to the Ingredient Library).
- Pieces (containers): received weight, remaining weight, status, and who holds them.
- Stock movements: receipt, checkout, return with usage, discard.
- Shelf addressing: rack letter A–J, level 1–5 and sublevel 1–5, defaulted from a configurable shelf plan.
- Location history.
- Piece requests from Formulators, handed over or rejected by an Admin.
- Overdue checkout warnings (10 and 14 days).
- Reception of ordered material into the library. This is the boundary with the Orders area.
- Three reports: library status, expiry, and category deep-dive.

### Out of scope
These belong to other areas, or don't exist in the current system:
- The sample-order workflow before reception: approval, Supply Chain, CSS, costing and PR. That is the Orders area.
- The ingredient master data itself. That is the Ingredient Library.
- Formulas, trial batches, and costs. None of these exist in the current system.
- Sample feedback. The table exists, but nothing writes to it (see Open questions).

---

## 2. Entities

Notation for each field: name : type : required : unique : default : validation : notes. "Required (form)" means the form enforces it even though the database column allows null, usually because the column was added after older rows existed.

### 2.1 Sample
One raw-material sample as held in the library. One row per material and supplier source, not per delivery. Repeat deliveries of the same material from the same source add pieces to the existing sample (see 2.2 and §7).

| Field | Type | Req | Unique | Default | Validation | Notes |
|---|---|---|---|---|---|---|
| Id | id | yes | yes | generated | | |
| SampleCode | text | yes | **yes** | | non-empty, trimmed, unique (checked on create and edit) | Entered by the Admin. An automatic generator (format `S-<yy><seq>`, a per-year counter, at least 2 digits) exists but is switched off ("auto-generation is paused"). Editable after creation. |
| RmName | text | yes | no | | non-empty | Trade or material name. When created from an order it comes from the order's sample name. |
| Category | text (enum) | yes | no | | one of: Chemicals, Wax, Colorant, Extract, Oils, Herbs, Essential Oils, Fragrance | Hard-coded list (`src/lib/categories.ts`). |
| FragranceOrientation | text (enum) | required only when Category = Fragrance | no | null | one of 13: Woody, Sweet, Fruity, Floral, Refreshing, Aquatic, Men, Spicy, Oriental, Herbal, Citrus, Nuts, Powdery | Cleared automatically when Category isn't Fragrance. |
| Function | text | yes | no | | must exist in the Function reference list at save time (create only) | Stored as the **name**, not a link. 64 values are seeded. |
| PhysicalForm | text | yes | no | | must exist in the Physical Form list (create only) | Stored as the name. |
| Source | text (enum) | yes | no | | Natural, Organic or Synthetic | Older rows hold other free-text values. Drives shelf placement. |
| Supplier | text | yes | no | | must exist in the Supplier list (create only) | Stored as the name. |
| ProjectName | text | required (form) | no | null | non-empty | Picked from the Project list. The list is **not** checked on save (see Open questions). |
| HazardClass | text (enum) | required (form) | no | null | Hazardous or Non-Hazardous | |
| ExpiryDate | date | yes | no | | valid date | One expiry date per sample, not per piece or batch. |
| ReceptionDate | date | yes | no | now | valid date | Overwritten by every restock (see rule INV-34). |
| TotalQtyG ("Received qty g") | decimal(10,2) | yes | no | | > 0 | **The running total of everything ever received, not current stock.** Set at creation, increased by each restock, and freely editable on the edit form. |
| ReceivedQtyPcs | int | required (form) | no | null | whole number > 0 | Running count of pieces received. Restocks add to it. |
| NetWeightG | decimal(10,2) | no | no | null | > 0 if given | Purpose not documented (see Open questions). |
| BatchLot | text | no | no | null | | One value per sample. A restock does not record a new lot. |
| DocumentAvailability | text (enum) | no | no | null | YES or NO | A plain flag. No documents are attached to the sample. |
| ShelfLetter | text (enum) | yes | no | defaulted from the shelf plan | A–J | |
| ShelfLevel | int | yes | no | defaulted from the shelf plan | 1–5 | |
| ShelfSublevel | int | no | no | auto | 1–5, unique within its cell among non-discarded samples | Null for the first sample in a cell (see 4.3). |
| Subcategory1, Subcategory2 | text | no | no | null | | In the database and read by the category report, but **no form sets them** (see Open questions). |
| IsDiscarded | bool | yes | no | false | | Soft delete. |
| DiscardReason | text | when discarded | no | null | 1–500 characters | |
| DiscardedAt, DiscardedBy | datetime, user | when discarded | | | | |
| CreatedBy, CreatedAt, UpdatedAt | user, datetime | yes | | | | Audit fields. |

**Relationships**
- Sample to Ingredient (Ingredient Library): many-to-many, **at least one** required.
- Sample to Piece: one-to-many. Pieces are deleted with the sample.
- Sample to LocationHistory: one-to-many. Deleted with the sample.
- Sample to Transaction, PieceRequest and Feedback: one-to-many. These block a permanent delete.
- Sample to SampleOrder (Orders): an order can name it as the existing sample being re-ordered, or as the sample its reception produced.

**Lifecycle**

```
            discard (reason required)
  Active  ─────────────────────────────▶  Discarded
    ▲                                         │
    └──────────────── restore ────────────────┘

  Active/Discarded ── permanent delete ──▶ (gone)
        allowed only if there are no transactions, requests, feedback or orders referencing it
```

"Zero stock" is not a status. It is calculated (see §5).

### 2.2 Piece (container)
One physical container received. This is the unit for custody and consumption.

| Field | Type | Req | Unique | Default | Validation | Notes |
|---|---|---|---|---|---|---|
| Id | id | yes | yes | | | |
| SampleId | ref | yes | | | | |
| PieceIndex | int | yes | unique **per sample** | next number | | 1, 2, 3 and so on. Restocks continue the sequence. Numbers are never reused. |
| OriginalWeightG | decimal(10,2) | yes | | | > 0 | **Never changes** after creation. |
| RemainingWeightG | decimal(10,2) | yes | | = original | 0 ≤ remaining ≤ original | Changed only by logging usage. |
| Status | text (enum) | yes | | IN_STOCK | IN_STOCK, CHECKED_OUT, DEPLETED or DISCARDED | |
| CheckedOutTo | user | when CHECKED_OUT | | null | must be an active user with the Formulator role | **Current** holder only. Past holders are in Transaction. |
| CheckedOutAt | datetime | when CHECKED_OUT | | null | not in the future | Can be backdated. Drives the overdue warnings. |
| DiscardReason, DiscardedAt, DiscardedBy | | when DISCARDED | | | reason required | |
| CreatedAt | datetime | yes | | now | | |

**Status transitions**

| From | To | Trigger | Who |
|---|---|---|---|
| (new) | IN_STOCK | Sample created, restock, or order received | Admin |
| IN_STOCK | CHECKED_OUT | Direct checkout, or handing over against a request | Admin |
| CHECKED_OUT | IN_STOCK | Return logged with weight still left (> 0) | Admin |
| CHECKED_OUT | DEPLETED | Return logged that uses the whole remaining weight | Admin |
| IN_STOCK | DISCARDED | Discard pieces (reason required) | Admin |
| DEPLETED, DISCARDED | none | End states | |

A CHECKED_OUT piece cannot be discarded directly. It has to be returned first.

### 2.3 Stock movement (Transaction)
An audit log of everything that happened to a sample's stock. Rows are only ever added; nothing in the app edits or deletes them.

| Field | Type | Req | Notes |
|---|---|---|---|
| Id | id | yes | |
| SampleId | ref | yes | |
| Type | enum | yes | RECEIPT, CHECKOUT, RETURN_USAGE or DISCARD. A fifth type, MOVE, is defined but nothing writes it. |
| QuantityG | decimal(10,2) | no | RECEIPT: weight received. CHECKOUT: empty (custody only). RETURN_USAGE: grams used, where 0 is valid. DISCARD: remaining weight thrown away. |
| PerformedBy | user | yes | Who **recorded** it. Always an Admin. |
| SubjectUser | user | no | Who it is **about**: the Formulator who took or returned the piece. |
| PieceId | ref | no | The piece involved. |
| RequestId | ref | no | The piece request it fulfilled, if any. At most one transaction per request, enforced by the application rather than the database. |
| Note | text | no | A readable sentence such as "Piece #2 returned by … — 12.50 g used, 37.50 g left". |
| CreatedAt | datetime | yes | For RETURN_USAGE this is the **actual return date**, which can be backdated. |

### 2.4 Location history
One row each time a sample's address is set or changes, and also for each restock.

| Field | Type | Req | Notes |
|---|---|---|---|
| SampleId | ref | yes | |
| ShelfLetter, ShelfLevel, ShelfSublevel | | yes, yes, no | The address at that point. |
| MovedAt | datetime | yes | When the sample is created, this is set to the **reception date** rather than the save time. |
| MovedBy | user | no | |
| Note | text | no | "Initial location on sample creation", "Location corrected via sample edit", "+Xg received", or "+Xg received against a repeat order". |

### 2.5 Piece request (SampleRequest)
A Formulator asks for one specific container.

| Field | Type | Req | Default | Notes |
|---|---|---|---|---|
| SampleId | ref | yes | | |
| PieceId | ref | required in the app (null on older rows) | | |
| RequestedBy | user | yes | | Must be a Formulator. |
| Purpose | text | no | | Optional free text. |
| AmountG | decimal | no | | Older rows only. Not collected any more. |
| Status | enum | yes | PENDING | PENDING, GIVEN, RETURNED, REJECTED or CANCELLED |
| DecidedBy, DecidedAt | user, datetime | when not pending | | Overwritten again when the piece comes back (see Open questions). |
| RejectionReason | text | required when REJECTED | | |
| ActualUsageG | decimal | set when RETURNED | | Copied from the return log. |
| CreatedAt | datetime | yes | now | |

**Status transitions**

| From | To | Trigger | Who |
|---|---|---|---|
| PENDING | GIVEN | Admin hands the piece over (the piece must still be IN_STOCK) | Admin |
| PENDING | REJECTED | Admin rejects, with a reason | Admin |
| PENDING | CANCELLED | The requester withdraws it | The requester only |
| GIVEN | RETURNED | Admin logs the piece's return and usage | Admin, automatically as part of logging the return |

Labels shown to users: Pending, Given, **Given & returned**, Rejected, Cancelled.

### 2.6 Shelf slot configuration (shelf plan)
A data-driven table that maps a classification to a zone on the rack. It is data rather than code so the plan can change without a deploy. It has already changed once.

| Field | Type | Notes |
|---|---|---|
| Source | text, required | Never a wildcard. |
| Category | text, null means any | |
| FragranceOrientation | text, null means any | |
| Letter, Level | text, int | A fixed cell, for example I1. |
| LetterRangeStart, LetterRangeEnd | text | A band of letters, for example C–E. |
| LevelRangeStart, LevelRangeEnd | int | A band of levels, for example G4–G5. |
| IsManualLevel | bool | The Admin must pick the level within the band. |
| ColorHex | text, required | Colour of the cell on the rack. |

Unique on (Source, Category, FragranceOrientation). It is seeded from the shelf-plan document, with about 22 combinations: Natural and Organic each count as one zone, and Synthetic is split by category and by fragrance orientation.

### 2.7 Code sequence (sample)
A counter per year for sample codes. **Not used at present**, because codes are entered by hand.

### 2.8 Feedback
Fields: SampleId, SubmittedBy, RequestId (unique), ReportText and CreatedAt. Intended for a Formulator's report on a sample they used. **No screen creates it** (see Open questions).

---

## 3. Screens

### 3.1 Sample Library (list): Admin, Formulator
- **Purpose:** browse, search and sort the library.
- **Grid columns:** 21 are available and each user picks which to show. The choice is saved per user, so it follows them across devices. There is a reset to the defaults. Defaults are marked ★.
  - Code ★, RM Name ★, Category ★, Orientation, Function, Physical Form, Source, Supplier ★
  - Shelf ★: the address with the shelf-plan colour swatch
  - Remaining (g) ★, Flags ★ (DISCARDED or ZERO), Remaining (pcs)
  - Total (g), Received (pcs), Net Weight (g), Hazard Class, Project, Batch/Lot, Documents
  - INCI: the ingredient count
  - Received, Expires ★, Created By, Created
- **Search:** one free-text box. It matches code, RM name, supplier, function, physical form, category, orientation, source, project, batch/lot, **and the INCI names of linked ingredients**. Matching ignores case.
- **Filters:**
  - Show discarded or active samples. The two lists are separate; discarded samples are never mixed in.
  - Zero stock only (`stock=ZERO`). This is where the dashboard KPI links to.
- **Sort:** every column. Remaining, Flags and Remaining (pcs) are calculated values, so they are sorted after loading. Flags sorts zero-stock samples first, then discarded, then healthy. The default sort is Created, newest first. Shelf sorts by letter and then level.
- **The view is shareable:** search, sort and columns are all in the URL.
- **Not paginated.** The whole library loads at once.
- **Actions:** open a sample. Admins also get Add Sample.

### 3.2 Add Sample: Admin only
- **Form fields:**
  - Sample Code, RM Name, Category, Fragrance Orientation (only when Category is Fragrance), Function, Physical Form, Source, Supplier, Project, Hazard Class
  - Expiry Date, Reception Date, Received Qty (g), Received Qty (pcs), Net Weight (g), Batch/Lot, Document Availability (Yes/No)
  - INCI ingredients: searchable checklist, at least 1
  - Shelf Letter, Shelf Level, Shelf Sublevel (None or 1–5)
  - Piece weights mode: **Auto** (split evenly) or **Manual**, which shows one weight box per piece, up to 500 pieces
- **Behaviour:**
  - Changing Source, Category or Orientation re-defaults the shelf address from the shelf plan. If the current address is still inside the new zone, it is kept.
  - The form shows what the stored address will be. For example, H4 becomes H4-2 if H4 is already occupied.
  - In manual mode it shows live whether the piece weights add up to the received quantity.
- **Actions:** Save, Cancel.

### 3.3 Sample detail: Admin, Formulator
The page is one long page with these sections in order:
1. **Header:** RM name, code and status. Admins also get an Edit button while the sample isn't discarded.
2. **Details:** every field above, read-only, with the shelf address and its swatch. Quantity shows received grams and pieces. Fields that should have a value but don't are marked missing.
3. **INCI ingredients:** the linked ingredients, each with its chemical family.
4. **Stock by piece:** one row per piece showing index, original weight, remaining weight, status, holder and how long it has been out (amber from 10 days, red from 14).
   - **Admin actions:**
     - *Check out*: pick a Formulator and a date, defaulting to today.
     - *Log usage / return*: grams used and a return date.
     - *Discard pieces*: choose several pieces and give a reason.
     - *Add received stock*: a single weight.
   - **Formulator actions:**
     - *Request this piece*, with an optional purpose.
     - *Cancel my request*.
     - When a piece can't be requested, the row says why: "With …", "Requested by …", "Nothing left of it" or "Discarded".
5. **Transaction history:** every movement with its type badge, grams, date, who logged it, and the note.
6. **Location history:** the addresses over time.
7. **Manage (Admin):**
   - Discard, with a reason.
   - Restore, when discarded.
   - Delete permanently. This is disabled, with an explanation, when there are linked records.

### 3.4 Edit Sample: Admin only
- The same fields as Add, **without** the piece section.
- The code can be edited, and the new code must be unique.
- Discarded samples cannot be edited.

### 3.5 Requests & Checkouts: Admin, Formulator
What appears depends on the role. There are no tabs.

| Section | Admin sees | Formulator sees | Columns | Sort | Actions |
|---|---|---|---|---|---|
| Waiting on you / Waiting on an Admin | Every pending request | Their own pending requests | Asked, Formulator (Admin only), Sample, Piece, Purpose, Action | Oldest first | Admin: **Give** or **Reject** (reason required). Formulator: **Cancel**. |
| Out with formulators / Currently with you | Every checked-out piece | Pieces they hold | Sample, Piece, Holder, Since (with the 10/14-day colouring) | Longest out first | Admin: **Log usage / return** inline |
| Answered | The last 50 requests that are Returned, Rejected or Cancelled | Their own | Answered, Formulator (Admin only), Sample, Piece, Used, Outcome, By | Newest first | none |

### 3.6 Locations & Stock: Admin, Formulator
- **Rack view:** a 10 × 5 grid, letters A–J across and levels 1–5 down.
  - Each drawer is tinted with the shelf-plan colour for its cell.
  - It lists the samples in that drawer, each with a health dot: green for has stock, red for zero, grey for discarded.
  - **The drawer tag turns red if any sample in it has zero stock.**
  - Cells outside the plan (F4, F5, J5) have no colour.
- **Category legend:** what each letter and level holds, for example "H: Fragrance · Woody (1), Sweet (2)…".
- **Stock-health legend.**
- **Drill-down:** `?shelf=H4` shows the samples in that cell with their stock.
- Read-only.

### 3.7 Receive order (boundary with Orders): Admin only
Opened from an order that is awaiting receipt. There are two modes, depending on the order type:

- **Create a new sample:** the full Add Sample form, pre-filled from the order (name, category, source, function and so on). It shows the quantity requested against the quantity received; a shortfall or excess is **shown in red but never blocks saving**.
- **Restock an existing sample** (order type "Existing sample, same source"): the reception date, received grams, received pieces and the piece weights (Auto or Manual). No sample fields.

### 3.8 Reports: Admin only
See §9.

---

## 4. Business rules

Rules are grouped by topic. Each can be tested. Source references are under `src/`.

### 4.1 Sample master
| # | Rule | Source |
|---|---|---|
| INV-01 | The sample code is required and unique across all samples, including discarded ones. | `lib/sample-creation.ts`, `app/(app)/library/[id]/actions.ts` |
| INV-02 | Category must be one of the 8 fixed values. Source must be Natural, Organic or Synthetic. Hazard class must be Hazardous or Non-Hazardous. | `lib/validation.ts` |
| INV-03 | Fragrance Orientation is required when Category is Fragrance and is stored empty otherwise, whatever the form sends. | `lib/validation.ts`, `lib/sample-creation.ts` |
| INV-04 | On create, Function, Physical Form and Supplier must each match an existing entry in their reference list. If the list changed while the form was open, the user is asked to reselect. | `lib/sample-creation.ts` |
| INV-05 | Every ingredient ID submitted must still exist in the Ingredient Library. A sample needs at least 1 ingredient. | `lib/validation.ts`, `lib/sample-creation.ts` |
| INV-06 | Received quantity in grams must be > 0. Received pieces must be a whole number > 0. Net weight, if given, must be > 0. | `lib/validation.ts` |
| INV-07 | A discarded sample cannot be edited, restocked, checked out, or have pieces discarded. It has to be restored first. | `library/[id]/actions.ts`, `stock-actions.ts` |
| INV-08 | Discarding a sample requires a reason of 1–500 characters and records who and when. Restoring clears all three. | `lib/validation.ts`, `library/[id]/actions.ts` |
| INV-09 | Discarding a **sample** does not change its pieces. Discarding **pieces** does not discard the sample: a sample with no usable pieces just shows 0 stock. | `stock-actions.ts` (comment), schema |
| INV-10 | A sample can be permanently deleted only if no transaction, piece request, feedback or order references it. Its ingredient links and location history are deleted with it. | `library/[id]/actions.ts` |

### 4.2 Pieces and stock
| # | Rule | Source |
|---|---|---|
| INV-11 | Every receipt (creation, restock or order reception) creates pieces whose original weights add up **exactly** to the grams received, to 0.01 g. | `lib/pieces.ts`, `lib/validation.ts` |
| INV-12 | In Auto mode the server works out the split itself and ignores any weights the form sends. In Manual mode there must be exactly one weight per piece, each > 0, adding up exactly to the total. | `lib/sample-creation.ts`, `lib/validation.ts` |
| INV-13 | Manual entry allows at most 500 pieces. | `lib/pieces.ts` |
| INV-14 | A piece's original weight never changes after it is created. | `lib/stock.ts` (comment) |
| INV-15 | **Current stock is never stored.** It is always calculated from pieces that are IN_STOCK or CHECKED_OUT. | `lib/stock.ts`, `lib/stock-queries.ts` |
| INV-16 | Checking a piece out does **not** reduce stock. Only logging usage does. | `lib/stock.ts` |
| INV-17 | Only an IN_STOCK piece of a non-discarded sample can be checked out, and only to an **active user with the Formulator role**. | `stock-actions.ts` |
| INV-18 | A checkout date cannot be in the future. A blank date means now. A past date is stored as midnight local time on that day. | `stock-actions.ts` |
| INV-19 | Usage can be logged only on a CHECKED_OUT piece. The amount must be 0 or more and **not more than the piece's remaining weight**. | `lib/validation.ts`, `stock-actions.ts` |
| INV-20 | A usage of 0 g is valid and is recorded: it means the piece came back untouched. | `stock-actions.ts` |
| INV-21 | After a return: if weight is left, the piece goes back to IN_STOCK; if nothing is left, it becomes DEPLETED. Either way the holder and checkout date are cleared. | `stock-actions.ts` |
| INV-22 | A return date cannot be in the future. The return transaction is dated with the return date, not the time it was typed in. | `stock-actions.ts` |
| INV-23 | Returning a piece that went out against a request closes that request as RETURNED and records the grams actually used. | `stock-actions.ts` |
| INV-24 | Only IN_STOCK pieces can be discarded. A reason is required. One DISCARD transaction is written per piece, carrying its remaining weight. | `stock-actions.ts`, `lib/validation.ts` |
| INV-25 | A restock from the sample page creates exactly **one** new piece carrying the whole amount (> 0). | `stock-actions.ts` |
| INV-26 | New piece numbers continue from the highest number used so far on that sample. Depleted or discarded numbers are never reused. | `stock-actions.ts`, `receive/actions.ts` |
| INV-27 | Each stock-changing action and its log entries (piece rows, transaction, location history, request status) are saved together or not at all. | all stock actions |
| INV-28 | If a piece changed state since the page was loaded, the action is refused with a message rather than applied to stale data. | all stock actions |

### 4.3 Shelf location
| # | Rule | Source |
|---|---|---|
| INV-29 | Address = letter A–J + level 1–5, plus an optional sublevel 1–5. It is written `G3` or `G3-2`. | `lib/categories.ts` |
| INV-30 | The default zone comes from the shelf plan in this order: **Source first**, where Natural and Organic each take their own zone whatever the category; then Category; and for Fragrance, the Orientation. The most specific matching row wins. | `lib/shelf.ts`, `lib/categories.ts` |
| INV-31 | The defaulted address can always be overridden by the Admin. Where the zone is a band whose level is chosen manually (for example Chemicals A–B, Natural C–E), the level is left blank for the Admin to pick. | `lib/shelf.ts` |
| INV-32 | Sublevel: if left as "None", the first sample in a cell has no sublevel and later ones take the lowest free number 1–5. A sublevel the Admin picks must be free. A cell with one sample without a sublevel plus sublevels 1–5 is **full**, so saving there is refused. | `lib/categories.ts`, `lib/sample-creation.ts` |
| INV-33 | Discarded samples don't count as occupying a cell. Editing a sample doesn't count the sample itself as occupying its own cell. | `lib/shelf.ts`, `library/[id]/actions.ts` |
| INV-34 | Each change of address writes a location history row. Creating a sample writes one dated with the reception date. Each restock writes one with a "+X g received" note. A restock also overwrites the sample's reception date. | `lib/sample-creation.ts`, `library/[id]/actions.ts`, `stock-actions.ts` |
| INV-35 | The shelf plan is data. Changing a zone must not require a release. | schema comment |

### 4.4 Piece requests
| # | Rule | Source |
|---|---|---|
| INV-36 | Only a **Formulator** can raise a request. An Admin hands pieces out directly instead. | `lib/piece-requests.ts` |
| INV-37 | A request names one specific piece. That piece must be IN_STOCK, belong to a non-discarded sample, and **not already have a pending request** from anyone. | `lib/piece-requests.ts`, `requests/actions.ts` |
| INV-38 | Only an **Admin** can give or reject a request. Each request can be answered once; a second answer is refused. | `lib/piece-requests.ts` |
| INV-39 | Giving a request requires the piece to still be IN_STOCK. It checks the piece out to the requester, marks the request GIVEN, and writes a CHECKOUT transaction linked to the request. | `requests/actions.ts` |
| INV-40 | Rejecting requires a reason. The piece itself is not touched. | `requests/actions.ts` |
| INV-41 | Only the person who raised a request can cancel it, and only while it is PENDING. | `lib/piece-requests.ts` |
| INV-42 | Role checks are done on the server, not only by hiding buttons. | `requests/actions.ts` |

### 4.5 Overdue checkouts
| # | Rule | Source |
|---|---|---|
| INV-43 | A checked-out piece shows a **warning** from 10 full days and is **overdue** from 14 full days, counted from the checkout date. | `lib/stock.ts` |
| INV-44 | Overdue pieces appear in the notification bell. Admins see all of them; a Formulator sees only their own. | `lib/notifications.ts` |

---

## 5. Calculations

| # | What | Formula | Units and rounding |
|---|---|---|---|
| C-1 | **Remaining stock (g)** for a sample | Sum of RemainingWeightG over pieces with status IN_STOCK or CHECKED_OUT | Grams, 2 decimals. Calculated in whole hundredths of a gram so no rounding drift builds up. |
| C-2 | **Remaining stock (pcs)** | Number of pieces with status IN_STOCK or CHECKED_OUT | Count |
| C-3 | **Stock level** | ZERO if C-1 ≤ 0, otherwise HEALTHY | There are only two levels. A "low stock" level was removed on purpose. |
| C-4 | **Auto piece split** | base = floor(total ÷ n), in hundredths; the first n−1 pieces get base; the last piece gets base + remainder | Example: 100 g over 3 pieces gives 33.33, 33.33 and 33.34 |
| C-5 | **Manual split check** | Sum of piece weights = received total, exactly, in hundredths | The error message shows "sum X g, expected Y g" |
| C-6 | **Return** | remaining_new = remaining_old − used; DEPLETED if the result is 0 | Hundredths, compared exactly |
| C-7 | **Received total after a restock** | TotalQtyG += amount received; ReceivedQtyPcs += pieces added | Only goes up. Not the same as stock. |
| C-8 | **Days out** | floor((now − CheckedOutAt) ÷ 24 h) | Whole days. Warning at ≥ 10, overdue at ≥ 14. |
| C-9 | **Requested vs received** (order reception) | received − requested, both in hundredths | Shows MATCH, SHORT by X g, OVER by X g, or UNKNOWN when either value is blank. For information only. |
| C-10 | **Expiring soon** (report) | now ≤ ExpiryDate ≤ now + 90 days | Calendar days |
| C-11 | **Expired** (report) | ExpiryDate < now | |
| C-12 | **"Used by formulators"** (report) | A sample has at least one RETURN_USAGE transaction ever, including 0 g returns | Checkouts that were never returned don't count. |
| C-13 | **Location category** (report) | Natural or Organic: the Source. Fragrance: "<Orientation>-Fragrance". Otherwise: the Category. | |
| C-14 | **Percent** | part ÷ whole × 100, or 0 when whole = 0 | Charts show the top N; everything else is grouped into "Other (k)" so nothing is dropped. |
| C-15 | **Over- and under-stocked subcategories** (category report) | Only subcategories with ≥ 5 samples, and only when there are ≥ 3 such subcategories. Gap = (rank by usage %) − (rank by sample count). The 3 with the largest positive gap are over-stocked; the 3 with the largest negative gap are under-stocked. | |

All weights are in **grams**. There is no other unit and no unit conversion anywhere in the system.

---

## 6. Permissions

Permissions are checked by role name in code. Permission tables exist in the schema but are not used.

| Action | Admin | Formulator | Director, Supply Chain, CSS |
|---|---|---|---|
| View library list, sample detail, rack | ✔ | ✔ | Hidden in the menu, but the page opens by URL (see Open questions) |
| Create, edit sample | ✔ | ✖ | ✖ |
| Discard, restore, delete sample | ✔ | ✖ | ✖ |
| Check out a piece directly; log usage or return | ✔ | ✖ | ✖ |
| Restock; discard pieces | ✔ | ✖ | ✖ |
| Request a piece | ✖ (gives out directly instead) | ✔ | ✖ |
| Cancel a request | The requester only | The requester only | ✖ |
| Give or reject a request | ✔ | ✖ | ✖ |
| See all requests and all checked-out pieces | ✔ | Own only | ✖ |
| Receive an order into the library | ✔ | ✖ | ✖ |
| Reports | ✔ | ✖ | ✖ |
| Overdue-checkout notifications | All pieces | Own pieces | none |

An Admin can also hide menu entries per role from a settings screen. This changes the menu only, not access.

---

## 7. Workflows and notifications

### 7.1 Piece request to return
```
Formulator: Request piece ──▶ PENDING ──(Admin gives)──▶ GIVEN (piece CHECKED_OUT to the formulator)
                               │  │                          │
                 (requester    │  └─(Admin rejects, reason)─▶ REJECTED
                  cancels)     ▼                              │
                           CANCELLED      (Admin logs usage on return)
                                                              ▼
                                         RETURNED; piece goes back IN_STOCK, or DEPLETED if nothing is left
```
An Admin can also skip the request and check a piece out directly. The return is then logged the same way, with no request to close.

### 7.2 Reception (from Orders)
1. The order reaches "PR issued, awaiting receipt".
2. An Admin opens Receive.
3. The system refuses if the order was already received, was rejected, or isn't at the awaiting-receipt step.
4. **Order type "Existing sample, same source" with an existing sample:** this is a **restock**. New pieces are added to that sample, each with its own RECEIPT transaction. The received total, received piece count and reception date are updated, and one location history row is written. The order becomes RECEIVED and points at that sample.
5. **Any other order type:** this **creates a new sample**, using the same rules as Add Sample. The order becomes RECEIVED and stores the produced sample's ID and code. The sample and the order update are saved together.

### 7.3 Notifications
- **There are no emails and no scheduled jobs.** Notifications are worked out each time a page loads:
  - The notification bell lists overdue checkouts (14 days or more).
  - The menu shows dots for sections with pending work.
- **Dashboard KPIs touching Inventory:**
  - Pending piece requests
  - Zero-stock samples (links to the filtered library)
  - Discarded samples
  - "Feedback due": requests that were GIVEN with no feedback (see Open questions)

---

## 8. Integrations, imports and exports
| Item | Current state |
|---|---|
| ERP | None |
| Excel or CSV import or export | None. Lists cannot be exported. |
| Label or barcode printing | None. Samples and pieces have no barcode or QR code. |
| External APIs | None for Inventory. Users sign in against company Active Directory (LDAP), and their role comes from the application's own user table. |
| Seed data | The shelf plan (the 22 shelf-slot rows and their colours) and the 64 Function values are loaded by the seed script. |

---

## 9. Reports
All reports are Admin only. They are on screen only, with no export.

| Report | Filters | Contents |
|---|---|---|
| **Library status** (current) | none | Total active samples. Available vs Empty (count and %). "Used by formulators" (count and %). Samples by category (top 8). Top 6 suppliers. Top 6 location categories. Key findings: the top function, supplier, location category and category. |
| **Expiry** | Reception date range; the year that splits older from recent samples | Expired (count and %). Expiring within 90 days. Expired samples by location category, by category and by hazard class. Older-vs-recent counts per category. |
| **Category deep-dive** | Category; reception date range | The category's share of the library. Its share of receipts in the date range. Used %. Per subcategory (by orientation for Fragrance, otherwise by Subcategory1): count, used count and used %. Over- and under-stocked findings (C-15). |

Discarded samples are left out of every report.

---

## 10. Links to other areas

| Direction | Other area | Data that crosses | Notes |
|---|---|---|---|
| Inventory reads from Ingredient Library | Ingredient Library | Ingredient ID, INCI name, chemical family | A sample links to at least 1 ingredient. Edits to the ingredient show up on every sample. Library search matches INCI names. |
| Ingredient Library reads from Inventory | Ingredient Library | The count and list of samples using an ingredient | Shown as "Used in N samples". It also blocks deleting an ingredient. |
| Inventory reads from Reference lists | Settings | Function, Physical Form, Supplier and Project **names** | Copied as text, so renaming a list entry doesn't update samples. A list entry can't be deleted while samples still use its name. |
| Orders write to Inventory | Orders | The order's name, category, source, function, project and requested quantity pre-fill a new sample. Received pieces are added to an existing sample. | Orders gets back the produced sample's ID and code and the received date. |
| Orders read from Inventory | Orders | The existing sample as the catalogue for "Existing sample" order types | The order keeps its own copy of the values it pre-filled. |
| Inventory reads from Users | Identity | Formulator list for checkout; who did each action | |
| Dashboard and notifications read from Inventory | Shared | Zero-stock count, pending requests, overdue checkouts | |

---

## 11. Data migration notes

### Tables to migrate
| Table | Contents |
|---|---|
| `samples` | Samples |
| `sample_pieces` | Pieces |
| `transactions` | Stock movements |
| `location_history` | Location history |
| `sample_requests` | Piece requests |
| `sample_ingredients` | Links between samples and ingredients |
| `shelf_slot_configs` | Shelf plan |
| `feedback` | Feedback (expected to be empty) |
| `sample_code_sequences` | Sample code counter (unused) |
| `saved_table_views` (key `library`) | Saved grid columns per user |

### Data quality problems to expect
1. **Nullable fields that the form now requires:** fragrance orientation, received pieces, net weight, sublevel, hazard class, project, batch/lot and document availability are null on older samples. Decide which defaults to fill or which flags to raise when migrating.
2. **Legacy Source values** outside Natural, Organic and Synthetic.
3. **Legacy Category values that are really orientations**, for example "Woody" or "Nut" stored in Category instead of Fragrance + orientation. The reports already map these.
4. **Names stored as text** for Function, Physical Form, Supplier and Project. Expect spelling variants and names that no longer match the lists. These need fuzzy matching to turn into real links.
5. **Shelf addresses without sublevels** from before sublevels existed. Two samples can share the same address with no sublevel, which the current rules would not allow.
6. **Requests from before piece tracking** have no PieceId and may have AmountG. Status values may include the old set (APPROVED, DENIED) where the backfill scripts didn't reach.
7. **Transactions from before SubjectUser and PieceId existed** have the formulator only in the note text. A backfill script fixed the unambiguous ones (`_backfill_custody.ts`). Others remain unlinked.
8. **Checkouts made by handing over a request have no SubjectUser** (see Open questions). Take the holder from the request's RequestedBy instead.
9. **TotalQtyG may not equal the sum of the pieces' original weights**, because the edit form lets it be changed without touching pieces. Keep pieces as the source of truth and reconcile.
10. **Pieces were rebuilt once** from a snapshot (`_stock_migrate_pre.ts` and `_post.ts`, `_stock_migrate_snapshot.json`). Check that those pieces' original weights are believable.
11. **RequestedBy and DecidedBy were overwritten** on returned requests (see Open questions). Who handed the piece over is only recoverable from the linked CHECKOUT transaction.
12. Seeded user accounts include real usernames ([redacted]). Do not carry test accounts into production.

---

## 12. Open questions and suspected bugs

### Suspected bugs
| # | Observation | Source |
|---|---|---|
| B-1 | **A handover against a request does not record who received the piece** on the CHECKOUT transaction. A direct checkout does. Any "what has X had" view that relies on the transaction misses request-based checkouts. | `requests/actions.ts`, `givePiece` |
| B-2 | **Logging the return overwrites the request's DecidedBy and DecidedAt** with the returning Admin and the return date. Who handed the piece over, and when, is lost from the request. | `stock-actions.ts`, `logPieceUsage` |
| B-3 | **Two Formulators can request the same piece at the same moment.** The "already requested" check and the insert are separate steps with no lock or unique constraint. | `requests/actions.ts`, `requestPiece` |
| B-4 | Checkout has the same race between "is it IN_STOCK" and the update. Two Admins could check out the same piece at once. | `stock-actions.ts` `checkoutPiece`, `requests/actions.ts` `givePiece` |
| B-5 | **Delete sample doesn't check for an order whose reception produced the sample.** That reference blocks the delete in the database, so it fails with an error instead of a clear message. It also gives no message when a delete is refused; it does nothing. | `library/[id]/actions.ts`, `deleteSample` |
| B-6 | **Editing a sample doesn't re-check Function, Physical Form or Supplier** against the lists (create does), and Project is never checked against its list. | `library/[id]/actions.ts`, `lib/sample-creation.ts` |
| B-7 | The edit form lets the Admin change the received grams and pieces (TotalQtyG and ReceivedQtyPcs) with no matching change to the pieces, so the received history can disagree with the pieces. | `library/[id]/actions.ts` |
| B-8 | A comment says the sample code is "never user-editable", but the edit form edits it. Which behaviour is intended? | `lib/validation.ts` |
| B-9 | Two lists of request statuses disagree: PENDING, APPROVED, DENIED, RETURNED in `lib/types.ts`, and PENDING, GIVEN, RETURNED, REJECTED, CANCELLED in `lib/piece-requests.ts`. The database comments list a third set. The second list is the one actually used. | `lib/types.ts`, `lib/piece-requests.ts`, schema |
| B-10 | **Discarding a sample leaves its checked-out pieces with their holders.** No return is forced, and the pieces stay CHECKED_OUT. | `library/[id]/actions.ts` |
| B-11 | Two category lists are defined (`categories.ts` and `taxonomy.ts`). `taxonomy.ts` has Subcategory1 values for Chemicals (Liquid, Powder…), but no form uses them, so the category report puts every non-fragrance sample under "Unspecified". | `lib/taxonomy.ts`, `lib/reports.ts` |
| B-12 | The "Feedback due" KPI counts GIVEN requests with no feedback. Nothing creates feedback, so the number only grows. Because returning a request moves it to RETURNED, it actually counts requests still out. The menu entries "Pending Feedback" and "Sample Feedback" lead to pages that don't exist. | `lib/dashboard.ts`, `lib/nav.ts` |
| B-13 | View pages (library, sample detail, rack, requests) only check that the user is logged in. Director, Supply Chain and CSS can open them by URL even though the menu hides them. Is that intended? | the page files |

### Open questions
1. **Restock lot and expiry:** a restock (from the sample page or a repeat order) keeps the sample's old expiry date and batch/lot. Should each delivery's pieces carry their own lot, expiry and supplier CoA?
2. Should the **reception date** be overwritten by a restock (current behaviour), or should the first-received date be kept?
3. **Net weight:** what is it, as opposed to received grams? Per piece, or the label weight?
4. **Sample code:** should automatic generation (`S-<yy><nn>`) be switched back on? Under what rules is a code allowed to change?
5. **Stock levels:** is "zero vs available" enough, or is a minimum or reorder level wanted? (The amber "low" level was removed on purpose on 2026-09-15.)
6. **Checkout limits:** are 10 and 14 days fixed, or should they be configurable per category or per hazard class?
7. **Can expired samples be checked out or requested?** Today nothing blocks it, and expiry only appears in the reports and the grid.
8. **Movement type MOVE** is defined but never written. Should moving a sample be its own action with its own log entry, rather than editing the address?
9. **Shelf-plan bands:** the Chemicals A–B and Natural C–E bands, where the level is chosen manually, were still awaiting confirmation from the lab lead.
10. **Subcategory2** (Natural, Organic) is unconfirmed and not captured anywhere.
11. Should **Feedback** be built, or dropped?
12. Should an Admin be able to **request pieces on behalf of** a Formulator, or check a piece out to a non-Formulator?

---

## 13. Feature-request drafts

### FR-INV-01: Sample master
- **Module:** Inventory
- **Feature:** Sample library (list, detail, create, edit, discard, restore, delete)
- **Entity:** Sample
- **Fields:** SampleCode, RmName, Category, FragranceOrientation, Function, PhysicalForm, Source, Supplier, Project, HazardClass, ExpiryDate, ReceptionDate, TotalReceivedG, ReceivedPcs, NetWeightG, BatchLot, DocumentAvailability, Shelf (Letter, Level, Sublevel), IsDiscarded, DiscardReason, DiscardedAt, DiscardedBy, audit fields
- **Grid columns:** default Code, RM Name, Category, Shelf (with swatch), Remaining g, Flags, Supplier, Expires. The other fields are optional, and the column choice is saved per user.
- **Filters:** one free-text search (including INCI names); active or discarded; zero stock only
- **Details tabs:** Details · INCI ingredients · Stock by piece · Transactions · Location history
- **Related panel:** linked ingredients (open the ingredient); orders that produced or re-ordered this sample
- **Actions allowed:** Create, Edit, Discard (reason), Restore, Delete (only with no dependents), Open
- **Permissions:** view for Admin and Formulator; everything else Admin only

### FR-INV-02: Pieces and stock movements
- **Module:** Inventory
- **Feature:** Container tracking: receive, check out, return with usage, discard, restock
- **Entities:** Piece, StockMovement
- **Fields:** Piece: Index, OriginalWeightG, RemainingWeightG, Status, HolderUser, CheckedOutAt, DiscardReason, DiscardedAt, DiscardedBy. Movement: Type, QuantityG, PerformedBy, SubjectUser, Piece, Request, Note, OccurredAt.
- **Grid columns** (pieces on the sample detail): #, Original g, Remaining g, Status, Holder, Days out (amber at 10, red at 14)
- **Filters:** none on the sample page; by status and holder on the checkout list
- **Details tabs:** the movement history per sample
- **Related panel:** the sample header with calculated remaining g and pieces
- **Actions allowed:** Check out (Formulator, date), Log return (g used, date), Discard (several pieces, reason), Restock (g; in future, pieces, lot and expiry)
- **Permissions:** Admin only. Formulators see it read-only.

### FR-INV-03: Piece requests and checkouts
- **Module:** Inventory
- **Feature:** Formulator asks for a container; Admin gives or rejects; return closes the request
- **Entity:** PieceRequest
- **Fields:** Sample, Piece, RequestedBy, Purpose, Status, GivenBy, GivenAt, RejectionReason, ReturnedBy, ReturnedAt, ActualUsageG. Recording who gave the piece and who logged the return separately fixes B-2.
- **Grid columns:** Pending: Asked, Formulator, Sample, Piece, Purpose. Out: Sample, Piece, Holder, Since. Answered: Date, Formulator, Sample, Piece, Used, Outcome, By.
- **Filters:** role-scoped (an Admin sees everything, a Formulator sees their own); status
- **Details tabs:** none
- **Related panel:** the piece's current status and holder
- **Actions allowed:** Request (Formulator), Cancel (the requester, while pending), Give and Reject (Admin; reject needs a reason), Log return (Admin)
- **Permissions:** as listed under Actions allowed

### FR-INV-04: Shelf locations
- **Module:** Inventory
- **Feature:** Rack map, shelf-plan defaults, sublevel assignment, location history
- **Entities:** ShelfSlotConfig, LocationHistory
- **Fields:** ShelfSlotConfig: Source, Category, Orientation, Letter, Level, LetterRange, LevelRange, IsManualLevel, ColorHex. LocationHistory: Address, MovedAt, MovedBy, Note.
- **Grid columns:** the rack is a 10 × 5 grid of drawers with sample chips and health dots. Location history: Address, Date, By, Note.
- **Filters:** select a cell to drill down
- **Details tabs:** cell detail
- **Related panel:** legend (what each cell holds)
- **Actions allowed:** view. Moving a sample happens through Edit today; a dedicated Move action is suggested. Shelf-plan maintenance currently happens through the seed script only (suggested: an Admin screen).
- **Permissions:** view for Admin and Formulator; edit for Admin

### FR-INV-05: Receive ordered material
- **Module:** Inventory (called from Orders)
- **Feature:** Book a delivery into the library, as a new sample or as a restock of an existing one
- **Entities:** Sample, Piece, StockMovement, plus the order fields that are updated
- **Fields:** the full sample form (new sample) or ReceptionDate, ReceivedG, ReceivedPcs, PieceMode and weights (restock)
- **Grid columns:** not applicable
- **Filters:** not applicable
- **Details tabs:** not applicable
- **Related panel:** order summary; requested vs received quantity (C-9)
- **Actions allowed:** Receive (once per order)
- **Permissions:** Admin

### FR-INV-06: Inventory reports
- **Module:** Inventory
- **Feature:** Library status, Expiry, Category deep-dive
- **Entity:** read-only queries over Sample, Piece and StockMovement
- **Fields:** see §9
- **Grid columns:** charts and KPI cards
- **Filters:** reception date range, split year, category
- **Details tabs:** one page per report
- **Related panel:** links to the filtered library
- **Actions allowed:** View. Export is suggested.
- **Permissions:** Admin

---

## 14. Suggested additions: not in the current system

These are typical for a cosmetics sample inventory. **None of them exist today.** They are listed so the rebuild can decide on each one deliberately.

| # | Suggestion | Why |
|---|---|---|
| S-INV-1 | **Lot per receipt.** Each delivery records its own supplier lot, manufacture date, expiry date and CoA, and pieces belong to that lot. | Today a sample has one lot and one expiry for all time, so restocks lose traceability. |
| S-INV-2 | **Expiry and retest management.** A retest date, an extend-after-retest step, and a quarantine or blocked status. | Expired material can currently be handed out. |
| S-INV-3 | **Block issuing expired, quarantined or blocked stock.** Allow it only by Admin override with a recorded reason. | |
| S-INV-4 | **Lot traceability to trial batches and formulas.** Record which piece or lot, and how many grams, went into which trial. | Today usage is in grams with no destination. |
| S-INV-5 | **Barcode or QR labels per piece**, with printing and scan-to-checkout or scan-to-return. | |
| S-INV-6 | **Storage conditions per sample:** temperature range, light, humidity and segregation class. Warn when the hazard class conflicts with the shelf zone. | |
| S-INV-7 | **SDS and CoA attached to the sample or lot.** Today only a YES/NO flag. Documents exist only on orders. | |
| S-INV-8 | **Minimum stock or reorder level**, with an alert and a "re-order" shortcut that creates an Orders request. | |
| S-INV-9 | **Scheduled alerts by email or Teams:** overdue checkouts, expiring within N days, zero stock. | Currently only shown when someone opens a page. |
| S-INV-10 | **Excel export** of the library, pieces and movements, and an **Excel import** for bulk loading. | |
| S-INV-11 | **Stock-take / cycle count:** record a counted weight against the system weight and post an adjustment movement with a reason. | There is no way to correct a weight today except usage or discard. |
| S-INV-12 | **Dedicated Move action** (the MOVE movement type), with the reason recorded. | |
| S-INV-13 | **An Admin screen for the shelf plan**, instead of the seed script. | |
| S-INV-14 | **Hazard detail:** GHS pictograms, signal word and H/P statements per sample, or taken from its ingredients. | |
| S-INV-15 | **Disposal record:** method, waste category and certificate for discarded hazardous material. | |
