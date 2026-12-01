DELETE FROM [dbo].[Inventory_ProductBackInStockSubscription] 
GO

DELETE FROM [dbo].[Cms_MenuItem] 
GO

DELETE FROM [dbo].[Core_Entity] 
GO

DELETE FROM [dbo].[ShoppingCart_CartItem] 
GO

DELETE FROM [dbo].[Checkouts_CheckoutItem] 
GO

DELETE FROM [dbo].[Checkouts_Checkout] 
GO

DELETE FROM [dbo].[WishList_WishListItem] 
GO

DELETE FROM [dbo].[WishList_WishList] 
GO

DELETE FROM [dbo].[Payments_Payment] 
GO

DELETE FROM [dbo].[Shipments_ShipmentItem] 
GO

DELETE FROM [dbo].[Shipments_Shipment] 
GO

DELETE FROM [dbo].[Pricing_CartRuleUsage] 
GO

DELETE FROM [dbo].[Pricing_CartRule] 
GO

DELETE FROM [dbo].[Orders_OrderHistory] 
GO

DELETE FROM [dbo].[Orders_OrderItem] 
GO

DELETE FROM [dbo].[Orders_Order] 
GO

DELETE FROM [dbo].[Inventory_StockHistory] 
GO

DELETE FROM [dbo].[Inventory_Stock] 
GO

DELETE FROM [dbo].[ProductComparison_ComparingProduct] 
GO

DELETE FROM [dbo].[Catalog_ProductAttributeValue] 
GO

DELETE FROM [dbo].[Catalog_ProductOptionCombination] 
GO

DELETE FROM [dbo].[Catalog_ProductOptionValue] 
GO

DELETE FROM [dbo].[Catalog_ProductAttribute] 
GO

DELETE FROM [dbo].[Catalog_ProductAttributeGroup] 
GO

DELETE FROM [dbo].[Catalog_ProductMedia] 
GO

DELETE FROM [dbo].[Catalog_ProductCategory] 
GO

DELETE FROM [dbo].[Catalog_ProductLink] 
GO

DELETE FROM [dbo].[Catalog_ProductPriceHistory] 
GO

DELETE FROM [dbo].[Catalog_Product] 
GO

UPDATE [dbo].[Catalog_Category] SET [ParentId] = NULL 
GO

DELETE FROM [dbo].[Catalog_Category] 
GO

DELETE FROM [dbo].[News_NewsItem] 
GO

DELETE FROM [dbo].[Core_Media] 
GO

DELETE FROM [dbo].[Catalog_Brand] 
GO

DELETE FROM [dbo].[Catalog_ProductTemplateProductAttribute] 
GO

DELETE FROM [dbo].[Catalog_ProductTemplate] 
GO

DELETE FROM [dbo].[Cms_Page] 
GO

DELETE FROM [dbo].[Core_WidgetInstance] 
GO

DELETE FROM [dbo].[Reviews_Reply] 
GO

DELETE FROM [dbo].[Reviews_Review] 
GO

SET IDENTITY_INSERT [dbo].[Core_Media] ON 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (1, NULL, 0, N'greenstore-apples.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (2, NULL, 0, N'greenstore-avocado.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (3, NULL, 0, N'greenstore-bananas.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (4, NULL, 0, N'greenstore-bell-peppers.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (5, NULL, 0, N'greenstore-broccoli.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (6, NULL, 0, N'greenstore-button-mushrooms.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (7, NULL, 0, N'greenstore-cabbage.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (8, NULL, 0, N'greenstore-carrots.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (9, NULL, 0, N'greenstore-cucumber.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (10, NULL, 0, N'greenstore-dragon-fruit.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (11, NULL, 0, N'greenstore-garlic.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (12, NULL, 0, N'greenstore-ginger-root.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (13, NULL, 0, N'greenstore-grapes.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (14, NULL, 0, N'greenstore-kale.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (15, NULL, 0, N'greenstore-lettuce.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (16, NULL, 0, N'greenstore-limes.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (17, NULL, 0, N'greenstore-mango.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (18, NULL, 0, N'greenstore-potatoes.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (19, NULL, 0, N'greenstore-pumpkin-vegetable.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (20, NULL, 0, N'greenstore-red-chili-peppers.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (21, NULL, 0, N'greenstore-shiitake-mushrooms.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (22, NULL, 0, N'greenstore-spinach.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (23, NULL, 0, N'greenstore-strawberries.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (24, NULL, 0, N'greenstore-tomatoes.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (25, NULL, 0, N'greenstore-tropical-fruits.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (26, NULL, 0, N'greenstore-vegetable-harvest-basket.jpg', 1) 
INSERT INTO [dbo].[Core_Media] ([Id], [Caption], [FileSize], [FileName], [MediaType]) VALUES (27, NULL, 0, N'greenstore-vegetable-market-stall.jpg', 1) 
SET IDENTITY_INSERT [dbo].[Core_Media] OFF 
GO

SET IDENTITY_INSERT [dbo].[Catalog_Category] ON 
INSERT INTO [dbo].[Catalog_Category] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [Description], [DisplayOrder], [IsPublished], [IncludeInMenu], [IsDeleted], [ParentId], [ThumbnailImageId]) VALUES (1, N'Rau ăn lá', N'rau-an-la', NULL, NULL, NULL, NULL, 4, 1, 1, 0, NULL, NULL) 
INSERT INTO [dbo].[Catalog_Category] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [Description], [DisplayOrder], [IsPublished], [IncludeInMenu], [IsDeleted], [ParentId], [ThumbnailImageId]) VALUES (2, N'Rau củ', N'rau-cu', NULL, NULL, NULL, NULL, 3, 1, 1, 0, NULL, NULL) 
INSERT INTO [dbo].[Catalog_Category] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [Description], [DisplayOrder], [IsPublished], [IncludeInMenu], [IsDeleted], [ParentId], [ThumbnailImageId]) VALUES (3, N'Trái cây', N'trai-cay', NULL, NULL, NULL, NULL, 2, 1, 1, 0, NULL, NULL) 
INSERT INTO [dbo].[Catalog_Category] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [Description], [DisplayOrder], [IsPublished], [IncludeInMenu], [IsDeleted], [ParentId], [ThumbnailImageId]) VALUES (4, N'Nấm', N'nam', NULL, NULL, NULL, NULL, 1, 1, 1, 0, NULL, NULL) 
INSERT INTO [dbo].[Catalog_Category] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [Description], [DisplayOrder], [IsPublished], [IncludeInMenu], [IsDeleted], [ParentId], [ThumbnailImageId]) VALUES (5, N'Gia vị tươi', N'gia-vi-tuoi', NULL, NULL, NULL, NULL, 0, 1, 1, 0, NULL, NULL) 
INSERT INTO [dbo].[Catalog_Category] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [Description], [DisplayOrder], [IsPublished], [IncludeInMenu], [IsDeleted], [ParentId], [ThumbnailImageId]) VALUES (6, N'Trái cây Việt', N'trai-cay-viet', NULL, NULL, NULL, NULL, 1, 1, 1, 0, 3, NULL) 
INSERT INTO [dbo].[Catalog_Category] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [Description], [DisplayOrder], [IsPublished], [IncludeInMenu], [IsDeleted], [ParentId], [ThumbnailImageId]) VALUES (7, N'Trái cây nhập khẩu', N'trai-cay-nhap-khau', NULL, NULL, NULL, NULL, 0, 1, 1, 0, 3, NULL) 
SET IDENTITY_INSERT [dbo].[Catalog_Category] OFF 
GO

SET IDENTITY_INSERT [dbo].[Catalog_Brand] ON 
INSERT INTO [dbo].[Catalog_Brand] ([Id], [Name], [Slug], [Description], [IsPublished], [IsDeleted]) VALUES (1, N'Nông trại Đà Lạt', N'nong-trai-da-lat', NULL, 1, 0) 
INSERT INTO [dbo].[Catalog_Brand] ([Id], [Name], [Slug], [Description], [IsPublished], [IsDeleted]) VALUES (2, N'HTX Mộc Châu', N'htx-moc-chau', NULL, 1, 0) 
INSERT INTO [dbo].[Catalog_Brand] ([Id], [Name], [Slug], [Description], [IsPublished], [IsDeleted]) VALUES (3, N'Vườn miền Tây', N'vuon-mien-tay', NULL, 1, 0) 
INSERT INTO [dbo].[Catalog_Brand] ([Id], [Name], [Slug], [Description], [IsPublished], [IsDeleted]) VALUES (4, N'Nông sản Tây Nguyên', N'nong-san-tay-nguyen', NULL, 1, 0) 
INSERT INTO [dbo].[Catalog_Brand] ([Id], [Name], [Slug], [Description], [IsPublished], [IsDeleted]) VALUES (5, N'Hàng nhập khẩu', N'hang-nhap-khau', NULL, 1, 0) 
SET IDENTITY_INSERT [dbo].[Catalog_Brand] OFF 
GO

SET IDENTITY_INSERT [dbo].[Core_Entity] ON 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (1, N'rau-an-la', N'Rau ăn lá', 1, N'Category') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (2, N'rau-cu', N'Rau củ', 2, N'Category') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (3, N'trai-cay', N'Trái cây', 3, N'Category') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (4, N'nam', N'Nấm', 4, N'Category') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (5, N'gia-vi-tuoi', N'Gia vị tươi', 5, N'Category') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (6, N'trai-cay-viet', N'Trái cây Việt', 6, N'Category') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (7, N'trai-cay-nhap-khau', N'Trái cây nhập khẩu', 7, N'Category') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (8, N'nong-trai-da-lat', N'Nông trại Đà Lạt', 1, N'Brand') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (9, N'htx-moc-chau', N'HTX Mộc Châu', 2, N'Brand') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (10, N'vuon-mien-tay', N'Vườn miền Tây', 3, N'Brand') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (11, N'nong-san-tay-nguyen', N'Nông sản Tây Nguyên', 4, N'Brand') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (12, N'hang-nhap-khau', N'Hàng nhập khẩu', 5, N'Brand') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (13, N'cai-bo-xoi-da-lat', N'Cải bó xôi Đà Lạt (300g)', 1, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (14, N'xa-lach-romaine-thuy-canh', N'Xà lách Romaine thủy canh (300g)', 2, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (15, N'cai-kale-xoan', N'Cải kale xoăn (300g)', 3, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (16, N'bap-cai-trai-tim', N'Bắp cải trái tim (1 kg)', 4, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (17, N'bong-cai-xanh', N'Bông cải xanh (500g)', 5, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (18, N'ca-rot-da-lat', N'Cà rốt Đà Lạt (1 kg)', 6, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (19, N'ca-chua-beef', N'Cà chua beef (1 kg)', 7, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (20, N'khoai-tay-da-lat', N'Khoai tây Đà Lạt (1 kg)', 8, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (21, N'ot-chuong-do', N'Ớt chuông đỏ (500g)', 9, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (22, N'dua-leo-baby', N'Dưa leo baby (500g)', 10, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (23, N'bi-do-ho-lo', N'Bí đỏ hồ lô (1 kg)', 11, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (24, N'dau-tay-da-lat', N'Dâu tây Đà Lạt (250g)', 12, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (25, N'xoai-cat-hoa-loc', N'Xoài cát Hòa Lộc (1 kg)', 13, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (26, N'thanh-long-ruot-do', N'Thanh long ruột đỏ (1 kg)', 14, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (27, N'bo-sap-dak-lak', N'Bơ sáp Đắk Lắk (1 kg)', 15, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (28, N'chuoi-gia-nam-my', N'Chuối già Nam Mỹ (1 nải)', 16, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (29, N'tao-envy-new-zealand', N'Táo Envy New Zealand (1 kg)', 17, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (30, N'nho-den-khong-hat-uc', N'Nho đen không hạt Úc (500g)', 18, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (31, N'nam-dong-co-tuoi', N'Nấm đông cô tươi (200g)', 19, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (32, N'nam-mo-trang', N'Nấm mỡ trắng (200g)', 20, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (33, N'toi-ly-son', N'Tỏi Lý Sơn (250g)', 21, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (34, N'gung-se', N'Gừng sẻ (200g)', 22, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (35, N'ot-hiem', N'Ớt hiểm (100g)', 23, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (36, N'chanh-khong-hat', N'Chanh không hạt (500g)', 24, N'Product') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (37, N'help-center', N'Trung tâm hỗ trợ', 1, N'Page') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (38, N'about-us', N'Về Green Store', 2, N'Page') 
INSERT INTO [dbo].[Core_Entity] ([Id], [Slug], [Name], [EntityId], [EntityTypeId]) VALUES (39, N'terms-of-use', N'Điều khoản sử dụng', 3, N'Page') 
SET IDENTITY_INSERT [dbo].[Core_Entity] OFF 
GO

SET IDENTITY_INSERT [dbo].[Catalog_Product] ON 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (1, 1, N'Cải bó xôi Đà Lạt (300g)', N'cai-bo-xoi-da-lat', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Lá dày, xanh đậm, cắt buổi sáng và giao trong ngày.</p>', N'<p>Cải bó xôi trồng nhà kính ở Đà Lạt, hợp xào tỏi, nấu canh hoặc xay sinh tố. Rửa nhẹ dưới vòi nước, để ráo trước khi cất tủ lạnh.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 2 đến 4 ngày</td></tr></tbody></table>', CAST(25000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 1, 0, 1, 200, N'GS-001', NULL, N'CẢI BÓ XÔI ĐÀ LẠT (300G)', 1, NULL, 22, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (2, 1, N'Xà lách Romaine thủy canh (300g)', N'xa-lach-romaine-thuy-canh', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Giòn, ngọt nhẹ, trồng thủy canh không đất.</p>', N'<p>Xà lách Romaine thủy canh sạch đất cát, chỉ cần tráng qua nước là dùng được cho salad, cuốn hoặc kẹp bánh mì.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 3 đến 5 ngày</td></tr></tbody></table>', CAST(22000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-002', NULL, N'XÀ LÁCH ROMAINE THỦY CANH (300G)', 2, NULL, 15, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (3, 1, N'Cải kale xoăn (300g)', N'cai-kale-xoan', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Lá xoăn giàu chất xơ, hợp salad và sinh tố xanh.</p>', N'<p>Cải kale xoăn trồng hữu cơ. Bỏ cọng cứng, xé nhỏ lá rồi bóp nhẹ với chút dầu ô liu để lá mềm hơn khi làm salad.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 4 đến 6 ngày</td></tr></tbody></table>', CAST(39000.00 AS Decimal(18, 2)), CAST(45000.00 AS Decimal(18, 2)), NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-003', NULL, N'CẢI KALE XOĂN (300G)', 3, NULL, 14, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (4, 1, N'Bắp cải trái tim (1 kg)', N'bap-cai-trai-tim', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Bắp chắc, lá mỏng, vị ngọt tự nhiên.</p>', N'<p>Bắp cải trái tim Đà Lạt, phù hợp luộc, xào, muối dưa hoặc nấu canh thịt bằm.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 1 đến 2 tuần</td></tr></tbody></table>', CAST(28000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-004', NULL, N'BẮP CẢI TRÁI TIM (1 KG)', 4, NULL, 7, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (5, 1, N'Bông cải xanh (500g)', N'bong-cai-xanh', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Hoa nhỏ, xanh đều, không bị úa vàng.</p>', N'<p>Bông cải xanh thu hoạch khi hoa còn búp chặt. Ngâm nước muối loãng 10 phút trước khi chế biến để làm sạch.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 3 đến 5 ngày</td></tr></tbody></table>', CAST(45000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 1, 0, 1, 200, N'GS-005', NULL, N'BÔNG CẢI XANH (500G)', 5, NULL, 5, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (6, 1, N'Cà rốt Đà Lạt (1 kg)', N'ca-rot-da-lat', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Củ thẳng, màu cam đậm, ăn sống vẫn ngọt.</p>', N'<p>Cà rốt Đà Lạt nhổ kèm lá để giữ độ tươi. Hợp ép nước, nấu súp, kho thịt hoặc làm đồ chua.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 2 đến 3 tuần</td></tr></tbody></table>', CAST(32000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 1, 0, 1, 200, N'GS-006', NULL, N'CÀ RỐT ĐÀ LẠT (1 KG)', 6, NULL, 8, 1, 4.0, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (7, 1, N'Cà chua beef (1 kg)', N'ca-chua-beef', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Quả to, thịt dày, ít hạt.</p>', N'<p>Cà chua beef chín cây, phù hợp làm salad, sốt cà hoặc nướng. Không nên cất tủ lạnh khi quả chưa chín hẳn.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Nhiệt độ phòng 3 đến 5 ngày</td></tr></tbody></table>', CAST(38000.00 AS Decimal(18, 2)), CAST(45000.00 AS Decimal(18, 2)), NULL, NULL, NULL, 0, 1, 1, 0, 1, 200, N'GS-007', NULL, N'CÀ CHUA BEEF (1 KG)', 7, NULL, 24, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (8, 1, N'Khoai tây Đà Lạt (1 kg)', N'khoai-tay-da-lat', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Củ đều, ruột vàng, bở khi nấu.</p>', N'<p>Khoai tây Đà Lạt dùng chiên, nghiền, hầm hoặc nấu súp. Bảo quản nơi tối để khoai không mọc mầm.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Nơi khô thoáng 2 đến 3 tuần</td></tr></tbody></table>', CAST(30000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-008', NULL, N'KHOAI TÂY ĐÀ LẠT (1 KG)', 8, NULL, 18, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (9, 1, N'Ớt chuông đỏ (500g)', N'ot-chuong-do', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Quả bóng, vỏ dày, vị ngọt, không cay.</p>', N'<p>Ớt chuông đỏ trồng nhà kính, ăn sống, xào hoặc nướng đều ngon.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 1 tuần</td></tr></tbody></table>', CAST(55000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-009', NULL, N'ỚT CHUÔNG ĐỎ (500G)', 9, NULL, 4, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (10, 1, N'Dưa leo baby (500g)', N'dua-leo-baby', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Quả nhỏ, giòn, vỏ mỏng, ít hạt.</p>', N'<p>Dưa leo baby Mộc Châu ăn kèm cơm, làm salad hoặc muối chua nhanh.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Mộc Châu, Sơn La</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 4 đến 6 ngày</td></tr></tbody></table>', CAST(20000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-010', NULL, N'DƯA LEO BABY (500G)', 10, NULL, 9, 0, NULL, 2, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (11, 1, N'Bí đỏ hồ lô (1 kg)', N'bi-do-ho-lo', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Ruột vàng đậm, bở và ngọt.</p>', N'<p>Bí đỏ hồ lô hợp nấu canh, nấu súp kem hoặc hấp cho bé ăn dặm.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Mộc Châu, Sơn La</td></tr><tr><td>Bảo quản</td><td>Nơi khô thoáng 1 tháng</td></tr></tbody></table>', CAST(26000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-011', NULL, N'BÍ ĐỎ HỒ LÔ (1 KG)', 11, NULL, 19, 0, NULL, 2, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (12, 1, N'Dâu tây Đà Lạt (250g)', N'dau-tay-da-lat', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Quả đỏ đều, thơm, chua ngọt.</p>', N'<p>Dâu tây Đà Lạt hái vào sáng sớm và đóng hộp ngay tại vườn. Chỉ rửa ngay trước khi ăn để quả không bị úng.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 2 đến 3 ngày</td></tr></tbody></table>', CAST(89000.00 AS Decimal(18, 2)), CAST(105000.00 AS Decimal(18, 2)), NULL, NULL, NULL, 0, 1, 1, 0, 1, 200, N'GS-012', NULL, N'DÂU TÂY ĐÀ LẠT (250G)', 12, NULL, 23, 1, 5.0, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (13, 1, N'Xoài cát Hòa Lộc (1 kg)', N'xoai-cat-hoa-loc', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Thịt vàng, mịn, ngọt thơm đặc trưng.</p>', N'<p>Xoài cát Hòa Lộc giao lúc vừa chín tới. Để thêm 1 đến 2 ngày ở nhiệt độ phòng nếu bạn thích vị ngọt đậm hơn.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Cái Bè, Tiền Giang</td></tr><tr><td>Bảo quản</td><td>Nhiệt độ phòng đến khi chín, sau đó ngăn mát</td></tr></tbody></table>', CAST(85000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 1, 0, 1, 200, N'GS-013', NULL, N'XOÀI CÁT HÒA LỘC (1 KG)', 13, NULL, 17, 1, 5.0, 3, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (14, 1, N'Thanh long ruột đỏ (1 kg)', N'thanh-long-ruot-do', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Ruột đỏ tím, ngọt mát, nhiều nước.</p>', N'<p>Thanh long ruột đỏ ăn trực tiếp, làm sinh tố hoặc trộn sữa chua.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Hàm Thuận Bắc, Bình Thuận</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 1 tuần</td></tr></tbody></table>', CAST(45000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-014', NULL, N'THANH LONG RUỘT ĐỎ (1 KG)', 14, NULL, 10, 0, NULL, 3, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (15, 1, N'Bơ sáp Đắk Lắk (1 kg)', N'bo-sap-dak-lak', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Cơm vàng, dẻo, béo ngậy.</p>', N'<p>Bơ sáp giao khi còn hơi cứng. Bơ chín khi bóp nhẹ thấy mềm đều, thường sau 2 đến 3 ngày.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Krông Pắc, Đắk Lắk</td></tr><tr><td>Bảo quản</td><td>Nhiệt độ phòng đến khi chín, sau đó ngăn mát</td></tr></tbody></table>', CAST(65000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-015', NULL, N'BƠ SÁP ĐẮK LẮK (1 KG)', 15, NULL, 2, 0, NULL, 4, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (16, 1, N'Chuối già Nam Mỹ (1 nải)', N'chuoi-gia-nam-my', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Nải đều, vỏ vàng sáng, ngọt dịu.</p>', N'<p>Chuối già Nam Mỹ trồng tại Long An, hợp ăn sáng, làm bánh hoặc sinh tố.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Long An</td></tr><tr><td>Bảo quản</td><td>Nhiệt độ phòng 3 đến 5 ngày</td></tr></tbody></table>', CAST(35000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-016', NULL, N'CHUỐI GIÀ NAM MỸ (1 NẢI)', 16, NULL, 3, 0, NULL, 3, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (17, 1, N'Táo Envy New Zealand (1 kg)', N'tao-envy-new-zealand', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Giòn, ngọt đậm, ít chua.</p>', N'<p>Táo Envy nhập khẩu từ New Zealand, giòn và thơm, để lâu không bị thâm.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>New Zealand</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 2 đến 3 tuần</td></tr></tbody></table>', CAST(159000.00 AS Decimal(18, 2)), CAST(189000.00 AS Decimal(18, 2)), NULL, NULL, NULL, 0, 1, 1, 0, 1, 200, N'GS-017', NULL, N'TÁO ENVY NEW ZEALAND (1 KG)', 17, NULL, 1, 0, NULL, 5, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (18, 1, N'Nho đen không hạt Úc (500g)', N'nho-den-khong-hat-uc', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Quả chắc, không hạt, ngọt sắc.</p>', N'<p>Nho đen không hạt nhập khẩu từ Úc. Giữ nguyên chùm trong túi khi cất tủ lạnh để nho không bị rụng.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Úc</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 5 đến 7 ngày</td></tr></tbody></table>', CAST(125000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-018', NULL, N'NHO ĐEN KHÔNG HẠT ÚC (500G)', 18, NULL, 13, 0, NULL, 5, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (19, 1, N'Nấm đông cô tươi (200g)', N'nam-dong-co-tuoi', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Mũ nấm dày, thơm, giòn dai.</p>', N'<p>Nấm đông cô tươi hợp xào, nấu lẩu hoặc kho chay. Lau sạch bằng khăn ẩm thay vì ngâm nước lâu.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 4 đến 6 ngày</td></tr></tbody></table>', CAST(42000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-019', NULL, N'NẤM ĐÔNG CÔ TƯƠI (200G)', 19, NULL, 21, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (20, 1, N'Nấm mỡ trắng (200g)', N'nam-mo-trang', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Mũ trắng, chắc, vị ngọt nhẹ.</p>', N'<p>Nấm mỡ trắng dùng nấu súp kem, xào bơ tỏi hoặc nướng.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Đà Lạt, Lâm Đồng</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 3 đến 5 ngày</td></tr></tbody></table>', CAST(35000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-020', NULL, N'NẤM MỠ TRẮNG (200G)', 20, NULL, 6, 0, NULL, 1, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (21, 1, N'Tỏi Lý Sơn (250g)', N'toi-ly-son', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Tép nhỏ, thơm nồng, cay nhẹ.</p>', N'<p>Tỏi Lý Sơn trồng trên cát biển đảo, mùi thơm đặc trưng khi phi vàng.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Lý Sơn, Quảng Ngãi</td></tr><tr><td>Bảo quản</td><td>Nơi khô thoáng 1 đến 2 tháng</td></tr></tbody></table>', CAST(48000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-021', NULL, N'TỎI LÝ SƠN (250G)', 21, NULL, 11, 0, NULL, NULL, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (22, 1, N'Gừng sẻ (200g)', N'gung-se', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Củ nhỏ, cay ấm, nhiều xơ thơm.</p>', N'<p>Gừng sẻ dùng pha trà, kho cá hoặc làm nước chấm.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Gia Lai</td></tr><tr><td>Bảo quản</td><td>Nơi khô thoáng 2 tuần</td></tr></tbody></table>', CAST(18000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-022', NULL, N'GỪNG SẺ (200G)', 22, NULL, 12, 0, NULL, 4, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (23, 1, N'Ớt hiểm (100g)', N'ot-hiem', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Quả nhỏ, rất cay, màu đỏ tươi.</p>', N'<p>Ớt hiểm miền Tây, hợp làm nước mắm chấm, muối ớt hoặc ngâm giấm.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Tiền Giang</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 1 tuần</td></tr></tbody></table>', CAST(15000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-023', NULL, N'ỚT HIỂM (100G)', 23, NULL, 20, 0, NULL, 3, 1) 
INSERT INTO [dbo].[Catalog_Product] ([Id], [StockTrackingIsEnabled], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [ShortDescription], [Description], [Specification], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd], [HasOptions], [IsVisibleIndividually], [IsFeatured], [IsCallForPricing], [IsAllowToOrder], [StockQuantity], [Sku], [Gtin], [NormalizedName], [DisplayOrder], [VendorId], [ThumbnailImageId], [ReviewsCount], [RatingAverage], [BrandId], [TaxClassId]) VALUES (24, 1, N'Chanh không hạt (500g)', N'chanh-khong-hat', NULL, NULL, NULL, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<p>Vỏ mỏng, mọng nước, không hạt.</p>', N'<p>Chanh không hạt Long An, vắt nước nhiều, thơm, không đắng vỏ.</p>', N'<table><tbody><tr><td>Xuất xứ</td><td>Long An</td></tr><tr><td>Bảo quản</td><td>Ngăn mát 1 đến 2 tuần</td></tr></tbody></table>', CAST(22000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL, 0, 1, 0, 0, 1, 200, N'GS-024', NULL, N'CHANH KHÔNG HẠT (500G)', 24, NULL, 16, 0, NULL, 3, 1) 
SET IDENTITY_INSERT [dbo].[Catalog_Product] OFF 
GO

SET IDENTITY_INSERT [dbo].[Catalog_ProductCategory] ON 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (1, 1, 0, 1, 1) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (2, 0, 0, 1, 2) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (3, 0, 0, 1, 3) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (4, 0, 0, 1, 4) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (5, 1, 0, 1, 5) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (6, 1, 0, 2, 6) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (7, 1, 0, 2, 7) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (8, 0, 0, 2, 8) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (9, 0, 0, 2, 9) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (10, 0, 0, 2, 10) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (11, 0, 0, 2, 11) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (12, 1, 0, 3, 12) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (13, 1, 0, 6, 12) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (14, 1, 0, 3, 13) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (15, 1, 0, 6, 13) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (16, 0, 0, 3, 14) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (17, 0, 0, 6, 14) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (18, 0, 0, 3, 15) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (19, 0, 0, 6, 15) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (20, 0, 0, 3, 16) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (21, 0, 0, 6, 16) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (22, 1, 0, 3, 17) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (23, 1, 0, 7, 17) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (24, 0, 0, 3, 18) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (25, 0, 0, 7, 18) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (26, 0, 0, 4, 19) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (27, 0, 0, 4, 20) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (28, 0, 0, 5, 21) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (29, 0, 0, 5, 22) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (30, 0, 0, 5, 23) 
INSERT INTO [dbo].[Catalog_ProductCategory] ([Id], [IsFeaturedProduct], [DisplayOrder], [CategoryId], [ProductId]) VALUES (31, 0, 0, 5, 24) 
SET IDENTITY_INSERT [dbo].[Catalog_ProductCategory] OFF 
GO

SET IDENTITY_INSERT [dbo].[Catalog_ProductMedia] ON 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (1, 1, 22, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (2, 2, 15, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (3, 3, 14, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (4, 4, 7, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (5, 5, 5, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (6, 6, 8, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (7, 7, 24, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (8, 8, 18, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (9, 9, 4, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (10, 10, 9, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (11, 11, 19, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (12, 12, 23, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (13, 13, 17, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (14, 14, 10, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (15, 15, 2, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (16, 16, 3, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (17, 17, 1, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (18, 18, 13, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (19, 19, 21, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (20, 20, 6, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (21, 21, 11, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (22, 22, 12, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (23, 23, 20, 0) 
INSERT INTO [dbo].[Catalog_ProductMedia] ([Id], [ProductId], [MediaId], [DisplayOrder]) VALUES (24, 24, 16, 0) 
SET IDENTITY_INSERT [dbo].[Catalog_ProductMedia] OFF 
GO

SET IDENTITY_INSERT [dbo].[Catalog_ProductLink] ON 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (1, 1, 2, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (2, 2, 3, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (3, 3, 4, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (4, 4, 5, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (5, 5, 1, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (6, 6, 7, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (7, 7, 8, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (8, 8, 9, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (9, 9, 10, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (10, 10, 11, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (11, 11, 6, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (12, 12, 13, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (13, 13, 14, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (14, 14, 15, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (15, 15, 16, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (16, 16, 17, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (17, 17, 18, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (18, 18, 12, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (19, 19, 20, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (20, 20, 19, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (21, 21, 22, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (22, 22, 23, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (23, 23, 24, 2) 
INSERT INTO [dbo].[Catalog_ProductLink] ([Id], [ProductId], [LinkedProductId], [LinkType]) VALUES (24, 24, 21, 2) 
SET IDENTITY_INSERT [dbo].[Catalog_ProductLink] OFF 
GO

SET IDENTITY_INSERT [dbo].[Catalog_ProductPriceHistory] ON 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (1, 1, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(25000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (2, 2, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(22000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (3, 3, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(39000.00 AS Decimal(18, 2)), CAST(45000.00 AS Decimal(18, 2)), NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (4, 4, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(28000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (5, 5, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(45000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (6, 6, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(32000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (7, 7, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(38000.00 AS Decimal(18, 2)), CAST(45000.00 AS Decimal(18, 2)), NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (8, 8, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(30000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (9, 9, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(55000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (10, 10, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(20000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (11, 11, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(26000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (12, 12, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(89000.00 AS Decimal(18, 2)), CAST(105000.00 AS Decimal(18, 2)), NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (13, 13, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(85000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (14, 14, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(45000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (15, 15, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(65000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (16, 16, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(35000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (17, 17, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(159000.00 AS Decimal(18, 2)), CAST(189000.00 AS Decimal(18, 2)), NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (18, 18, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(125000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (19, 19, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(42000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (20, 20, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(35000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (21, 21, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(48000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (22, 22, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(18000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (23, 23, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(15000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
INSERT INTO [dbo].[Catalog_ProductPriceHistory] ([Id], [ProductId], [CreatedById], [CreatedOn], [Price], [OldPrice], [SpecialPrice], [SpecialPriceStart], [SpecialPriceEnd]) VALUES (24, 24, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(22000.00 AS Decimal(18, 2)), NULL, NULL, NULL, NULL) 
SET IDENTITY_INSERT [dbo].[Catalog_ProductPriceHistory] OFF 
GO

SET IDENTITY_INSERT [dbo].[Inventory_Stock] ON 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (1, 1, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (2, 2, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (3, 3, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (4, 4, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (5, 5, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (6, 6, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (7, 7, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (8, 8, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (9, 9, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (10, 10, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (11, 11, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (12, 12, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (13, 13, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (14, 14, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (15, 15, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (16, 16, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (17, 17, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (18, 18, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (19, 19, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (20, 20, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (21, 21, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (22, 22, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (23, 23, 1, 200, 0) 
INSERT INTO [dbo].[Inventory_Stock] ([Id], [ProductId], [WarehouseId], [Quantity], [ReservedQuantity]) VALUES (24, 24, 1, 200, 0) 
SET IDENTITY_INSERT [dbo].[Inventory_Stock] OFF 
GO

SET IDENTITY_INSERT [dbo].[Inventory_StockHistory] ON 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (1, 1, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (2, 2, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (3, 3, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (4, 4, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (5, 5, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (6, 6, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (7, 7, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (8, 8, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (9, 9, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (10, 10, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (11, 11, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (12, 12, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (13, 13, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (14, 14, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (15, 15, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (16, 16, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (17, 17, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (18, 18, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (19, 19, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (20, 20, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (21, 21, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (22, 22, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (23, 23, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
INSERT INTO [dbo].[Inventory_StockHistory] ([Id], [ProductId], [WarehouseId], [CreatedOn], [CreatedById], [AdjustedQuantity], [Note]) VALUES (24, 24, 1, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, 200, N'Nhập kho dữ liệu mẫu') 
SET IDENTITY_INSERT [dbo].[Inventory_StockHistory] OFF 
GO

SET IDENTITY_INSERT [dbo].[Cms_Page] ON 
INSERT INTO [dbo].[Cms_Page] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [Body]) VALUES (1, N'Trung tâm hỗ trợ', N'help-center', NULL, NULL, NULL, 1, NULL, 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<h1>Trung tâm hỗ trợ</h1><p>Đặt hàng trước 10 giờ sáng để nhận trong ngày. Nếu rau củ bị dập úng khi nhận, hãy chụp ảnh và gửi cho chúng tôi để được đổi ngay.</p><p>Cập nhật nội dung trang này trong phần quản trị.</p>') 
INSERT INTO [dbo].[Cms_Page] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [Body]) VALUES (2, N'Về Green Store', N'about-us', NULL, NULL, NULL, 1, NULL, 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<h1>Về Green Store</h1><p>Green Store nhận rau củ quả mỗi sáng từ nhà vườn Đà Lạt, Mộc Châu, Tây Nguyên và miền Tây, rồi giao tới bếp của bạn ngay trong ngày.</p>') 
INSERT INTO [dbo].[Cms_Page] ([Id], [Name], [Slug], [MetaTitle], [MetaKeywords], [MetaDescription], [IsPublished], [PublishedOn], [IsDeleted], [CreatedById], [CreatedOn], [LatestUpdatedOn], [LatestUpdatedById], [Body]) VALUES (3, N'Điều khoản sử dụng', N'terms-of-use', NULL, NULL, NULL, 1, NULL, 0, 10, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), 10, N'<h1>Điều khoản sử dụng</h1><p>Nội dung mẫu. Cập nhật điều khoản của cửa hàng bạn trong phần quản trị.</p>') 
SET IDENTITY_INSERT [dbo].[Cms_Page] OFF 
GO

SET IDENTITY_INSERT [dbo].[Cms_MenuItem] ON 
INSERT INTO [dbo].[Cms_MenuItem] ([Id], [ParentId], [MenuId], [EntityId], [CustomLink], [Name], [DisplayOrder]) VALUES (1, NULL, 2, 1, NULL, N'Rau ăn lá', 0) 
INSERT INTO [dbo].[Cms_MenuItem] ([Id], [ParentId], [MenuId], [EntityId], [CustomLink], [Name], [DisplayOrder]) VALUES (2, NULL, 2, 2, NULL, N'Rau củ', 1) 
INSERT INTO [dbo].[Cms_MenuItem] ([Id], [ParentId], [MenuId], [EntityId], [CustomLink], [Name], [DisplayOrder]) VALUES (3, NULL, 2, 3, NULL, N'Trái cây', 2) 
INSERT INTO [dbo].[Cms_MenuItem] ([Id], [ParentId], [MenuId], [EntityId], [CustomLink], [Name], [DisplayOrder]) VALUES (4, NULL, 2, 4, NULL, N'Nấm', 3) 
INSERT INTO [dbo].[Cms_MenuItem] ([Id], [ParentId], [MenuId], [EntityId], [CustomLink], [Name], [DisplayOrder]) VALUES (5, NULL, 2, 5, NULL, N'Gia vị tươi', 4) 
INSERT INTO [dbo].[Cms_MenuItem] ([Id], [ParentId], [MenuId], [EntityId], [CustomLink], [Name], [DisplayOrder]) VALUES (6, NULL, 1, 37, NULL, N'Trung tâm hỗ trợ', 0) 
INSERT INTO [dbo].[Cms_MenuItem] ([Id], [ParentId], [MenuId], [EntityId], [CustomLink], [Name], [DisplayOrder]) VALUES (7, NULL, 1, 38, NULL, N'Về Green Store', 1) 
INSERT INTO [dbo].[Cms_MenuItem] ([Id], [ParentId], [MenuId], [EntityId], [CustomLink], [Name], [DisplayOrder]) VALUES (8, NULL, 1, 39, NULL, N'Điều khoản sử dụng', 2) 
SET IDENTITY_INSERT [dbo].[Cms_MenuItem] OFF 
GO

SET IDENTITY_INSERT [dbo].[Core_WidgetInstance] ON 
INSERT INTO [dbo].[Core_WidgetInstance] ([Id], [Name], [CreatedOn], [LatestUpdatedOn], [PublishStart], [PublishEnd], [WidgetId], [WidgetZoneId], [DisplayOrder], [Data], [HtmlData]) VALUES (1, N'Ưu đãi trang chủ', CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), NULL, N'CarouselWidget', 1, 0, N'[{{"Image":"greenstore-vegetable-market-stall.jpg","ImageUrl":null,"Caption":"Rau củ hái sáng nay","SubCaption":"Từ nhà vườn tới bếp trong ngày","LinkText":"Mua rau ăn lá","TargetUrl":"/rau-an-la"}},{{"Image":"greenstore-tropical-fruits.jpg","ImageUrl":null,"Caption":"Trái cây theo mùa","SubCaption":"Xoài, thanh long, dâu tây đang ngon","LinkText":"Xem trái cây","TargetUrl":"/trai-cay"}},{{"Image":"greenstore-vegetable-harvest-basket.jpg","ImageUrl":null,"Caption":"Rau củ cho cả tuần","SubCaption":"Cà rốt, bí đỏ, khoai tây Đà Lạt","LinkText":"Xem rau củ","TargetUrl":"/rau-cu"}}]', NULL) 
INSERT INTO [dbo].[Core_WidgetInstance] ([Id], [Name], [CreatedOn], [LatestUpdatedOn], [PublishStart], [PublishEnd], [WidgetId], [WidgetZoneId], [DisplayOrder], [Data], [HtmlData]) VALUES (2, N'Mới về hôm nay', CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), NULL, N'ProductWidget', 2, 0, N'{{"NumberOfProducts":8,"CategoryId":null,"OrderBy":"Newest","FeaturedOnly":false}}', NULL) 
INSERT INTO [dbo].[Core_WidgetInstance] ([Id], [Name], [CreatedOn], [LatestUpdatedOn], [PublishStart], [PublishEnd], [WidgetId], [WidgetZoneId], [DisplayOrder], [Data], [HtmlData]) VALUES (3, N'Đang giảm giá', CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), NULL, N'ProductWidget', 2, 1, N'{{"NumberOfProducts":4,"CategoryId":null,"OrderBy":"Discount","FeaturedOnly":false}}', NULL) 
INSERT INTO [dbo].[Core_WidgetInstance] ([Id], [Name], [CreatedOn], [LatestUpdatedOn], [PublishStart], [PublishEnd], [WidgetId], [WidgetZoneId], [DisplayOrder], [Data], [HtmlData]) VALUES (4, N'Rau ăn lá', CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), NULL, N'ProductWidget', 2, 2, N'{{"NumberOfProducts":4,"CategoryId":1,"OrderBy":"Newest","FeaturedOnly":false}}', NULL) 
INSERT INTO [dbo].[Core_WidgetInstance] ([Id], [Name], [CreatedOn], [LatestUpdatedOn], [PublishStart], [PublishEnd], [WidgetId], [WidgetZoneId], [DisplayOrder], [Data], [HtmlData]) VALUES (5, N'Trái cây theo mùa', CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), NULL, N'ProductWidget', 2, 3, N'{{"NumberOfProducts":4,"CategoryId":3,"OrderBy":"Newest","FeaturedOnly":false}}', NULL) 
SET IDENTITY_INSERT [dbo].[Core_WidgetInstance] OFF 
GO

SET IDENTITY_INSERT [dbo].[Reviews_Review] ON 
INSERT INTO [dbo].[Reviews_Review] ([Id], [UserId], [Title], [Comment], [Rating], [ReviewerName], [Status], [CreatedOn], [EntityTypeId], [EntityId]) VALUES (1, 10, N'Dâu rất tươi', N'Dâu đỏ đều, không có quả dập. Sẽ đặt tiếp.', 5, N'Minh Anh', 5, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), N'Product', 12) 
INSERT INTO [dbo].[Reviews_Review] ([Id], [UserId], [Title], [Comment], [Rating], [ReviewerName], [Status], [CreatedOn], [EntityTypeId], [EntityId]) VALUES (2, 10, N'Xoài ngon', N'Xoài chín vừa, ngọt thơm đúng vị Hòa Lộc.', 5, N'Thu Hà', 5, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), N'Product', 13) 
INSERT INTO [dbo].[Reviews_Review] ([Id], [UserId], [Title], [Comment], [Rating], [ReviewerName], [Status], [CreatedOn], [EntityTypeId], [EntityId]) VALUES (3, 10, N'Cà rốt ngọt', N'Cà rốt giòn, ngọt. Giao nhanh trong buổi sáng.', 4, N'Quốc Bảo', 5, CAST(N'2025-01-01T08:00:00+07:00' AS DateTimeOffset), N'Product', 6) 
SET IDENTITY_INSERT [dbo].[Reviews_Review] OFF 
GO

UPDATE [dbo].[Core_AppSetting] SET [Value] = N'vi-VN' WHERE [Id] = N'Global.CurrencyCulture' 
GO

UPDATE [dbo].[Core_AppSetting] SET [Value] = N'0' WHERE [Id] = N'Global.CurrencyDecimalPlace' 
GO

