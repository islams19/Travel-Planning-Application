using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TravelApp
{
    [Serializable]
    public sealed class JourneyReview
    {
        public string id, receiptId, itemId, productId, flightKey, title, text, createdUtc, updatedUtc;
        public ProductType type;
        public int rating;
    }

    // Purchase eligibility is checked against the current account's paid receipt snapshots.
    public sealed class JourneyReviewService
    {
        readonly AppServices app;
        readonly List<JourneyReview> guestReviews = new List<JourneyReview>();
        List<JourneyReview> Reviews => app.Accounts.Current?.journeyReviews ?? guestReviews;
        public const int MaximumLength = 1000;
        public JourneyReviewService(AppServices app) { this.app = app; }
        static JourneyReview Copy(JourneyReview review) => review == null ? null : JsonUtility.FromJson<JourneyReview>(JsonUtility.ToJson(review));

        public IReadOnlyList<JourneyReview> ForReceipt(string receiptId)
        {
            if (!app.Cart.History.Any(r => r.id == receiptId)) return Array.Empty<JourneyReview>();
            return Reviews.Where(r => r.receiptId == receiptId).Select(Copy).ToList().AsReadOnly();
        }
        public JourneyReview Find(string receiptId, string itemId) => ForReceipt(receiptId).FirstOrDefault(r => r.itemId == itemId);

        public Result Submit(string receiptId, string itemId, int rating, string text)
        {
            var receipt = app.Cart.History.FirstOrDefault(r => r.id == receiptId);
            var item = receipt?.items.FirstOrDefault(i => i.id == itemId);
            if (item == null) return Result.Fail("You can only review items from your own completed purchases.");
            string body = (text ?? "").Trim();
            if (rating < 1 || rating > 5 || body.Length == 0 || body.Length > MaximumLength)
                return Result.Fail("Choose a rating from 1 to 5 and write a review of up to 1,000 characters.");

            var existing = Reviews.FirstOrDefault(r => r.receiptId == receiptId && r.itemId == itemId);
            string now = DateTime.UtcNow.ToString("O");
            var review = new JourneyReview
            {
                id = existing?.id ?? Guid.NewGuid().ToString("N"), receiptId = receipt.id, itemId = item.id,
                productId = item.productId, flightKey = item.flightKey, title = item.title, type = item.type,
                rating = rating, text = body, createdUtc = existing?.createdUtc ?? now, updatedUtc = now
            };
            Action update = () =>
            {
                Reviews.RemoveAll(r => r.receiptId == receiptId && r.itemId == itemId);
                Reviews.Add(review);
            };
            string message = existing == null ? "Review submitted. Thank you for your feedback." : "Your review has been updated.";
            if (app.Accounts.IsLoggedIn) return app.Commit(update, message);
            update(); app.Notify(); return Result.Ok(message + " Guest reviews last for this session.");
        }
    }
}
