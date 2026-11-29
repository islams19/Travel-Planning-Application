using System;
using System.IO;
using NUnit.Framework;
using TravelApp;
using UnityEngine;

public sealed class JourneyCartTests
{
    sealed class MemoryStore : ISaveStore
    {
        public string json; public bool fail;
        public SaveData Load()=>json==null?new SaveData():JsonUtility.FromJson<SaveData>(json);
        public void Save(SaveData data){if(fail)throw new IOException();json=JsonUtility.ToJson(data);}
    }
    TravelCatalog catalog; Product hotel,restaurant,experience; MemoryStore store;AppServices app;
    string Start=>DateTime.Today.AddDays(5).ToString("yyyy-MM-dd");
    string End=>DateTime.Today.AddDays(8).ToString("yyyy-MM-dd");
    [SetUp] public void Setup()
    {
        catalog=ScriptableObject.CreateInstance<TravelCatalog>();store=new MemoryStore();app=new AppServices(catalog,store);
        hotel=Make("hotel",ProductType.Hotel,ProductPriceUnit.Night,100);
        restaurant=Make("meal",ProductType.Restaurant,ProductPriceUnit.Person,25);
        experience=Make("golf",ProductType.Experience,ProductPriceUnit.Person,50);
    }
    Product Make(string id,ProductType type,ProductPriceUnit unit,float price)
    {
        var p=ScriptableObject.CreateInstance<Product>();p.id=id;p.productName=id;p.productType=type;p.priceUnit=unit;p.price=price;
        p.startDate=new TravelDate{year=2020,month=1,day=1};p.endDate=new TravelDate{year=2090,month=1,day=1};catalog.products.Add(p);return p;
    }
    [TearDown] public void Teardown(){UnityEngine.Object.DestroyImmediate(hotel);UnityEngine.Object.DestroyImmediate(restaurant);UnityEngine.Object.DestroyImmediate(experience);UnityEngine.Object.DestroyImmediate(catalog);}
    [Test] public void MixedCategoriesUseCorrectUnitsAndOneReceipt()
    {
        Assert.IsTrue(app.Cart.AddProduct("hotel",Start,End,2).success);
        Assert.IsTrue(app.Cart.AddProduct("meal",Start,Start,2).success);
        Assert.IsTrue(app.Cart.AddProduct("golf",Start,Start,2).success);
        Assert.AreEqual(75000,app.Cart.TotalCents);
        Assert.IsTrue(app.Cart.Checkout(app.Cart.Quote,true).success);Assert.AreEqual(0,app.Cart.Items.Count);
        Assert.AreEqual(3,app.Cart.History[0].items.Count);Assert.AreEqual(75000,app.Cart.History[0].TotalCents);
        hotel.price=999;Assert.AreEqual(75000,app.Cart.History[0].TotalCents);
        Assert.IsFalse(app.Cart.Checkout(app.Cart.Quote,true).success);Assert.AreEqual(1,app.Cart.History.Count);
    }
    [Test] public void DeclinesStaleQuotesAndUnavailableItemsDoNotChargeOrClear()
    {
        app.Cart.AddProduct("hotel",Start,End,1);var quote=app.Cart.Quote;
        Assert.IsFalse(app.Cart.Checkout(quote,false).success);Assert.AreEqual(1,app.Cart.Items.Count);
        app.Cart.SetQuantity(app.Cart.Items[0].id,2);Assert.IsFalse(app.Cart.Checkout(quote,true).success);
        hotel.available=false;Assert.IsFalse(app.Cart.Checkout(app.Cart.Quote,true).success);Assert.AreEqual(1,app.Cart.Items.Count);Assert.IsEmpty(app.Cart.History);
    }
    [Test] public void InvalidDatesAndQuantitiesAreRejectedWhileReconfirmationIsIdempotent()
    {
        Assert.IsFalse(app.Cart.AddProduct("hotel",Start,Start,1).success);
        Assert.IsFalse(app.Cart.AddProduct("golf",Start,Start,0).success);
        Assert.IsFalse(app.Cart.AddProduct("golf","invalid",Start,1).success);
        Assert.IsTrue(app.Cart.AddProduct("golf",Start,Start,1).success);
        Assert.IsTrue(app.Cart.AddProduct("golf",Start,Start,1).success);Assert.AreEqual(1,app.Cart.Items.Count);
        Assert.IsFalse(app.Cart.SetQuantity(app.Cart.Items[0].id,7).success);
        experience.price=51;Assert.IsFalse(app.Cart.Checkout(app.Cart.Quote,true).success);
    }
    [Test] public void AccountCartsAndReceiptsPersistAndAreIsolated()
    {
        Assert.IsTrue(app.Accounts.Register("shopuser","shop@example.com","test-pass").success);
        app.Cart.AddProduct("golf",Start,Start,2);
        var restored=new AppServices(catalog,store);Assert.IsTrue(restored.Accounts.Login("shopuser","test-pass").success);
        Assert.AreEqual(10000,restored.Cart.TotalCents);Assert.IsTrue(restored.Cart.Checkout(restored.Cart.Quote,true).success);
        restored=new AppServices(catalog,store);restored.Accounts.Login("shopuser","test-pass");Assert.AreEqual(1,restored.Cart.History.Count);
        restored.Accounts.Logout();Assert.IsEmpty(restored.Cart.Items);Assert.IsEmpty(restored.Cart.History);
        restored.Accounts.Register("otheruser","other@example.com","test-pass");Assert.IsEmpty(restored.Cart.History);
    }
    [Test] public void SaveFailureRollsBackWholePaymentAndCanRetry()
    {
        app.Accounts.Register("shopuser","shop@example.com","test-pass");app.Cart.AddProduct("golf",Start,Start,2);var quote=app.Cart.Quote;
        store.fail=true;Assert.IsFalse(app.Cart.Checkout(quote,true).success);Assert.AreEqual(1,app.Cart.Items.Count);Assert.IsEmpty(app.Cart.History);
        store.fail=false;Assert.IsTrue(app.Cart.Checkout(quote,true).success);Assert.AreEqual(1,app.Cart.History.Count);
    }
    [Test] public void LegacySavesAndReturnedSnapshotsCannotMutateCart()
    {
        store.json="{\"version\":1,\"accounts\":[],\"draftTrips\":[],\"reviews\":[]}";
        app=new AppServices(catalog,store);app.Cart.AddProduct("golf",Start,Start,2);
        app.Cart.Items[0].unitCents=1;Assert.AreEqual(10000,app.Cart.TotalCents);
    }
    [Test] public void ReconfirmationUpdatesQuantityAndPriceWithoutDuplicatingOrChangingPaidHistory()
    {
        app.Cart.AddProduct("meal",Start,Start,1);string id=app.Cart.Items[0].id;
        restaurant.price=30;
        Assert.IsTrue(app.Cart.AddProduct("meal",Start,Start,3).success);
        Assert.AreEqual(1,app.Cart.Items.Count);Assert.AreEqual(id,app.Cart.Items[0].id);Assert.AreEqual(9000,app.Cart.TotalCents);
        Assert.IsTrue(app.Cart.Checkout(app.Cart.Quote,true).success);
        Assert.IsTrue(app.Cart.AddProduct("meal",Start,Start,2).success);
        Assert.AreEqual(6000,app.Cart.TotalCents);Assert.AreEqual(9000,app.Cart.History[0].TotalCents);
    }
    [Test] public void FailedConfirmationKeepsPreviousItemAndCanBeRetried()
    {
        app.Accounts.Register("confirmuser","confirm@example.com","test-pass");
        app.Cart.AddProduct("meal",Start,Start,1);string quote=app.Cart.Quote;
        store.fail=true;
        Assert.IsFalse(app.Cart.AddProduct("meal",Start,Start,3).success);Assert.AreEqual(quote,app.Cart.Quote);
        Assert.IsFalse(app.Cart.AddProduct("golf",Start,Start,1).success);Assert.AreEqual(1,app.Cart.Items.Count);
        store.fail=false;Assert.IsTrue(app.Cart.AddProduct("meal",Start,Start,3).success);Assert.AreEqual(7500,app.Cart.TotalCents);
    }
    TripDraft ConfirmedDraft() => new TripDraft
    {
        id="confirmed-legacy",origin="New York, New York",destination="Tokyo, Japan",oneWay=true,
        departureTicks=DateTime.Today.AddDays(10).Ticks,passengers=1,cabin="Economy",
        outbound=new TripDraft.Leg{itineraryId="B6-100",airlineCode="B6",farePerTraveler=200,confirmed=true,seats=new[]{"1A"}}
    };
    [Test] public void OnlyConfirmedLegacyPlansMoveIntoCartOnceAndPersist()
    {
        app.Accounts.Register("legacyuser","legacy@example.com","test-pass");
        app.SaveDraft(ConfirmedDraft());app.SaveDraft(new TripDraft{id="incomplete",origin="New York"});
        Assert.IsTrue(app.Cart.ImportConfirmedDrafts().success);Assert.AreEqual(1,app.Cart.Items.Count);Assert.AreEqual(20000,app.Cart.TotalCents);
        Assert.AreEqual(1,app.DraftTrips.Count);Assert.AreEqual("incomplete",app.DraftTrips[0].id);
        var restored=new AppServices(catalog,store);restored.Accounts.Login("legacyuser","test-pass");
        restored.Cart.ImportConfirmedDrafts();Assert.AreEqual(1,restored.Cart.Items.Count);
        restored.Cart.Remove(restored.Cart.Items[0].id);restored.Cart.ImportConfirmedDrafts();Assert.IsEmpty(restored.Cart.Items);
    }
    [Test] public void FailedLegacyMigrationPreservesTheSavedBooking()
    {
        app.Accounts.Register("legacyuser","legacy@example.com","test-pass");app.SaveDraft(ConfirmedDraft());store.fail=true;
        Assert.IsFalse(app.Cart.ImportConfirmedDrafts().success);Assert.IsEmpty(app.Cart.Items);Assert.AreEqual(1,app.DraftTrips.Count);
        store.fail=false;Assert.IsTrue(app.Cart.ImportConfirmedDrafts().success);Assert.AreEqual(1,app.Cart.Items.Count);Assert.IsEmpty(app.DraftTrips);
    }
    [Test] public void GuestLegacyBookingDoesNotReappearAfterRemovalInSameSession()
    {
        app.SaveDraft(ConfirmedDraft());app.Cart.ImportConfirmedDrafts();Assert.AreEqual(1,app.Cart.Items.Count);
        app.Cart.Remove(app.Cart.Items[0].id);app.Cart.ImportConfirmedDrafts();Assert.IsEmpty(app.Cart.Items);
    }

    [Test] public void AuthoredOptionsAndTimesAffectPriceAndSurviveCheckout()
    {
        restaurant.bookingOptions=new[]{new ProductBookingOption{name="Indoor"},new ProductBookingOption{name="Chef counter",surchargePerUnit=10}};
        restaurant.startTimes=new[]{"18:00","20:00"};
        Assert.IsFalse(app.Cart.AddProduct("meal",Start,Start,2,"Missing","18:00").success);
        Assert.IsFalse(app.Cart.AddProduct("meal",Start,Start,2,"Indoor","19:00").success);
        Assert.IsTrue(app.Cart.AddProduct("meal",Start,Start,2,"Chef counter","20:00").success);
        Assert.AreEqual(7000,app.Cart.TotalCents);Assert.AreEqual("20:00",app.Cart.Items[0].timeSlot);
        Assert.IsTrue(app.Cart.AddProduct("meal",Start,Start,3,"Chef counter","20:00").success);Assert.AreEqual(1,app.Cart.Items.Count);
        Assert.IsTrue(app.Cart.Checkout(app.Cart.Quote,true).success);StringAssert.Contains("Chef counter",app.Cart.History[0].items[0].details);
        Assert.AreEqual(10500,app.Cart.History[0].TotalCents);
    }
    [Test] public void RemovedOrRepricedBookingChoicesBlockStaleCheckout()
    {
        hotel.bookingOptions=new[]{new ProductBookingOption{name="Ocean view",surchargePerUnit=20}};
        Assert.IsTrue(app.Cart.AddProduct("hotel",Start,End,2,"Ocean view").success);Assert.AreEqual(72000,app.Cart.TotalCents);
        hotel.bookingOptions[0].surchargePerUnit=30;Assert.IsFalse(app.Cart.Checkout(app.Cart.Quote,true).success);
        Assert.IsTrue(app.Cart.AddProduct("hotel",Start,End,2,"Ocean view").success);Assert.AreEqual(78000,app.Cart.TotalCents);
        hotel.bookingOptions=Array.Empty<ProductBookingOption>();Assert.IsFalse(app.Cart.Checkout(app.Cart.Quote,true).success);Assert.AreEqual(1,app.Cart.Items.Count);
    }

}
