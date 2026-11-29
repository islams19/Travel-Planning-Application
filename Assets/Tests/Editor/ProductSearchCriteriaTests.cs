using System;
using System.Linq;
using NUnit.Framework;
using TravelApp;
using UnityEngine;

public class ProductSearchCriteriaTests
{
    Product first,second,third;
    Product Make(string name,float price,float rating,string type,string feature,int minutes=0)
    {
        var p=ScriptableObject.CreateInstance<Product>();p.id=p.productName=name;p.productType=ProductType.Experience;p.location="Tokyo";
        p.price=price;p.rating=rating;p.categoryLabel=type;p.features=new[]{feature};p.durationMinutes=minutes;p.difficulty=minutes>120?"Moderate":"Easy";
        p.startDate=new TravelDate{year=2026,month=1,day=1};p.endDate=new TravelDate{year=2035,month=12,day=31};return p;
    }
    [SetUp] public void Setup(){first=Make("Walk",30,4.5f,"Sightseeing","Guide",90);second=Make("Golf",80,5,"Golf","Equipment",240);third=Make("Tour",50,3,"Sightseeing","Guide",180);}
    [TearDown] public void Cleanup(){UnityEngine.Object.DestroyImmediate(first);UnityEngine.Object.DestroyImmediate(second);UnityEngine.Object.DestroyImmediate(third);}
    [Test] public void CategoryFeaturesDifficultyDurationPriceAndRatingCombine()
    {
        var q=new ProductSearchCriteria{Type=ProductType.Experience,Category="Sightseeing",Feature="Guide",Difficulty="Easy",MaximumMinutes=120,MaximumPrice=40,MinimumRating=4};
        CollectionAssert.AreEqual(new[]{first},q.Find(new[]{first,second,third}));
        q.MaximumPrice=20;Assert.IsEmpty(q.Find(new[]{first,second,third}));
        q.ResetFilters();q.Sort=1;Assert.AreSame(second,q.Find(new[]{first,second,third})[0]);
        q.Sort=3;Assert.AreSame(first,q.Find(new[]{first,second,third})[0]);
    }
    [Test] public void LocationDatesAvailabilityAndMealUseTheSameProductObjects()
    {
        first.productType=ProductType.Restaurant;first.mealType="Brunch";
        var q=new ProductSearchCriteria{Type=ProductType.Restaurant,Text="Tokyo",Meal="Brunch",Start=new DateTime(2027,1,1),End=new DateTime(2027,1,1)};
        Assert.AreSame(first,q.Find(new[]{first,second})[0]);q.Meal="Dinner";Assert.IsEmpty(q.Find(new[]{first,second}));
        q.Meal="Brunch";q.End=new DateTime(2040,1,1);Assert.IsEmpty(q.Find(new[]{first,second}));
        q.End=q.Start;first.available=false;Assert.IsEmpty(q.Find(new[]{first,second}));
    }
    [Test] public void AuthoredCatalogRecordsHaveUsableFiltersAndOptions()
    {
        var products=Resources.Load<TravelCatalog>("TravelCatalog").products.Where(p=>p!=null&&p.productType!=ProductType.Flight);
        foreach(var p in products)
        {
            Assert.IsFalse(string.IsNullOrEmpty(p.categoryLabel),p.productName+" category");
            Assert.Greater(p.features.Length,0,p.productName+" features");
            Assert.GreaterOrEqual(p.bookingOptions.Length,2,p.productName+" options");
            if(p.productType!=ProductType.Hotel)Assert.Greater(p.startTimes.Length,0,p.productName+" times");
        }
    }

}
