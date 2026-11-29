# Search, My Cart, and the world map

Open `Assets/Scenes/Login.unity` and enter the blue app. Its main application scene is `Assets/Scenes/DesktopLayout.unity`.

## Navigation

- **Search** is the single place to browse **Flights**, **Stays**, **Restaurants**, and **Activities**. The non-flight tabs search the Product object database by name or destination.
- **My Cart → Checkout** holds all confirmed, unpaid items and the combined simulated payment flow.
- **My Cart → My Trips** lists paid purchases, upcoming/current bookings, past items, and itemized receipts. Open **Receipt & reviews** to inspect a purchase and submit or edit feedback for each paid item.
- **Settings** offers default flight traveler count and cabin, plus Reset defaults. Preferences save automatically on this device and apply in a new session. Cabin choices come from the cabin object database.
- **Explore World** has **Flights**, **All places**, **Stays**, **Restaurants**, and **Activities** map modes. Click a pin to see every offering in that group, then **View** to open its booking details in Search.

Every offering can be purchased independently. For example, open Search → Restaurants, choose a meal, enter its date and number of people, choose **Add to Cart**, and complete simulated payment in Checkout. No flight, flight destination, or itinerary is required. You can also combine any categories into one checkout.

Flight seat selection ends with **Add to Cart**. It immediately adds the selected flight and opens Checkout. If a return date was chosen, Checkout offers **Add return flight**; its seats are selected and added separately, so both directions can be paid for together. All segments of each selected flight require seats for every traveler. Errors stay on the seat screen with an explanation.

The flight map retains its route and camera when switching between flight and product views.

## Tailored search and booking options

All three product categories share the flight-search layout: a compact search panel, date picker, quantity, Filters, Sort, and full-width result cards.

| Category | Search and filters | Booking choices |
| --- | --- | --- |
| Stays | Destination/name, check-in/out, rooms, property type, amenity, rating, maximum base price | Room type, rooms, dates |
| Restaurants | Destination/name, visit date, guests, cuisine, meal, dining preference, rating, maximum base price | Seating, local reservation time, guests |
| Activities | Destination/name, visit date, participants, activity type, difficulty, included feature, maximum duration, rating, maximum base price | Experience package, local start time, participants |

Sort by lowest base price, highest rating, or name; activities also offer shortest duration. Clear filters keeps dates and party size; Reset search resets the selected category. Filters and criteria are retained separately for each category during the session. Search applies on the Search button or Enter.

Product assets supply all offered property types, cuisines, activity types, amenities, dining preferences, difficulties, booking options, and time slots. The sample metadata and upgrade prices are fictional demonstration values. Booking-option surcharges are **per price unit** (room-night, person, or booking). A nightly stay multiplies the base price plus room upgrade by nights and rooms. The selected option/time and resulting price are preserved in cart items and paid receipts. Changed/removed options or prices require a new confirmation before payment.

The same product/dates/option/time updates one unpaid item when confirmed again. Different options or time slots are separate items. Existing uncustomized cart items retain their old price snapshots until reconfirmed.


## Author a map listing in the object database

1. Create a Product through **Create → Travel App → Product** and save it under `Assets/Database/Products/Hotel`, `Restaurants`, or `Experiences`.
2. Set a unique stable ID, type, name, location, description, price/unit, available flag, and availability dates.
3. Under **Category Filters**, set Category Label (property type/cuisine/activity type), Features, Meal Type, Difficulty, and Duration Minutes where applicable. Under **Booking Choices**, author option names and Surcharge Per Unit, plus local Start Times in HH:mm format. The first option/time is the default. Leave unused fields empty.
4. Under **World Map**, enable **Show On Map**, set **Latitude** (−90 to 90) and **Longitude** (−180 to 180), and describe the location precision in **Map Location Note**.
5. Use **Travel App → Synchronize Catalog** if needed. Synchronization also runs on imports and builds.
6. Enter Play mode. The same Product object supplies the Search listing, map listing, price, and cart validation. No code change or separate map price list is required.

Existing demo assets use approximate city coordinates in Orlando, Key Largo, and Tokyo. These illustrate the booking flow, not exact venue addresses. The map labels these locations as approximate. New products without valid coordinates still appear in Search; the map skips them. Overlapping nearby products are grouped into a pin, and zooming can separate groups. The left panel can always show every listing in the selected category.

Product prices and locations belong to ScriptableObject assets. Carts, receipts, and purchase reviews are runtime objects saved per account, as described in [SharedCart.md](SharedCart.md). Guests can use the same flow for the current session. No real payment provider or card information is used.

## Modules and verification

- `ProductSearchPage` and `ProductSearchCriteria`: shared search layout, category filters, dates, and sorting.
- `TravelShopPage`: booking options, cart, payment, and purchase history.
- `ProductBookingChoices`: validates authored booking options and computes their unit prices.
- `ProductMapCatalog`: filters mapped Product objects without duplicating records.
- `ProductMapExplorer`: map categories, clustered pins, listing panel, and handoff to Search.
- `JourneyCartService`: booking validation, quantities, totals, persistence, and simulated checkout.

Acceptance checks cover a restaurant-only purchase; mixed flight, stay, restaurant, and activity checkout; confirmation retries and repeated confirmation; paid receipt navigation; map pin hit testing; and preservation of flight-map selections and camera. Unit checks cover authored map coordinates and product identity, plus existing cart and database behavior.

## Compatibility

Fully confirmed legacy saved flight bookings move into Checkout automatically. Incomplete plans are preserved in stored data but are not displayed as confirmed items. Account migration and confirmations roll back if saving fails.
