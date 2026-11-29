# Shared travel cart and simulated payment

Use the blue frontend: open `Assets/Scenes/Login.unity`, then sign in/register or continue as a guest. DesktopLayout contains the application; no deleted scenes were restored. Stale build entries referring to deleted scenes were removed.

## Demo flow

1. Search for a flight and assign seats for every traveler on every segment. The seat-screen **Add to Cart** button immediately adds that flight and opens Checkout. For a round trip, choose **Add return flight** in Checkout, select the return flight and its seats, then choose **Add to Cart** again. Each direction is a separate cart item, with its own itinerary and seats; you can pay for both together.
2. Open **Search** and choose **Flights**, **Stays**, **Restaurants**, or **Activities**. Stays, restaurants, and activities use the same search-panel and full-width result-card layout as flights, with date pickers, party size, filters, and sorting. They can be booked independently.
3. Select a result, review the dates and quantity, choose a room, seating, or experience option (and local start time where offered), then choose **Add to Cart**. Every confirmed flight, stay, restaurant, or activity goes into the shared unpaid cart. Confirming the same product, dates, booking option, and start time updates its quantity; different room/seating/package options or time slots are separate items; confirming the same flight itinerary updates its seats/travelers. Repeated confirmation does not create duplicate unpaid items.
4. Open **My Cart → Checkout**. Review all items, inspect flight/booking details, adjust non-flight quantities, or remove items. Scroll for longer carts.
5. Choose **Confirm Purchase**, then **Pay … (simulated)**. No real card data or external payment provider is involved. The optional **Test declined payment** button leaves the cart intact.
6. Approved checkout clears the cart and opens an itemized receipt for all items. The receipt shows the paid status, purchase reference/date, each booking and its price calculation, and the total paid. Expand **Booking details** for the itinerary, seats, or full product description. Find receipts later under **My Cart → My Trips → Receipt & reviews**. This is the purchase history for all categories, including upcoming and past items.
7. On a receipt, choose **Write a review** for a purchased flight, stay, restaurant, or activity. Select a 1–5 rating, enter up to 1,000 characters, and choose **Submit review**. Use **View / edit review** to update that item’s review later. Reviews are allowed only for the current buyer’s paid items; unpaid or declined purchases cannot be reviewed.

Signed-in carts, receipts, and reviews survive restarts and are isolated by account. Guests can complete the same demo flow, but their cart, receipts, and reviews last only for the current application session. Guest carts are not automatically merged into an account.

See [SearchAndMap.md](SearchAndMap.md) for the centralized navigation and map authoring guide.

## Object database

- Products remain ScriptableObjects under `Assets/Database/Products/Hotel`, `Restaurants`, and `Experiences`. Existing assets are preserved. Nine additional demo offerings include hotels, dinner/brunch/tasting menus, snorkeling, golfing, and a walking tour.
- Every Product includes a price unit: **Booking**, **Person**, or **Night**. Existing assets default to Booking for compatibility. Night prices multiply by checkout minus check-in days and room quantity; Person prices multiply by participant count. Quantity is 1–6. Prices use USD; the demo adds no extra taxes/fees.
- Create new Product assets through **Create → Travel App → Product**, set category, name, location, description, price/unit, availability dates, and available flag. **Travel App → Synchronize Catalog** discovers the folder assets; it also runs on imports and builds. The catalog UI reads these records directly.
- Flight definitions live under `Assets/Database/Flights`, cabin definitions under `Assets/Database/Cabins`, and their ordered index is `Assets/Resources/FlightDatabase.asset`. Add a new flight/cabin reference to that index after creating its asset. Keep IDs stable; saved itinerary selections depend on them. Flight schedules remain synthetic templates applied to the searched route.
- Runtime cart items, receipts, and purchase reviews are objects stored alongside existing account data in `travel-data-v1.json`, under Unity's persistent data directory. This allows object-based authored data to remain unchanged while a built application saves transactions. Existing saves initialize the new collections automatically.

## Modules and behavior

`JourneyCartService` owns quantities, date/availability validation, cents-based totals, account ownership, quote checks, atomic checkout, and immutable-to-callers receipt snapshots. `TravelShopPage` renders the blue catalog/cart/payment screens. `JourneyReceiptView` presents paid snapshots as scrollable item cards with a fixed order summary. `ReceiptPresentation` formats dates, currency, and quantity calculations. `JourneyReviewService` validates purchase ownership, ratings, and feedback, and saves one editable review per receipt item. `PurchaseReviewPage` presents the rating/comment form and preserves its input if a save fails. Review submission does not change receipt totals, authored product records, or sample catalog ratings; reviews are local demo data, not external posts. `SidebarNavigation` transfers complete flight snapshots into the cart. `TravelShopPage` groups confirmed unpaid items under Checkout and paid purchases under My Trips. `ProductMapCatalog` and `ProductMapExplorer` use the same Product assets to display bookable map listings.

A declined payment, unavailable product, changed product price, changed cart quote, or failed disk save cannot partially clear the cart. Changed product prices require confirming the product again to accept the new price. Flight quantities and seats are selected in flight search; confirming the same itinerary again updates its unpaid cart item. Complete legacy saved flight bookings are migrated into the unpaid cart when Checkout opens. Incomplete legacy snapshots remain in the save file for compatibility; they are not confirmed bookings and are not shown as cart items. Signed-in migrations are persisted atomically. Guest migrations apply for the current session.

## Validation

New `JourneyCartTests` cover mixed totals, nightly pricing, declines, duplicate/stale checkout, unavailable items, invalid dates/quantities, persisted account isolation, receipt snapshots, and rollback on save failure. `SharedCartFlowTests` exercises an actual selected flight plus hotel, restaurant, and experience through one declined attempt and one approved payment in DesktopLayout.

`ConfirmationCartFlowTests` covers authored products, repeat confirmation, direct seat-to-cart behavior, separate outbound/return flights, save failure retries, and Settings defaults. `TailoredProductSearchTests` covers category-specific filters, shared calendars, options, start times, totals, and receipts. Unit tests also validate combined filters and stale option prices. `JourneyReviewTests` covers purchase eligibility, account isolation, guest sessions, edits, persistence, validation, and failed-save rollback. `PurchaseReviewFlowTests` exercises the new cart caption, a mixed-category receipt, reachable review controls, failed-save retry, review editing/reloading, and expanded flight details in the blue scene.

The current relevant validation run passed **97 EditMode checks and 12 PlayMode checks**.

Existing tests specifically expecting the former standalone flight card-entry screen, saved-plan UI, or deleted green frontend scenes describe the old workflow; they are not the acceptance tests for this shared checkout. The new UI flow and unaffected search/map presentation tests were run at 1920×1080.
