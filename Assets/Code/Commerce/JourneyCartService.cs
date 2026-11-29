using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TravelApp
{
    // A shared cart for authored products and complete, immutable flight itinerary snapshots.
    public sealed class JourneyCartService
    {
        readonly AppServices app;
        readonly List<JourneyCartLine> guestCart = new List<JourneyCartLine>();
        readonly List<JourneyReceipt> guestReceipts = new List<JourneyReceipt>();
        readonly HashSet<string> importedGuestDrafts = new HashSet<string>();
        readonly string guestId = Guid.NewGuid().ToString("N");
        List<JourneyCartLine> Cart => app.Accounts.Current?.journeyCart ?? guestCart;
        List<JourneyReceipt> Receipts => app.Accounts.Current?.journeyReceipts ?? guestReceipts;
        public JourneyCartService(AppServices app) { this.app=app; }
        static T Copy<T>(T value) => JsonUtility.FromJson<T>(JsonUtility.ToJson(value));
        public IReadOnlyList<JourneyCartLine> Items => Cart.Select(Copy).ToList().AsReadOnly();
        public IReadOnlyList<JourneyReceipt> History => Receipts.AsEnumerable().Reverse().Select(Copy).ToList().AsReadOnly();
        public long TotalCents => Cart.Sum(i=>i.TotalCents);
        public string Quote => (app.Accounts.Username ?? guestId)+":"+string.Join("|",Cart.Select(JsonUtility.ToJson));
        Result Commit(Action action,string message)
        {
            if(app.Accounts.IsLoggedIn) return app.Commit(action,message);
            action(); app.Notify(); return Result.Ok(message+" Guest cart and receipts last for this session only.");
        }
        public Result AddProduct(string id,string start,string end,int quantity,string option=null,string time=null)
        {
            var p=app.Product(id);
            string error=ValidateProduct(p,start,end,quantity);
            if(error!=null) return Result.Fail(error);
            option=option??p.bookingOptions?.FirstOrDefault()?.name??"";
            time=time??p.startTimes?.FirstOrDefault()??"";
            error=ProductBookingChoices.Validate(p,option,time);
            if(error!=null)return Result.Fail(error);
            var existing=Cart.Find(i=>i.productId==id && i.startDate==start && i.endDate==end && (string.IsNullOrEmpty(i.optionName)?p.bookingOptions?.FirstOrDefault()?.name??"":i.optionName)==option && (string.IsNullOrEmpty(i.timeSlot)?p.startTimes?.FirstOrDefault()??"":i.timeSlot)==time);
            ProductQuery.Date(start,out var date); ProductQuery.Date(end,out var until);
            var line=new JourneyCartLine {id=existing?.id??Guid.NewGuid().ToString("N"),productId=id,title=p.productName,location=p.location,
                type=p.productType,priceUnit=p.priceUnit,startDate=start,endDate=end,quantity=quantity,
                units=p.priceUnit==ProductPriceUnit.Night?(until-date).Days:1,unitCents=ProductBookingChoices.UnitCents(p,option),optionName=option,timeSlot=time,details=p.description+ProductBookingChoices.Summary(p,option,time)};
            return Commit(()=>{if(existing!=null)Cart.Remove(existing);Cart.Add(line);},existing==null?"Confirmed and added to your cart.":"Confirmed. Your unpaid cart item has been updated.");
        }
        public Result AddFlight(PaymentBooking booking,string draftId=null)
        {
            if(booking==null || booking.Username!=app.Accounts.Username || booking.EstimatedTotal<=0 || booking.PassengerCount<1 || booking.PassengerCount>6 || !ValidLeg(booking.Outbound,booking.PassengerCount) || (booking.Return!=null && !ValidLeg(booking.Return,booking.PassengerCount))) return Result.Fail("Review this account's flight before adding it.");
            string key=booking.Outbound.ItineraryId+":"+booking.DepartureDate.ToString("yyyy-MM-dd")+":"+booking.Return?.ItineraryId+":"+booking.ReturnDate?.ToString("yyyy-MM-dd")+":"+booking.Origin+":"+booking.Destination;
            var existing=Cart.Find(i=>i.flightKey==key);
            var line=new JourneyCartLine {id=existing?.id??Guid.NewGuid().ToString("N"),title=booking.Origin+" → "+booking.Destination,
                location=booking.Destination,type=ProductType.Flight,flightKey=key,sourceDraftId=draftId??existing?.sourceDraftId,
                startDate=booking.DepartureDate.ToString("yyyy-MM-dd"),endDate=(booking.ReturnDate??booking.DepartureDate).ToString("yyyy-MM-dd"),
                quantity=1,units=1,unitCents=booking.EstimatedTotal*100L,
                details=booking.PassengerCount+" traveler(s) · "+booking.CabinClass+"\n"+CompletedDemoBooking.Itinerary(booking)};
            return Commit(()=>
            {
                if(existing!=null)Cart.Remove(existing);
                Cart.Add(line);
                if(!string.IsNullOrEmpty(draftId))app.Data.draftTrips.RemoveAll(d=>d.id==draftId && d.username==app.Accounts.Username);
            },existing==null?"Flight confirmed and added to your cart.":"Flight confirmed. Your unpaid itinerary has been updated.");
        }
        // Upgrade complete legacy saves into the same unpaid cart, never a second UI bucket.
        public Result ImportConfirmedDrafts()
        {
            var drafts=app.DraftTrips.Where(d=>d.NeedsPayment && (app.Accounts.IsLoggedIn || !importedGuestDrafts.Contains(d.id))).ToList();
            if(drafts.Count==0)return Result.Ok("");
            var lines=drafts.Select(ConfirmedDraftCartMigration.Line).Where(l=>l!=null).ToList();
            if(lines.Count==0)return Result.Ok("");
            var result=Commit(()=>
            {
                foreach(var line in lines)
                {
                    if(!Cart.Any(i=>i.flightKey==line.flightKey) && !Receipts.Any(r=>r.items.Any(i=>i.sourceDraftId==line.sourceDraftId)))Cart.Add(line);
                    if(app.Accounts.IsLoggedIn)app.Data.draftTrips.RemoveAll(d=>d.id==line.sourceDraftId && d.username==app.Accounts.Username);
                }
            },"Confirmed bookings are ready in Checkout.");
            if(result.success && !app.Accounts.IsLoggedIn)foreach(var line in lines)importedGuestDrafts.Add(line.sourceDraftId);
            return result;
        }
        public Result Remove(string id)
        {
            if(!Cart.Any(i=>i.id==id)) return Result.Fail("This item is no longer in your cart.");
            return Commit(()=>Cart.RemoveAll(i=>i.id==id),"Removed from cart.");
        }
        public Result SetQuantity(string id,int quantity)
        {
            var item=Cart.Find(i=>i.id==id);
            if(item==null || item.type==ProductType.Flight) return Result.Fail("Change flight travelers from flight search.");
            var error=ValidateProduct(app.Product(item.productId),item.startDate,item.endDate,quantity);
            if(error!=null)return Result.Fail(error);
            return Commit(()=>item.quantity=quantity,"Quantity updated.");
        }
        public Result Checkout(string confirmedQuote,bool approve)
        {
            if(Cart.Count==0)return Result.Fail("Your cart is empty.");
            if(Quote!=confirmedQuote)return Result.Fail("Your cart changed. Review its total before confirming again.");
            foreach(var item in Cart.Where(i=>!string.IsNullOrEmpty(i.productId)))
            {
                var p=app.Product(item.productId); var error=ValidateProduct(p,item.startDate,item.endDate,item.quantity);
                if(error!=null)return Result.Fail(item.title+": "+error+" Remove this item to continue.");
                // Older cart lines without choices keep their original base price until reconfirmed.
                bool legacy=string.IsNullOrEmpty(item.optionName)&&string.IsNullOrEmpty(item.timeSlot);
                if(!legacy && ProductBookingChoices.Validate(p,item.optionName,item.timeSlot)!=null)
                    return Result.Fail(item.title+": This booking option is no longer available. Remove and choose it again.");
                if((legacy?Cents(p.price):ProductBookingChoices.UnitCents(p,item.optionName))!=item.unitCents || p.priceUnit!=item.priceUnit)
                    return Result.Fail(item.title+" pricing changed. Remove and re-add it to accept the new price.");
            }
            if(!approve)return Result.Fail("Simulated payment declined. Your cart is unchanged; you can retry.");
            var receipt=new JourneyReceipt {id="DEMO-"+Guid.NewGuid().ToString("N").Substring(0,10).ToUpperInvariant(),createdUtc=DateTime.UtcNow.ToString("O"),items=Cart.Select(Copy).ToList()};
            return Commit(()=>{Receipts.Add(receipt);
                var draftIds=receipt.items.Where(i=>!string.IsNullOrEmpty(i.sourceDraftId)).Select(i=>i.sourceDraftId).ToList();
                app.Data.draftTrips.RemoveAll(d=>draftIds.Contains(d.id) && d.username==app.Accounts.Username);
                Cart.Clear();},"Simulated payment approved. Nothing was charged. Receipt: "+receipt.id);
        }
        static bool ValidLeg(PaymentBooking.Leg leg,int travelers) => leg!=null && leg.Segments.Count>0 && leg.SegmentSeats.Count==leg.Segments.Count &&
            leg.SegmentSeats.All(row=>row.Count==travelers && row.All(seat=>!string.IsNullOrWhiteSpace(seat)) && row.Distinct().Count()==travelers);
        static long Cents(float price)=>(long)Math.Round((decimal)price*100m,MidpointRounding.AwayFromZero);
        static string ValidateProduct(Product p,string start,string end,int quantity)
        {
            if(p==null || !p.available)return "This item is unavailable.";
            if(quantity<1 || quantity>6)return "Choose a quantity from 1 to 6.";
            if(float.IsNaN(p.price)||float.IsInfinity(p.price)||p.price<0||p.price>1000000)return "This item has an invalid price.";
            if(!ProductQuery.Date(start,out var s)||!ProductQuery.Date(end,out var e)||!ProductSearch.Covers(p,s,e))return "Choose dates within the item's availability (YYYY-MM-DD).";
            if(s<DateTime.Today)return "Choose today or a future date.";
            if((e-s).Days>365)return "Bookings can span at most 365 days.";
            if(p.priceUnit==ProductPriceUnit.Night && e<=s)return "Hotel checkout must be after check-in.";
            return null;
        }
    }
}
