using System;
using System.Collections.Generic;
using VibeCommerce.Module.Reviews.ViewModels;

namespace VibeCommerce.Module.Reviews.FrontStoreWeb.ViewModels
{
    public class ReviewItem
    {
        public long Id { get; set; }

        public int Rating { get; set; }

        public string Title { get; set; }

        public string Comment { get; set; }

        public string ReviewerName { get; set; }

        public DateTimeOffset CreatedOn { get; set; }

        public IList<Reply> Replies { get; set; } = new List<Reply>();
    }
}
