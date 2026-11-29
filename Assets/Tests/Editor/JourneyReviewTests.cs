using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TravelApp;
using UnityEngine;

public sealed class JourneyReviewTests
{
    sealed class MemoryStore : ISaveStore
    {
        public string json; public bool fail;
        public SaveData Load()=>json==null?new SaveData():JsonUtility.FromJson<SaveData>(json);
        public void Save(SaveData data){if(fail)throw new IOException();json=JsonUtility.ToJson(data);}
    }
    TravelCatalog catalog; Product product; MemoryStore store; AppServices app;
    string Day=>DateTime.Today.AddDays(5).ToString("yyyy-MM-dd");
    [SetUp] public void Setup()
    {
        catalog=ScriptableObject.CreateInstance<TravelCatalog>();product=ScriptableObject.CreateInstance<Product>();
        product.id="review-hotel";product.productName="Coastal Stay";product.productType=ProductType.Hotel;product.price=100;product.priceUnit=ProductPriceUnit.Night;
        product.startDate=new TravelDate{year=2020,month=1,day=1};product.endDate=new TravelDate{year=2090,month=1,day=1};catalog.products.Add(product);
        store=new MemoryStore();app=new AppServices(catalog,store);
    }
    [TearDown] public void Cleanup(){UnityEngine.Object.DestroyImmediate(product);UnityEngine.Object.DestroyImmediate(catalog);}
    void Register()=>Assert.IsTrue(app.Accounts.Register("reviewer","reviewer@example.com","test-pass").success);
    void Add()=>Assert.IsTrue(app.Cart.AddProduct(product.id,Day,DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"),2).success);
    JourneyReceipt Purchase(){Add();Assert.IsTrue(app.Cart.Checkout(app.Cart.Quote,true).success);return app.Cart.History[0];}
    [Test] public void UnpaidDeclinedAndUnknownPurchasesCannotBeReviewed()
    {
        Register();Add();var item=app.Cart.Items[0];
        Assert.IsFalse(app.Reviews.Submit("invented",item.id,5,"Great").success);
        Assert.IsFalse(app.Cart.Checkout(app.Cart.Quote,false).success);
        Assert.IsFalse(app.Reviews.Submit("invented",item.id,5,"Great").success);
        Assert.IsEmpty(app.Cart.History);Assert.IsEmpty(app.Reviews.ForReceipt("invented"));
        app.Cart.Checkout(app.Cart.Quote,true);var receipt=app.Cart.History[0];
        Assert.IsFalse(app.Reviews.Submit(receipt.id,"not-bought",5,"Great").success);
        Assert.IsFalse(app.Reviews.Submit(null,null,5,"Great").success);
    }
    [TestCase(0,"Great")][TestCase(6,"Great")][TestCase(3,"")][TestCase(3,"   ")][TestCase(3,null)]
    public void InvalidRatingOrBlankFeedbackIsRejected(int rating,string text)
    {
        var receipt=Purchase();Assert.IsFalse(app.Reviews.Submit(receipt.id,receipt.items[0].id,rating,text).success);Assert.IsEmpty(app.Reviews.ForReceipt(receipt.id));
    }
    [Test] public void ReviewLengthIsBoundedAndSurroundingWhitespaceIsTrimmed()
    {
        var r=Purchase();var id=r.items[0].id;
        Assert.IsFalse(app.Reviews.Submit(r.id,id,3,new string('x',1001)).success);
        Assert.IsTrue(app.Reviews.Submit(r.id,id,3,"  "+new string('x',1000)+"  ").success);
        Assert.AreEqual(1000,app.Reviews.Find(r.id,id).text.Length);
    }
    [Test] public void UpdatesKeepOneReviewAndCannotAlterReceiptOrLiveCatalog()
    {
        Register();var r=Purchase();string before=JsonUtility.ToJson(app.Cart.History[0]);float rating=product.rating;
        Assert.IsTrue(app.Reviews.Submit(r.id,r.items[0].id,5,"  Lovely stay.  ").success);
        var first=app.Reviews.Find(r.id,r.items[0].id);Assert.AreEqual("Lovely stay.",first.text);
        Assert.AreEqual(product.id,first.productId);Assert.AreEqual(ProductType.Hotel,first.type);
        product.productName="Changed catalog title";
        Assert.IsTrue(app.Reviews.Submit(r.id,r.items[0].id,4,"Updated feedback").success);
        var second=app.Reviews.Find(r.id,r.items[0].id);
        Assert.AreEqual(1,app.Reviews.ForReceipt(r.id).Count);Assert.AreEqual(first.id,second.id);Assert.AreEqual(first.createdUtc,second.createdUtc);
        Assert.AreEqual("Coastal Stay",second.title);Assert.AreEqual(4,second.rating);Assert.AreEqual(rating,product.rating);
        second.text="Mutation";app.Reviews.ForReceipt(r.id)[0].rating=1;
        Assert.AreEqual("Updated feedback",app.Reviews.Find(r.id,r.items[0].id).text);Assert.AreEqual(4,app.Reviews.Find(r.id,r.items[0].id).rating);
        Assert.AreEqual(before,JsonUtility.ToJson(app.Cart.History[0]));
    }
    [Test] public void ReviewsPersistWithAccountAndNeverCrossOwners()
    {
        Register();var r=Purchase();Assert.IsTrue(app.Reviews.Submit(r.id,r.items[0].id,4,"A good purchase").success);
        app=new AppServices(catalog,store);Assert.IsEmpty(app.Reviews.ForReceipt(r.id));
        Assert.IsTrue(app.Accounts.Login("reviewer","test-pass").success);Assert.AreEqual(4,app.Reviews.Find(r.id,r.items[0].id).rating);
        app.Accounts.Logout();Assert.IsNull(app.Reviews.Find(r.id,r.items[0].id));
        Assert.IsTrue(app.Accounts.Register("second","second@example.com","test-pass").success);
        Assert.IsFalse(app.Reviews.Submit(r.id,r.items[0].id,1,"Not mine").success);Assert.IsEmpty(app.Reviews.ForReceipt(r.id));
        app.Accounts.Login("reviewer","test-pass");Assert.AreEqual("A good purchase",app.Reviews.Find(r.id,r.items[0].id).text);
    }
    [Test] public void GuestFeedbackStaysInSessionAndSeparateFromAccounts()
    {
        var r=Purchase();Assert.IsTrue(app.Reviews.Submit(r.id,r.items[0].id,5,"Guest feedback").success);Assert.IsNull(store.json);
        Register();Assert.IsEmpty(app.Reviews.ForReceipt(r.id));Assert.IsFalse(app.Reviews.Submit(r.id,r.items[0].id,1,"Account overwrite").success);
        app.Accounts.Logout();Assert.AreEqual("Guest feedback",app.Reviews.Find(r.id,r.items[0].id).text);
        app=new AppServices(catalog,store);Assert.IsEmpty(app.Cart.History);Assert.IsEmpty(app.Reviews.ForReceipt(r.id));
    }
    [Test] public void SaveFailuresRollBackNewAndEditedReviewsAndAllowRetry()
    {
        Register();var r=Purchase();var id=r.items[0].id;store.fail=true;
        Assert.IsFalse(app.Reviews.Submit(r.id,id,5,"First review").success);Assert.IsNull(app.Reviews.Find(r.id,id));
        store.fail=false;Assert.IsTrue(app.Reviews.Submit(r.id,id,5,"First review").success);store.fail=true;
        Assert.IsFalse(app.Reviews.Submit(r.id,id,2,"Edited review").success);Assert.AreEqual("First review",app.Reviews.Find(r.id,id).text);
        store.fail=false;Assert.IsTrue(app.Reviews.Submit(r.id,id,2,"Edited review").success);Assert.AreEqual(1,app.Reviews.ForReceipt(r.id).Count);
    }
    [Test] public void FlightAndAllProductTypesHaveIndependentReviewsWithinOneReceipt()
    {
        Register();var r=Purchase();var data=store.Load();var paid=data.accounts[0].journeyReceipts[0];
        foreach(var type in new[]{ProductType.Flight,ProductType.Restaurant,ProductType.Experience})
        {
            var item=JsonUtility.FromJson<JourneyCartLine>(JsonUtility.ToJson(paid.items[0]));item.id=type.ToString();item.type=type;item.productId=type==ProductType.Flight?null:type.ToString();item.flightKey=type==ProductType.Flight?"JFK-CUN":null;paid.items.Add(item);
        }
        store.Save(data);app=new AppServices(catalog,store);app.Accounts.Login("reviewer","test-pass");
        foreach(var item in app.Cart.History[0].items)Assert.IsTrue(app.Reviews.Submit(r.id,item.id,5,"Feedback on "+item.type).success);
        Assert.AreEqual(4,app.Reviews.ForReceipt(r.id).Count);Assert.AreEqual("JFK-CUN",app.Reviews.Find(r.id,"Flight").flightKey);
    }
    [Test] public void JsonFileRoundTripAndLegacyAccountsKeepReviewsCompatible()
    {
        Register();var r=Purchase();app.Reviews.Submit(r.id,r.items[0].id,4,"Persistent feedback");
        string directory=Path.Combine(Path.GetTempPath(),"travel-review-"+Guid.NewGuid().ToString("N"));var file=new JsonFileStore(Path.Combine(directory,"save.json"));
        try
        {
            file.Save(store.Load());var loaded=new AppServices(catalog,file);Assert.IsNull(file.Warning);loaded.Accounts.Login("reviewer","test-pass");
            Assert.AreEqual("Persistent feedback",loaded.Reviews.Find(r.id,r.items[0].id).text);
            var legacy=store.Load();legacy.accounts[0].journeyReviews=null;store.Save(legacy);
            loaded=new AppServices(catalog,store);loaded.Accounts.Login("reviewer","test-pass");
            Assert.IsEmpty(loaded.Reviews.ForReceipt(r.id));Assert.IsTrue(loaded.Reviews.Submit(r.id,r.items[0].id,3,"New review on old purchase").success);
        }
        finally{if(Directory.Exists(directory))Directory.Delete(directory,true);}
    }
}
