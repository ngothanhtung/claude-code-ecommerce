using System;
using System.Collections.Generic;
using SimplCommerce.Module.Reviews.ViewModels;

namespace SimplCommerce.Module.Reviews.FrontStore.ViewModels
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
