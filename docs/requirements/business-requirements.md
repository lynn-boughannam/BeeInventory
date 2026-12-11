# BeeSample: Sample Library and Ingredient List business requirements

Dec 11, 2026 · @Lynn Bou Ghannam

## Summary and approach

BeeSample is being rebuilt in .NET with the same purpose and the same look: a **Sample Library** of raw-material samples, an **Ingredient List** (INCI master) that every sample links to, and the stock of each sample tracked per piece (container). BeeSample is a standalone app, not part of a PLM. These requirements come from the business rules of the current BeeSample; technical design, code references and known bugs are left out.

**Decisions taken (11-Dec-2026)**

| # | Decision | What it means for the business |
| --- | --- | --- |
| 1 | A **sample** has a type. Today every sample is a raw material; **packaging** samples will be added later. | Stock rules (receive, issue, return, discard, locations) are written once and apply to any sample type. Raw-material-only rules (INCI, shelf plan by source and category) apply to raw-material samples. |
| 2 | The **Ingredient List (INCI)** is master data, shared by every area. | One record per INCI. Samples and sample orders point to it. |
| 3 | Lists (supplier, function, physical form, project, chemical family, regulatory function) are **linked, not typed as text**. | Renaming a list entry updates it everywhere. No spelling variants. |
| 4 | Master data (ingredients, list entries) is **deactivated, never deleted**. Samples keep **discard and restore**. | Old records stay visible in history. Deactivated entries can't be picked for new records. |
| 5 | **Each delivery gets a serial number** that tracks its batch. | Every piece can be traced back to the delivery and batch it came from. |
| 6 | **Duplicate INCI names are blocked**, ignoring case and spacing. | One ingredient, one record. Existing duplicates are merged when the data is brought over. |

**What changes compared with today**

- Each delivery of a sample keeps its own serial number, batch and expiry, so restocks no longer overwrite the history.
- Quantities are held in the **sample's unit of measure**. Raw materials use grams; packaging will use pieces.
- Behaviours that are bugs today are written here as the intended rule (for example, recording who handed a piece over).

## Scope and roles

The lab keeps a physical library of raw-material samples on a numbered rack. BeeSample must answer: what samples do we have, where is each one, how much is left per piece, who is holding it, and what has happened to it since it arrived.

**In scope**

- Ingredient List (INCI) with regulatory, safety and environmental data
- Sample Library: samples linked to their ingredients
- Stock: receiving deliveries, pieces, issuing to formulators, returns with usage, discard
- Locations & Stock: rack locations and location history
- Requests & Checkouts: formulator requests for pieces
- Overdue and expiry warnings
- Receiving ordered material into the Sample Library (the hand-off from Orders)
- Reports: library status, expiry, category deep-dive

**Out of scope here**

- The sample order workflow before receipt (approval, supply chain, purchase request). It is covered by the Orders requirements.
- Formulas and costs. BeeSample doesn't hold them.
- Packaging samples. The design must allow them, but their rules come later.

**Roles**

| Role | What they do |
| --- | --- |
| Admin | Maintains the Sample Library and the Ingredient List: adds and edits samples and ingredients, receives, checks out and takes back pieces, discards and restores, maintains lists, sees reports |
| Formulator | Browses the Ingredient List, the Sample Library and the rack; requests pieces; cancels own requests; sees what they hold |
| Supply Chain, CSS | Handle supplier documents in Orders; no Sample Library actions |
| Director | No Sample Library function |

Access to view pages must be decided per role (see Decisions still needed). Today hidden pages still open by link for any signed-in user.

## Ingredient List (INCI)

One record per INCI name holds the compliance and safety facts the lab needs to judge a raw material. Samples and orders link to it, so a correction shows everywhere at once.

**Information held**

| Group | Information | Values |
| --- | --- | --- |
| Identity | Code (automatic, INCI0001, not editable), INCI name, chemical family, regulatory function, molecular formula, molecular weight, CAS numbers (several per ingredient) | INCI name is the only required field |
| Regulatory | EU regulation, EU annex, restriction, EU opinion, China listed | Yes / No / not recorded; annex, restriction and opinion as text |
| Safety | Endocrine disruptor, CMR, dermal absorption (DAP), NOAEL (mg/kg bw/day) | ED and CMR: Yes / No / Not available / not recorded |
| Environmental | Biodegradability, PBT, aquatic toxicity, aquatic hazard statements (e.g. H411) | Biodegradability: not biodegradable / readily biodegradable / not applicable |
| Ratings and notes | YUKA rating, INCI Beauty rating, Beesline rating, comments | Ratings 1–5 |

**Rules**

1. INCI name is required. All other data is optional, because dossier data arrives in pieces.
2. Every new ingredient gets the next INCI code. Codes never repeat and can't be edited. INCI names must be unique, ignoring case and spacing; a duplicate is refused and the existing ingredient is shown.
3. An ingredient can have any number of CAS numbers. Duplicates on the same ingredient are ignored.
4. "Not available" on endocrine disruptor or CMR is a real answer from a dossier. It is different from "not filled in".
5. An ingredient is **incomplete** when all 16 regulatory, safety, environmental and rating fields are empty. One filled field clears the flag; "No" and "Not available" count as filled.
6. Incomplete is a warning only. It never blocks saving the ingredient or using it on a sample or order.
7. An ingredient in use by any sample or order can't be deactivated until it is replaced there. The screen says where it is used.
8. When a sample order names an INCI that isn't in the master, the system matches it ignoring case. If there is no match, it creates an incomplete placeholder ingredient with just the code and name. Each typed name is one ingredient, even if it contains a comma.

**Screens**

- **Ingredient list:** search by INCI name, code, CAS number, chemical family or regulatory function. Users choose which columns to show and the choice is remembered. Incomplete records are highlighted. A "Used in" count shows how many samples use each ingredient.
- **Ingredient detail:** identity, ratings, regulatory, safety, environmental, comments, and the full list of samples and orders that use it.
- **New and edit ingredient:** Admin only.

**Ingredient lists:** Chemical family and Regulatory function. Names are unique (ignoring case), 1–100 characters, and maintained by the Admin.

## Sample Library: samples and lists

A sample is one material from one supplier source, kept once however many deliveries arrive. Every sample has a type: **raw material** is the only type now; **packaging** will be added later with its own fields.

**Information held for every sample**

- Sample code (unique, including discarded samples), RM name, sample type, supplier, unit of measure (grams for raw materials)

**Additional information for a raw-material sample**

| Information | Values / rule |
| --- | --- |
| INCI composition | At least one ingredient from the Ingredient List |
| Category | Chemicals, Wax, Colorant, Extract, Oils, Herbs, Essential Oils, Fragrance |
| Fragrance orientation | Required only for Fragrance: Woody, Sweet, Fruity, Floral, Refreshing, Aquatic, Men, Spicy, Oriental, Herbal, Citrus, Nuts, Powdery |
| Source | Natural, Organic, Synthetic |
| Function, physical form, project | Picked from their lists |
| Hazard class | Hazardous, Non-hazardous |
| Documents available | Yes / No |
| Net weight (g) | Optional (purpose to confirm) |

**Rules**

1. Sample code is required and unique. Whether codes are typed or automatic is still to decide.
2. Fragrance orientation is kept only when the category is Fragrance.
3. Supplier, function, physical form and project must be active entries of their lists.
4. A sample can be discarded with a reason (1–500 characters), recording who and when, and restored later. Discarding keeps all its history.
5. A discarded sample can't be edited, received, issued or have pieces discarded until it is restored.
6. Pieces still out with a formulator must be returned before the sample is discarded.
7. A sample can be deleted permanently only if nothing has ever happened to it (no movements, requests or orders).

**Screens**

- **Sample Library:** one search across code, RM name, supplier, function, physical form, category, orientation, source, project, batch, serial number, and the INCI names of linked ingredients. Users choose columns and the choice is remembered. Filters: active or discarded, and zero stock only. Default sort: newest first.
- **Sample detail:** details, INCI ingredients, stock by piece, transaction history, location history.
- **Add Sample and Edit sample:** Admin only.

**Shared lists (System Settings):** Supplier, Function, Physical form and Project. Names are unique (ignoring case) and 1–100 characters. Renaming updates every record. An entry in use can only be deactivated. A supplier named on a sample order is added to the supplier list if it is new.

## Receiving stock: deliveries and pieces

Every delivery of a sample is received as one or more weighed containers (pieces). The piece is the unit that is stored, issued, returned and discarded.

**Information recorded per delivery**

- Serial number, reception date, quantity received, number of pieces, batch/lot, expiry date
- Each delivery has its own serial number, batch/lot and expiry, and every piece carries its delivery's serial number. Today one batch and one expiry apply to the sample for all time.

**Information recorded per piece**

- Piece number (#1, #2, #3… per sample, never reused), delivery serial number, original quantity, remaining quantity, status, current holder and since when

**Piece statuses**

| From | To | When |
| --- | --- | --- |
| (new) | In stock | A delivery is received |
| In stock | Checked out | Issued to a formulator |
| Checked out | In stock | Returned with some quantity left |
| Checked out | Depleted | Returned with nothing left |
| In stock | Discarded | Discarded with a reason |

Depleted and Discarded are final. A checked-out piece must be returned before it can be discarded.

**Rules**

1. The piece quantities of a delivery must add up exactly to the quantity received (to 0.01 g).
2. Pieces can be split automatically (equal parts, the last one takes the rounding) or entered one by one, up to 500 pieces.
3. A piece's original quantity never changes. Its remaining quantity changes only when usage is logged.
4. **Current stock is never typed in.** It is always the total remaining in pieces that are In stock or Checked out.
5. Issuing a piece does not reduce stock; only logging usage does.
6. Receiving more of an existing sample adds new pieces to it and keeps the first reception date, with the latest shown separately (proposed, D3).
7. Quantity received must be more than 0. Total received is the sum of all deliveries and can't be edited by hand.
8. Each stock action and its history entries are saved together, or not at all. An action on a piece that changed since the screen was opened is refused with a message.

## Requests & Checkouts: issuing, returns and discard

Formulators ask for a specific piece; the Admin hands it over, takes it back and logs how much was used. The Admin can also check a piece out directly without a request.

**Request statuses**

| From | To | When | Who |
| --- | --- | --- | --- |
| (new) | Pending | Formulator requests a piece, with an optional purpose | Formulator |
| Pending | Given | Admin hands the piece over | Admin |
| Pending | Rejected | Admin rejects, with a reason | Admin |
| Pending | Cancelled | Requester withdraws it | The requester only |
| Given | Given and returned | Admin logs the return and usage | Admin |

**Rules**

1. Only formulators raise requests. A request names one piece, which must be In stock, belong to a sample that isn't discarded, and have no other pending request.
2. Only one person can get a piece. If two people act at the same moment, the second is refused.
3. Each request is answered once. Rejecting needs a reason and doesn't touch the piece.
4. Giving a request checks the piece out to the requester. Checking out directly needs a formulator and a date.
5. Checkout and return dates can be backdated but not in the future. The return is dated with the actual return date.
6. Usage can be logged only on a checked-out piece: 0 or more, up to its remaining quantity. 0 means it came back untouched.
7. After a return the piece goes back to In stock, or to Depleted when nothing is left. The holder is cleared.
8. Returning a requested piece closes the request and records the quantity actually used.
9. The history keeps **who handed over, when, to whom, who logged the return, when, and the quantity used**. None of these are overwritten.
10. Discarding pieces needs a reason; several can be discarded at once. The remaining quantity is recorded as discarded.

**Transaction history (per sample, never edited or deleted)**

- Receipt, Checkout, Return with usage, Discard, Move
- Each entry shows date, quantity, piece, the person it concerns, who recorded it, and a note

**Requests & Checkouts screen**

| Section | Admin sees | Formulator sees | Actions |
| --- | --- | --- | --- |
| Waiting | All pending requests, oldest first | Own pending requests | Admin: give or reject. Formulator: cancel |
| Out with formulators | All checked-out pieces, longest out first | Pieces they hold | Admin: log return |
| Answered | Recent answered requests, newest first | Own | None |

The piece list on the sample page tells a formulator why a piece can't be requested: with someone, already requested, nothing left, or discarded.

## Locations & Stock

Raw-material samples sit on a rack of 10 letters (A–J) by 5 levels, each cell holding up to 6 samples. An address is written G3, or G3-2 with a sublevel. Packaging samples will need their own storage areas, so locations must not be limited to this one rack.

**Shelf plan**

A shelf plan decides the default zone for a raw-material sample and gives each cell its colour. The Admin maintains it in System Settings, because it has changed before and must change without a new release.

1. **Source first:** Natural and Organic each have their own zone whatever the category.
2. Then **category**; for Fragrance, the **orientation**.
3. The most specific matching rule wins. Some zones are a band of letters or levels where the Admin picks the level.

**Rules**

1. The default address can always be overridden by the Admin.
2. Sublevels: the first sample in a cell needs no sublevel; later ones take the lowest free number 1–5. A chosen sublevel must be free. A full cell refuses new samples.
3. Discarded samples don't occupy a cell.
4. Moving a sample is its own action, with a reason, and is recorded in the location history (date, address, who, note). The first entry is the address at first receipt.

**Locations & Stock screen (Admin and Formulator, read-only)**

- 10 × 5 rack tinted with the shelf-plan colours, listing the samples in each drawer with a stock dot: green has stock, red dashed zero, grey discarded
- A drawer's tag turns red if any sample in it has zero stock
- Category legend of what each letter and level holds
- Clicking a drawer lists its samples with their stock

## Expiry, alerts and notifications

Today the only alerts are on-screen: overdue checkouts and counts on the dashboard. Nothing is emailed and nothing blocks issuing expired stock.

**Current rules to keep**

1. A checked-out piece shows a **warning from 10 full days** and is **overdue from 14 full days** after it was issued.
2. Overdue pieces appear in the notification bell: the Admin sees all of them, a formulator only their own.
3. Stock level is either **Zero** or **Available**. There is no low-stock level today; it was removed on purpose.
4. **Expired** means the expiry date has passed; **expiring soon** means within the next 90 days.

**Dashboard figures**

- Pending sample requests
- Zero-stock samples (opens the filtered Sample Library)
- Discarded samples
- Incomplete ingredients (new; opens the filtered ingredient list)

**To decide** (see Decisions still needed): blocking expired stock from being issued, configurable 10/14-day limits, a minimum stock level, and email or Teams alerts.

## Reports

Three reports carry over, for the Admin only. Discarded samples are left out of all of them. Export to Excel is new.

| Report | Filters | Shows |
| --- | --- | --- |
| Library status | None | Active samples; available vs zero stock (count and %); samples used by formulators (at least one return logged); samples by category; top suppliers; top location categories; key findings (top function, supplier, location category, category) |
| Expiry | Reception date range; year splitting older from recent stock | Expired (count and %); expiring within 90 days; expired by location category, category and hazard class; older vs recent per category |
| Category deep-dive | Category; reception date range | The category's share of the library and of receipts; % used; per subcategory (orientation for Fragrance): count, used, % used; over- and under-stocked subcategories |

**Definitions used by the reports**

- **Location category:** the source for Natural and Organic; "Orientation-Fragrance" for fragrances; otherwise the category.
- **Over- and under-stocked:** only subcategories with at least 5 samples, and only when there are at least 3 of them. Each is ranked by % used and by sample count. The 3 used much more than their share of samples are under-stocked; the 3 used much less are over-stocked.
- Charts show the top entries and group the rest as "Other", so nothing is dropped.

## Link with Orders

Orders end where the Sample Library begins: when the ordered material arrives, the Admin receives it into the library from the order.

**Receiving an order**

1. Only an order that is waiting for receipt can be received, and only once.
2. **Re-order of an existing sample from the same source:** a new delivery (with its serial number) and its pieces are added to that sample. The order is closed as received and points to the sample.
3. **Any other order:** a new sample is created through the Add Sample form, pre-filled from the order (name, category, source, function, project, ingredients). The order is closed as received and shows the new sample code.
4. The screen compares quantity requested with quantity received (match, short by, over by). A difference is shown in red but never blocks receipt.
5. The order and the stock are updated together, or not at all.

**Other links**

- Orders pick ingredients from the Ingredient List, or type a new INCI name (see Ingredient rule 8).
- Orders pick a supplier from the supplier list, or add a new one.
- Supplier documents (CoA, SDS) stay with the order (see D9).
- A sample's page shows the orders that created or re-ordered it; an ingredient's page shows the orders that reference it.

## Data to bring over from the current system

All ingredients, samples, pieces, movement history, location history, requests, the shelf plan, the lists and supplier documents are brought over. The business needs to review the clean-up points below before go-live.

| Area | Clean-up needed | Who decides |
| --- | --- | --- |
| Ingredients | Starter ingredients without a code get one. Duplicate INCI names (case, spacing, punctuation) and placeholder ingredients from orders are reviewed and merged. | Admin |
| Ingredients | Invalid CAS numbers; chemical family and regulatory function values that aren't in any list; ratings outside 1–5 | Admin |
| Lists | Supplier, function, physical form and project names typed as text are matched to one list entry each | Admin |
| Samples | Older samples are missing required data (orientation, hazard class, project, batch, documents flag). Decide defaults or flag them for completion. | Admin |
| Samples | Old source values outside Natural/Organic/Synthetic; old categories that are really fragrance orientations (e.g. Woody) | Admin |
| Deliveries | Existing pieces have no delivery serial number. Each sample's existing pieces are grouped into one starting delivery, keeping today's batch and expiry. | Admin |
| Stock | Total received that doesn't match the pieces; pieces are kept as the true figure | Admin |
| Locations | Samples sharing an address without a sublevel | Admin |
| History | Old requests and transactions where the formulator is only in the note text | Admin |
| Users | Every user is mapped to their company account; test accounts are not brought over | IT |

Sample feedback is not brought over (nothing was ever recorded).

## Decisions still needed

None of these change how the data is shaped, so they can be settled during design sign-off.

| # | Question | Why it matters | Recommendation |
| --- | --- | --- | --- |
| D3 | Keep the first reception date when a sample is restocked? | Today a restock overwrites it, so the age of the sample is lost. | Keep first, show latest separately |
| D4 | Sample codes typed or automatic? Can a code change? | Today codes are typed and editable; an automatic S-yy## format exists but is switched off. | Automatic, not editable |
| D5 | Block issuing expired stock? | Today expired material can be handed out. | Block, with an Admin override and reason |
| D6 | Minimum stock level and reorder alert? | Today only Zero or Available. | Decide per sample type |
| D7 | Are 10 and 14 days fixed for overdue checkouts? | Could differ by category or hazard class. | Keep fixed, make it a setting |
| D8 | Email or Teams alerts for overdue, expiring and zero stock? | Today alerts appear only when someone opens a page. | Yes, weekly digest |
| D9 | Attach CoA and SDS to the sample and ingredient? | Not in the current system; documents sit only on the order. | Decide when documents are scoped |
| D10 | Which roles can view the Ingredient List, the Sample Library and the rack? | Today Director, Supply Chain and CSS can open them by link. | View for all BeeSample users; edit as per roles |
| D11 | Record who changed which ingredient field, and approve regulatory changes? | Compliance data usually needs a change history. | History yes; approval later |
| D12 | Can formulators complete placeholder ingredients or suggest edits? | Placeholders today wait for someone to notice them. | Suggest edits; editor approves |
| D13 | Can the Admin request on behalf of a formulator, or check out to non-formulators? | Today only formulators can hold pieces. | Business to decide |
| D14 | What is net weight, and what does the Beesline rating measure? | Both exist without a clear definition. | Define or drop |
| D15 | EU opinion: Yes/No or text? Should restrictions be structured (annex entry, max %, product type, label warning)? | Structured restrictions allow automatic formula checks later. | Structured, when formulas are scoped |
| D16 | Keep subcategories for non-fragrance categories? | They exist but nothing fills them in. | Define the list or drop |
