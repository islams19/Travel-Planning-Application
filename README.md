# Travel Planning Application

A Unity travel booking prototype with a blue desktop interface, a ScriptableObject product database, a shared cart, and simulated payment.

Open the project in Unity 6000.6.0f1 and start with `Assets/Scenes/Login.unity`. The main application is in `Assets/Scenes/DesktopLayout.unity`.

- [Search, My Cart, and world map guide](Docs/SearchAndMap.md)
- [Shared cart, payment, and object database guide](Docs/SharedCart.md)

On the flight seat screen, **Add to Cart** immediately adds that flight to **My Cart → Checkout**. Return flights can be added separately and paid together. Stays, restaurants, and activities use the same blue search layout with tailored filters, dates, sorting, and booking options. Their **Add to Cart** action also opens Checkout. Checkout uses **Confirm Purchase** to open the simulated payment step. Paid purchases and past items appear under **My Cart → My Trips**. **Receipt & reviews** opens an itemized receipt with booking details and a 1–5 rating/comment form for each purchased item. Signed-in reviews persist and can be edited later; guest reviews last for the session. Settings offers simple traveler/cabin defaults.

Flights, stays, restaurants, and activities can be combined in one cart. Stays, restaurants, and activities can also be booked on their own. All payments are simulated.
