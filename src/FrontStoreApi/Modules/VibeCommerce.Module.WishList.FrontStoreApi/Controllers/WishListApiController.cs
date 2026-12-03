using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VibeCommerce.Infrastructure.Data;
using VibeCommerce.Module.Catalog.Models;
using VibeCommerce.Module.Catalog.Services;
using VibeCommerce.Module.Core.Extensions;
using VibeCommerce.Module.Core.FrontStoreApi.Controllers;
using VibeCommerce.Module.Core.Services;
using VibeCommerce.Module.WishList.Models;
using WishListEntity = VibeCommerce.Module.WishList.Models.WishList;

namespace VibeCommerce.Module.WishList.FrontStoreApi.Controllers
{
    /// <summary>The signed-in shopper's wish list.</summary>
    [Authorize]
    [Route(Prefix + "/wishlist")]
    public class WishListApiController : StoreApiControllerBase
    {
        private readonly IRepository<WishListEntity> _wishListRepository;
        private readonly IRepository<WishListItem> _wishListItemRepository;
        private readonly IRepository<Product> _productRepository;
        private readonly IWorkContext _workContext;
        private readonly IMediaService _mediaService;
        private readonly IProductPricingService _productPricingService;
        private readonly IContentLocalizationService _contentLocalizationService;

        public WishListApiController(
            IRepository<WishListEntity> wishListRepository,
            IRepository<WishListItem> wishListItemRepository,
            IRepository<Product> productRepository,
            IWorkContext workContext,
            IMediaService mediaService,
            IProductPricingService productPricingService,
            IContentLocalizationService contentLocalizationService)
        {
            _wishListRepository = wishListRepository;
            _wishListItemRepository = wishListItemRepository;
            _productRepository = productRepository;
            _workContext = workContext;
            _mediaService = mediaService;
            _productPricingService = productPricingService;
            _contentLocalizationService = contentLocalizationService;
        }

        public class AddItemRequest
        {
            [Required]
            public long ProductId { get; set; }
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var user = await _workContext.GetCurrentUser();
            var items = await _wishListItemRepository.Query()
                .Include(x => x.Product).ThenInclude(p => p.ThumbnailImage)
                .Where(x => x.WishList.UserId == user.Id && x.Product.IsPublished && !x.Product.IsDeleted)
                .OrderByDescending(x => x.CreatedOn)
                .ToListAsync();
            return Ok(items.Select(x =>
            {
                var price = _productPricingService.CalculateProductPrice(x.Product);
                return new
                {
                    x.ProductId,
                    Name = _contentLocalizationService.GetLocalizedProperty(x.Product, nameof(Product.Name), x.Product.Name),
                    x.Product.Slug,
                    ThumbnailUrl = AbsoluteUrl(_mediaService.GetThumbnailUrl(x.Product.ThumbnailImage)),
                    Price = price.Price,
                    price.OldPrice,
                    PriceText = price.PriceString,
                    x.Product.IsAllowToOrder,
                    AddedOn = x.CreatedOn
                };
            }));
        }

        /// <summary>Adds a published product (no-op when it is already there).</summary>
        [HttpPost("items")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
        public async Task<IActionResult> AddItem(AddItemRequest request)
        {
            var user = await _workContext.GetCurrentUser();
            if (!await _productRepository.Query().AnyAsync(x => x.Id == request.ProductId && x.IsPublished && !x.IsDeleted))
            {
                return Failure("product-unavailable", "This product is not available.");
            }

            var wishList = await _wishListRepository.Query().Include(x => x.Items).FirstOrDefaultAsync(x => x.UserId == user.Id);
            if (wishList == null)
            {
                wishList = new WishListEntity { UserId = user.Id };
                _wishListRepository.Add(wishList);
            }

            if (wishList.Items.All(x => x.ProductId != request.ProductId))
            {
                wishList.Items.Add(new WishListItem { WishList = wishList, ProductId = request.ProductId, Quantity = 1 });
                wishList.LatestUpdatedOn = DateTimeOffset.UtcNow;
            }

            await _wishListRepository.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("items/{productId:long}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RemoveItem(long productId)
        {
            var user = await _workContext.GetCurrentUser();
            var item = await _wishListItemRepository.Query().Include(x => x.WishList).FirstOrDefaultAsync(x => x.ProductId == productId && x.WishList.UserId == user.Id);
            if (item == null)
            {
                return NotFound();
            }

            _wishListItemRepository.Remove(item);
            item.WishList.LatestUpdatedOn = DateTimeOffset.UtcNow;
            await _wishListItemRepository.SaveChangesAsync();
            return NoContent();
        }
    }
}
