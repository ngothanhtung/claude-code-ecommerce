using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using VibeCommerce.Module.Core.Models;

namespace VibeCommerce.Module.News.Models
{
    public class NewsItem : Content
    {
        [StringLength(450)]
        public string ShortContent { get; set; }

        public string FullContent { get; set; }

        public Media ThumbnailImage { get; set; }

        public IList<NewsItemCategory> Categories { get; set; } = new List<NewsItemCategory>();

        public void AddNewsItemCategory(NewsItemCategory category)
        {
            category.NewsItem = this;
            Categories.Add(category);
        }
    }
    
}
