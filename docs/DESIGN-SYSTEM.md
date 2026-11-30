# Sweet Cream & Grill — Pink & White

Visual acceptance evidence is tracked separately in the [UI/UX audit](UI-UX-AUDIT-REPORT.md). The 24O.9 preflight did not verify or change any design tokens.

Theme 5, Pink & White, is the final approved theme for both customer and administrative interfaces. Burgundy and Cream are no longer approved brand colours. This specification supersedes previous prompts and intermediate palettes; changes require explicit project owner approval.

## Customer tracking and history (24N)

Show the public order number, never the route ID, as the reference. Put the current status and fulfillment timeline before the historical receipt on mobile. Pair color and icons with explicit labels: received is not accepted, and cancelled is not refunded. Present the live connection and last successful REST synchronization alongside progress. Label restaurant-local times once; use labeled UTC when the configured zone is unavailable. Render the original line totals and payment status independently. Never infer a refund amount, stage timestamp or current product photograph from an order total, sync time or catalogue entry.

## Customer checkout (24M)

Keep the receipt visible beside the contact and fulfillment details on desktop and in normal flow on mobile. Show actual items and label the basket estimate before review. Only an eligible, unexpired server quotation can show the reviewed amount and the placement action. Never substitute zero for an unknown delivery charge. Use labeled field groups, a single pink focus indicator, and keyboard-operable cards for the enabled payment methods. Stripe owns the card-entry fields on the authorized order page.

## Confirmation dialogs (24L)


Use the shared Material `ConfirmDialog` for a yes/no decision. Name the action, not the button position: **Keep Items / Clear Basket** or **Cancel / Confirm Refund**. Start focus on the safer choice. A confirmation authorizes a request; it does not mean the backend succeeded. Required-input order commands keep their forms and use the same visual treatment.

Use a white panel up to 440px wide, 16px mobile margins and corner radius, 24px padding, and a circular Lucide icon. Use Poppins for the 24px title and Inter for the 14px description. Actions wrap with a 12px gap and a 44px minimum height. Reserve warning and danger colours for consequential actions; always convey meaning in text as well.

## Shared palette

**Full customer basket (24K).** Group products in one card with horizontal rows and managed thumbnails. Keep customizations visible; let long rows grow. Use a sticky receipt on desktop and a normal-flow receipt on small screens. Separate the fulfillment draft from the server-confirmed method. Never label an unknown delivery fee as free or present an unresolved total as payable. Keep the specific validation message beside checkout.

Use `--scg-*` properties from `src/SweetCreamAndGrill.Client/src/styles/_tokens.scss`. Names below omit the prefix.

| Roles | Value |
|---|---|
| primary | #C42D79 |
| hover / pressed | #A92365 / #951E59 |
| light / footer | #FCE4EF |
| header / background / surface / white (on primary) | #FFFFFF |
| alt | #FFF5F9 |
| text / heading | #252525 |
| muted | #696169 |
| border / strong | #EED6E2 / #DDAEC5 |
| disabled / disabled-text | #F3EFF1 / #756B71 |
| success / warning / error / info | #166534 / #92400E / #B91C1C / #1D4ED8 |

## Use and accessibility

**Menu search and shopping basket (24J).** The search wrapper owns the border and pink keyboard focus ring; do not stack a second outline on the text input. Keep the clear button named and keyboard accessible. The desktop basket is a compact sticky panel with small managed product thumbnails, a scrollable item list and an always-reachable summary. Distinguish an empty basket from a failed load. Show the zero subtotal only for an empty basket; never substitute zero for unknown delivery fees. Disable the purchase action when the server does not allow checkout, but keep a separate route to review or correct the basket. The mobile basket bar shows the real count and either the returned payable total or a labeled food subtotal.

**Customer footer (24I proposal, pending persistence approval).** Use the existing footer and strong-border tokens, responsive content-width grid, 24–32px column gaps, 32px vertical padding and a compact 16px legal bar. Render only visible nonempty groups. Read configured branding, contact details, availability and opening hours from `RestaurantContext`; use restaurant-local dates and special hours. Render optional labels and descriptions as text, provide accessible names on social icons, and omit unconfigured legal links. The Website Footer editor should preview the same presentation with an in-memory draft, without publishing or navigating away from the editor.

### Customer menu above the catalogue (24H)

Keep the configured banner, its crop and rounded corners unchanged. Use a 20px header inset and 16px between banner, restaurant summary, fulfillment toolbar and menu navigation. Place the service status beside the restaurant name and wrap the address, phone, hours disclosure and scheduling link below the description. Display only the relevant closing or next-opening time, using the backend availability response and restaurant time zone. Show any merchant pause message. Keep the full weekly and special schedule behind the hours action. Do not duplicate the address in the fulfillment toolbar. Menu names come from the catalogue; use a scrolling tab rail with adjacent search on desktop and a separate search row on narrow screens.

### Authentication (Step 24G)

Customer sign-in and registration share a split layout: restaurant-managed banner and brand message on soft pink, and a white form area capped at 450px. Use the brand message alone when no banner is configured. At narrow widths replace the photo panel with a compact brand header. Keep operator sign-in separate: a 440px centered card on neutral gray, with no public registration link.

Use the shared `scg-auth-field` for visible labels, 48px outlined entries, focus rings, field-specific validation and an independently named password visibility control. Retain native autocomplete, paste and Enter behavior. Keep the primary action full-width and separate account navigation from submission. Never infer account existence or lockout from a generic failed sign-in, and do not show unsupported recovery actions.

### Order workspace (24F)

Use compact white tickets for the paginated live queue and a scrollable transaction table for history. Show actual connection state separately from last successful REST sync, and current order acceptance separately from restaurant opening hours. Label scheduled tickets, show one restaurant time zone, and format original monetary values with their recorded currency. Queue summary counts describe the workload, not just the visible page; history reporting cards have their own labeled date range. Expand one ticket on demand for item details and server-permitted actions. Confirm every mutation; cash receipt is never implicit in completion. Do not depict paginated tickets as complete Kanban columns.

Step 23 uses responsive operator cards with order number, stage, receipt time and payment status in text. Keep contact details off live cards. Show the authoritative cash/refund ledger separately from fulfillment actions. Sound is optional and user-activated; connection state, incoming order text and the notifications panel work without audio. Settings use Material tabs and labelled dialogs; weekly drafts require an explicit whole-week save.

### Operator workspace (Step 24B)

Use the admin-only rules in `src/styles/_admin.scss` inside the client. The canvas is neutral `#F8F9FB`, not pink. Use white for the sidebar, header and cards; `#E7E7EB` for dividers and `#EED6E2` for brand borders. Reserve `#FCE4EF` for selection and `#FFF5F9` for occasional accents. Customer tokens and surfaces are unchanged.

Use a 240px desktop rail (68px collapsed), one 19px icon per destination, left-aligned text, a 64px header and 24px workspace padding. Below 960px use the Material drawer. Keep account actions keyboard-accessible through the Material menu. Display real restaurant availability and unread counts.

Pair a single 24–28px Poppins title with a short description and contextual primary action. Use Inter for controls and tables. Cards have a 12px radius; controls have an 8px radius and a 40px minimum height. Place filters next to results and allow wide tables to scroll inside their own region. Status indicators require text as well as color. Use returned thumbnail URLs and actual operational counts only; do not generate extra requests for decorative metrics.

### Restaurant Overview (Step 24C)

### Delivery zones and restaurant settings (24E)

Use the shared admin spacing tokens in these two views. Zone cards pair persisted postcode tags with labeled pricing facts. Unavailable data is not zero; distinguish a configured fee from a basket quote. Place activation in a confirmed contextual action. Keep the checker narrower than the zone grid.

Use a profile summary and compact Material tabs for settings. Show editable business and address fields separately, keep currency and time zone read-only, and distinguish fulfillment preferences from live availability. Cash uses a single control for both fulfillment methods; checkout advertisement is not evidence of provider health. Profile edits, versioned settings and managed image operations have distinct save boundaries. Keep unsaved tab drafts visible and warn before leaving.

**Shared spacing (24D).** Use the scoped `--admin-*` spacing variables in `_admin.scss`: 12px between actions, 8px between icons and text, 16px between fields, 20px between grouped cards, and 24px between sections and for standard desktop page/card padding. Controls use 40px button and 42px input minimum heights, 8px control radii, 12px card radii and approximately 56px data rows. Reuse `.button-group`, `.form-actions`, `.table-actions`, `.toolbar` and `.page-actions`; groups must wrap rather than clip. Dialog actions use the same gap. Customer controls do not inherit these tokens.

**Opening hours.** Align day, service switch, two minute-resolution fields and icon actions on desktop. Stack them inside labeled day groups when the workspace is narrow. Show “Next day” for overnight periods. Copy replaces target drafts only; weekly changes have a shared save/discard footer. Special-date changes are independent and explicitly described as such.

Keep the dashboard within a 1440px content width. Use a 12-column grid: four KPI cards, an 8:4 sales/distribution row and two operational panels. Reflow by available workspace width so an expanded sidebar does not squeeze charts; only the recent-orders table should scroll horizontally. Use distinct Lucide marks, restrained semantic tints and large tabular figures. Avoid decorative trends.

Label the three time scopes explicitly: selected restaurant-local reporting period, operational availability **now**, and latest ten orders **across all dates**. The sales chart shows daily gross submitted order value, not receipts or profit. Show a labeled empty plot for a successful empty series, a single point for a single day, and never turn a failed request into zero sales. Pair the doughnut with counts and text percentages. Financial KPIs, chart and breakdown are for administrators; the underlying API remains authoritative.

Customer order tracking uses a vertical, text-labelled timeline, not a percentage or animation. Keep payment separate from fulfillment and original totals separate from refunds. Stack receipt and tracking sections on mobile; use two columns from the desktop breakpoint. Announce status changes, not repeated synchronization timestamps.

Product customization uses one white, scrollable Material dialog with a persistent action area and mobile safe-area padding. Group controls use native radio/checkbox semantics, visible selection instructions, unavailable text and soft pink selection. Keep full prices beside variants and supplements beside modifiers. Never label an unpersisted selection as added.

The ordering page uses a wide banner (or a decorative utensil mark), thumbnail-first horizontal cards and wider featured photos. Keep the name in the page heading rather than repeating it inside the fallback. Use rounded menu tabs and a soft pink category selection with a solid edge marker instead of an underline. Keep details accessible even for sold-out items. Show restaurant-wide closure near the hours, not on each catalogue card. At 1280px and wider the catalogue sits between category and basket columns; on smaller screens categories scroll horizontally. Do not display invented basket values or quote an authoritative total from a catalogue price.

- White header and cards on white pages. Keep the configured restaurant logo and photographs unfiltered. Use the actual restaurant banner and catalogue imagery when available; do not fabricate products or substitute another restaurant's assets.
- Use pink for ordering actions, focus and selection. Use charcoal for header navigation, soft pink for the customer footer, and a white administrative sidebar with a soft pink active item. Keep meaningful status text, not colour alone.
- White on primary has approximately 5.3:1 contrast. Primary on soft pink is about 4.4:1: use it only for large/bold branding or non-text indicators, **not normal-sized labels**. Use pressed rose for normal selected labels. Muted text on soft pink exceeds 4.5:1. Pale borders are separators, not sufficient as the only outline of an interactive control. Use muted outlines or the primary focus ring.
- Use the public Angular Material system roles and component overrides in `src/styles.scss`, not private component selectors. Retain the shared semantic status colours.
- Use Inter body, Poppins headings and Lucide icons. Preserve the spacing scale, existing responsive breakpoints, 1440px content cap and radii: cards 12px, buttons 8px, dialogs 16px. Avoid decorative animation and gradients.
- Review `/dev/design-system` in development at 375, 768 and 1440px, including keyboard focus, active navigation, disabled actions and dialogs. Example products belong only in the preview.
