using NUnit.Framework;
using TravelApp;
using UnityEngine;

public class ProductMapCatalogTests
{
    TravelCatalog catalog;Product product;
    [SetUp] public void Setup(){catalog=ScriptableObject.CreateInstance<TravelCatalog>();product=ScriptableObject.CreateInstance<Product>();product.productType=ProductType.Restaurant;product.id="restaurant";product.productName="Dinner";product.location="City";product.price=25;catalog.products.Add(product);}
    [TearDown] public void Cleanup(){Object.DestroyImmediate(catalog);Object.DestroyImmediate(product);}
    [Test] public void UnmappedProductsRemainSearchable()
    {
        Assert.IsEmpty(ProductMapCatalog.Find(catalog));
        Assert.AreEqual(product,ProductSearch.Find(catalog.products,new ProductQuery{type=ProductType.Restaurant})[0]);
    }
    [Test] public void MapUsesSameAuthoredRecordAndCategory()
    {
        product.showOnMap=true;product.latitude=35;product.longitude=139;
        Assert.AreSame(product,ProductMapCatalog.Find(catalog,ProductType.Restaurant)[0]);
        Assert.IsEmpty(ProductMapCatalog.Find(catalog,ProductType.Hotel));
        product.price=42;product.productName="Updated dinner";product.longitude=140;
        var found=ProductMapCatalog.Find(catalog)[0];Assert.AreEqual(42,found.price);Assert.AreEqual("Updated dinner",found.productName);Assert.AreEqual(140,found.longitude);
    }
    [Test] public void BadCoordinatesUnavailableAndFlightProductsAreExcluded()
    {
        product.showOnMap=true;product.latitude=91;Assert.IsEmpty(ProductMapCatalog.Find(catalog));
        product.latitude=0;product.longitude=double.NaN;Assert.IsEmpty(ProductMapCatalog.Find(catalog));
        product.longitude=0;product.available=false;Assert.IsEmpty(ProductMapCatalog.Find(catalog));
        product.available=true;product.productType=ProductType.Flight;Assert.IsEmpty(ProductMapCatalog.Find(catalog));
    }
}
