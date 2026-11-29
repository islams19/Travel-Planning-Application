using System;
using System.Linq;
namespace TravelApp
{
    public static class ProductBookingChoices
    {
        public static string Validate(Product p,string option,string time)
        {
            if(p==null)return "This item is unavailable.";
            var options=p.bookingOptions??Array.Empty<ProductBookingOption>();
            if(options.Length>0 && !options.Any(o=>o!=null&&o.name==option))return "Choose an available booking option.";
            if(options.Length==0&&!string.IsNullOrEmpty(option))return "This booking option is unavailable.";
            var times=p.startTimes??Array.Empty<string>();
            if(times.Length>0&&!times.Contains(time))return "Choose an available reservation or start time.";
            if(times.Length==0&&!string.IsNullOrEmpty(time))return "This start time is unavailable.";
            float extra=options.FirstOrDefault(o=>o!=null&&o.name==option)?.surchargePerUnit??0;
            if(float.IsNaN(extra)||float.IsInfinity(extra)||extra<0||extra>1000000)return "This booking option has an invalid price.";
            return null;
        }
        public static long UnitCents(Product p,string option) => Cents(p.price)+Cents(p.bookingOptions?.FirstOrDefault(o=>o!=null&&o.name==option)?.surchargePerUnit??0);
        static long Cents(float price)=>(long)Math.Round((decimal)price*100m,MidpointRounding.AwayFromZero);
        public static string Summary(Product p,string option,string time) =>
            (string.IsNullOrEmpty(option)?"":"\n"+(p.productType==ProductType.Hotel?"Room":p.productType==ProductType.Restaurant?"Seating":"Experience")+": "+option)+
            (string.IsNullOrEmpty(time)?"":"\nLocal start time: "+time);
    }
}
