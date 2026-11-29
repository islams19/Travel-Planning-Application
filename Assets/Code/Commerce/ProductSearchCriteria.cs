using System;
using System.Collections.Generic;
using System.Linq;
namespace TravelApp
{
    // Independent state per category. Offered filter values are read from Product assets.
    public sealed class ProductSearchCriteria
    {
        public ProductType Type;
        public string Text="",Category="",Feature="",Meal="",Difficulty="";
        public DateTime? Start,End;
        public int Quantity=1,MaximumMinutes,Sort;
        public float MaximumPrice,MinimumRating;
        public void ResetFilters(){Category=Feature=Meal=Difficulty="";MaximumMinutes=Sort=0;MaximumPrice=MinimumRating=0;}
        public IReadOnlyList<Product> Find(IEnumerable<Product> source)
        {
            var query=new ProductQuery{type=Type,text=Text,minRating=MinimumRating,maxPrice=MaximumPrice>0?MaximumPrice:float.MaxValue,start=Start,end=End};
            var matches=ProductSearch.Find(source,query).Where(p=>
                (Category.Length==0||p.categoryLabel==Category)&&
                (Feature.Length==0||(p.features??Array.Empty<string>()).Contains(Feature))&&
                (Meal.Length==0||p.mealType==Meal)&&(Difficulty.Length==0||p.difficulty==Difficulty)&&
                (MaximumMinutes==0||p.durationMinutes>0&&p.durationMinutes<=MaximumMinutes));
            return (Sort==1?matches.OrderByDescending(p=>p.rating).ThenBy(p=>p.price):
                Sort==2?matches.OrderBy(p=>p.productName):
                Sort==3?matches.OrderBy(p=>p.durationMinutes>0?p.durationMinutes:int.MaxValue):matches.OrderBy(p=>p.price)).ToList().AsReadOnly();
        }
    }
}
