-- PostgreSQL. Run with: psql -d <database> -f <this file>
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'A value for the {0} property was not provided.', 'A value for the {0} property was not provided.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'A value is required.', 'A value is required.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Account Dashboard', 'Account Dashboard')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Account Information', 'Account Information')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Actions', 'Actions')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add Address', 'Add Address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add another address', 'Add another address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add another service to log in.', 'Add another service to log in.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add Attribute', 'Add Attribute')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add Comment', 'Add Comment')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add Option', 'Add Option')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add Reply', 'Add Reply')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add Review', 'Add Review')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add to cart', 'Add to cart')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add to Compare', 'Add to Compare')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add to Wishlist', 'Add to Wishlist')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Added Attributes', 'Added Attributes')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Address Book', 'Address Book')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Address', 'Address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'All Categories', 'All Categories')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'All', 'All')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Application Settings', 'Application Settings')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Apply', 'Apply')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Approve', 'Approve')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Approved', 'Approved')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Associate your {0} account.', 'Associate your {0} account.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Attribute Name', 'Attribute Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Available Attributes', 'Available Attributes')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Available Options', 'Available Options')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Back', 'Back')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Billing Address', 'Billing Address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Body', 'Body')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Brand', 'Brand')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Brands', 'Brands')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Cancel Order', 'Cancel Order')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Cancel', 'Cancel')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Cart Price Rule Usages', 'Cart Price Rule Usages')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Cart Price Rule', 'Cart Price Rule')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Cart Price Rules', 'Cart Price Rules')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Cart subtotal', 'Cart subtotal')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Catalog', 'Catalog')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Catalog.IsCommentsRequireApproval', 'Catalog.IsCommentsRequireApproval')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Catalog.IsProductPriceIncludeTax', 'Catalog.IsProductPriceIncludeTax')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Catalog.ProductPageSize', 'Catalog.ProductPageSize')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Categories', 'Categories')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Category Mapping', 'Category Mapping')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Category', 'Category')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Change Password Form', 'Change Password Form')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Change password', 'Change password')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Change', 'Change')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Choose one', 'Choose one')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'City', 'City')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Clone Product', 'Clone Product')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Code', 'Code')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Comment', 'Comment')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Comments', 'Comments')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Configuration', 'Configuration')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Configure', 'Configure')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Confirm new password', 'Confirm new password')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Confirm password', 'Confirm password')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Contact Area', 'Contact Area')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Contact Areas', 'Contact Areas')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Contact name', 'Contact name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Content Management', 'Content Management')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Content', 'Content')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Continue shopping', 'Continue shopping')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Count', 'Count')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Countries', 'Countries')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Country', 'Country')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'CountryId', 'CountryId')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Coupon Code', 'Coupon Code')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create a new account.', 'Create a new account.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Address', 'Create Address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Brand', 'Create Brand')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Cart Price Rule', 'Create Cart Price Rule')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Category', 'Create Category')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Contact Area', 'Create Contact Area')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Country', 'Create Country')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Customer Group', 'Create Customer Group')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Menu', 'Create Menu')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Order', 'Create Order')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Page', 'Create Page')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Product Attribute Group', 'Create Product Attribute Group')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Product Attribute', 'Create Product Attribute')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Product Display Widget', 'Create Product Display Widget')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Product Option', 'Create Product Option')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Product Template', 'Create Product Template')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Product', 'Create Product')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create State or Providence', 'Create State or Providence')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Tax Class', 'Create Tax Class')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Tax Rate', 'Create Tax Rate')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create User', 'Create User')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Vendor', 'Create Vendor')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Warehouse', 'Create Warehouse')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Widget', 'Create Widget')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create', 'Create')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Created On', 'Created On')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'CreatedOn', 'CreatedOn')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Cross-sell Products', 'Cross-sell Products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Current password', 'Current password')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Current Price', 'Current Price')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Current Quantity', 'Current Quantity')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Current theme', 'Current theme')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Customer comments', 'Customer comments')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Customer Groups', 'Customer Groups')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Customer reviews', 'Customer reviews')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Customer Service', 'Customer Service')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Customer', 'Customer')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Dashboard', 'Dashboard')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Date', 'Date')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Default shipping address', 'Default shipping address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Delete Option', 'Delete Option')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Delete', 'Delete')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Description', 'Description')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Discount', 'Discount')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Display City', 'Display City')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Display District', 'Display District')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Display Order', 'Display Order')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Display Postal Code', 'Display Postal Code')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'District', 'District')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Download', 'Download')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Address', 'Edit Address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Brand', 'Edit Brand')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Category', 'Edit Category')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Page', 'Edit Page')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Product Attribute Group', 'Edit Product Attribute Group')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Product Attribute', 'Edit Product Attribute')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Product Display Widget', 'Edit Product Display Widget')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Product Option', 'Edit Product Option')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Product Template', 'Edit Product Template')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Product', 'Edit Product')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit User', 'Edit User')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit Vendor', 'Edit Vendor')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit', 'Edit')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Email', 'Email')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Enable Stock Tracking', 'Enable Stock Tracking')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'End', 'End')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Enjoy and see also', 'Enjoy and see also')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Enjoy and take also', 'Enjoy and take also')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Enter your email.', 'Enter your email.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Entity Name', 'Entity Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Export', 'Export')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'External Logins', 'External Logins')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Filter by', 'Filter by')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'find by commenter', 'find by commenter')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Forgot your password?', 'Forgot your password?')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Full name', 'Full name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'FullName', 'FullName')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'General Information', 'General Information')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Generate Combinations', 'Generate Combinations')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Global.AssetVersion', 'Global.AssetVersion')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Go to shopping', 'Go to shopping')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Group', 'Group')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'GTIN', 'GTIN')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Has Options', 'Has Options')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Hello {0}!', 'Hello {0}!')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Home', 'Home')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'hone Number', 'hone Number')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Id', 'Id')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Images', 'Images')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Import', 'Import')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Include in menu', 'Include in menu')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Incomplete orders', 'Incomplete orders')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Information', 'Information')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Installed themes', 'Installed themes')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Inventory', 'Inventory')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Active', 'Is Active')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Allowed To Order', 'Is Allowed To Order')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Billing Enabled', 'Is Billing Enabled')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Called For Pricing', 'Is Called For Pricing')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Featured', 'Is Featured')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Published', 'Is Published')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Shipping Enabled', 'Is Shipping Enabled')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Visible Individually', 'Is Visible Individually')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'IsEnabled', 'IsEnabled')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Keyword', 'Keyword')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Latest orders', 'Latest orders')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Log in', 'Log in')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Log off', 'Log off')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage address', 'Manage address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage Contact Area', 'Manage Contact Area')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage Contact', 'Manage Contact')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage Cross-sell Products', 'Manage Cross-sell Products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage Related Products', 'Manage Related Products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage Translations', 'Manage Translations')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage warehouse products', 'Manage warehouse products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage', 'Manage')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manager of Vendor', 'Manager of Vendor')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Managers', 'Managers')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Maybe the page was moved or deleted, or perhaps you just mistyped the address.', 'Maybe the page was moved or deleted, or perhaps you just mistyped the address.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Menus', 'Menus')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Meta Description', 'Meta Description')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Meta Keywords', 'Meta Keywords')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Meta Title', 'Meta Title')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Most search keywords', 'Most search keywords')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Most searched keywords', 'Most searched keywords')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Most viewed products', 'Most viewed products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'My Settings', 'My Settings')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Name', 'Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'New Old Price', 'New Old Price')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'New password', 'New password')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'New Price', 'New Price')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'News.PageSize', 'News.PageSize')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'No', 'No')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Not Approved', 'Not Approved')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Not available', 'Not available')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Not Vendor', 'Not Vendor')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Note that the updated translations only be affected after the application is restarted', 'Note that the updated translations only be affected after the application is restarted')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Null value is invalid.', 'Null value is invalid.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Number of Products', 'Number of Products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Old Price', 'Old Price')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Option Combinations', 'Option Combinations')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Option Values', 'Option Values')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order By', 'Order By')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order Detail', 'Order Detail')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order History', 'Order History')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order Id', 'Order Id')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order Information', 'Order Information')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order note', 'Order note')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order Status', 'Order Status')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order summary', 'Order summary')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order Total', 'Order Total')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Order', 'Order')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'OrderId', 'OrderId')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Orders', 'Orders')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Out Of Stock', 'Out Of Stock')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Pages', 'Pages')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Parent Category', 'Parent Category')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Password', 'Password')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Payment Providers', 'Payment Providers')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Payment', 'Payment')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Pending review replies', 'Pending review replies')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Pending reviews', 'Pending reviews')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Pending', 'Pending')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Phone Number', 'Phone Number')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Phone', 'Phone')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Postal Code', 'Postal Code')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Posted by', 'Posted by')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Preview', 'Preview')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Price', 'Price')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Process to Checkout', 'Process to Checkout')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Attribute Groups', 'Product Attribute Groups')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Attribute', 'Product Attribute')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Attributes', 'Product Attributes')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product detail', 'Product detail')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Documents', 'Product Documents')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Images', 'Product Images')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Information', 'Product Information')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Name', 'Product Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Options', 'Product Options')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Price Management', 'Product Price Management')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Prices', 'Product Prices')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Sku', 'Product Sku')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product specification', 'Product specification')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Templates', 'Product Templates')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product Variations', 'Product Variations')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Product', 'Product')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'products in your cart', 'products in your cart')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Products', 'Products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Promotions', 'Promotions')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Publish End', 'Publish End')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Publish Start', 'Publish Start')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Quantity', 'Quantity')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Rate this product', 'Rate this product')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Rate', 'Rate')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Rating average', 'Rating average')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Rating', 'Rating')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Recently viewed products', 'Recently viewed products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Register as a new user?', 'Register as a new user?')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Register', 'Register')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Related Products', 'Related Products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Remember me?', 'Remember me?')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Reply', 'Reply')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'results', 'results')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Review comment', 'Review comment')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Review Replies', 'Review Replies')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Review title', 'Review title')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'reviews', 'reviews')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Roles', 'Roles')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Rule Name', 'Rule Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Sales', 'Sales')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Save', 'Save')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Search here...', 'Search here...')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Security', 'Security')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Select culture', 'Select culture')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'SEO', 'SEO')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Set as default shipping address', 'Set as default shipping address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Settings', 'Settings')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Shipment Id', 'Shipment Id')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Shipments', 'Shipments')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Shipping address', 'Shipping address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Shipping Information', 'Shipping Information')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Shipping methods', 'Shipping methods')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Shipping Providers', 'Shipping Providers')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Shipping', 'Shipping')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Shopping Cart', 'Shopping Cart')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Short content', 'Short content')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Short Description', 'Short Description')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Site', 'Site')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'SKU', 'SKU')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Slug', 'Slug')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Sort by:', 'Sort by:')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Special Price End', 'Special Price End')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Special Price Start', 'Special Price Start')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Special Price', 'Special Price')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Specification', 'Specification')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'stars', 'stars')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Start', 'Start')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'State or Province', 'State or Province')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'States or Provinces', 'States or Provinces')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Status', 'Status')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Stock History', 'Stock History')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Stock management', 'Stock management')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Stock Quantity', 'Stock Quantity')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Stocks', 'Stocks')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Submit comment', 'Submit comment')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Submit review', 'Submit review')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Submit', 'Submit')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Submiting review is only enable for users who have bought this product', 'Submiting review is only enable for users who have bought this product')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Subtotal', 'Subtotal')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'System', 'System')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Tax Class', 'Tax Class')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Tax Classes', 'Tax Classes')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Tax Rates', 'Tax Rates')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Tax.DefaultTaxClassId', 'Tax.DefaultTaxClassId')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Thank you {0} for your review', 'Thank you {0} for your review')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The {0} field is not a valid e-mail address.', 'The {0} field is not a valid e-mail address.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The {0} field is required.', 'The {0} field is required.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The {0} must be at least {2} and at max {1} characters long.', 'The {0} must be at least {2} and at max {1} characters long.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The Email field is not a valid e-mail address.', 'The Email field is not a valid e-mail address.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The Email field is required.', 'The Email field is required.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The new password and confirmation password do not match.', 'The new password and confirmation password do not match.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The page you have requested cannot be found', 'The page you have requested cannot be found')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The password and confirmation password do not match.', 'The password and confirmation password do not match.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The product has been added to your cart', 'The product has been added to your cart')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The supplied value is invalid for {0}.', 'The supplied value is invalid for {0}.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The value {0} is invalid.', 'The value {0} is invalid.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'The value {0} is not valid for {1}.', 'The value {0} is not valid for {1}.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Themes', 'Themes')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'There are currently no items in your wish list.', 'There are currently no items in your wish list.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'There are no items in this cart.', 'There are no items in this cart.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Thumbnail', 'Thumbnail')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Title', 'Title')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Tracking Number', 'Tracking Number')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Translations', 'Translations')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Use a local account to log in.', 'Use a local account to log in.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Use another service to log in.', 'Use another service to log in.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Use Selected Shipping Address As Billing Address', 'Use Selected Shipping Address As Billing Address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Use', 'Use')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'User List', 'User List')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Users', 'Users')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Value', 'Value')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'VAT included', 'VAT included')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Vendor Name', 'Vendor Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Vendors', 'Vendors')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'View cart', 'View cart')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'View History', 'View History')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'View Online Themes', 'View Online Themes')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'View options', 'View options')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Warehouse', 'Warehouse')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Warehouses', 'Warehouses')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'We are sorry!', 'We are sorry!')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Why not try and find your way using the navigation bar above or click on the logo to return our home page.', 'Why not try and find your way using the navigation bar above or click on the logo to return our home page.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Widget Instances', 'Widget Instances')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Widget Name', 'Widget Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Widget Type', 'Widget Type')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Widget Zone', 'Widget Zone')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Widgets', 'Widgets')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Wish List', 'Wish List')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Yes', 'Yes')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'You don''t have any default address', 'You don''t have any default address')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'You have', 'You have')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'You save', 'You save')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Your account', 'Your account')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Your comment should not have personal information. 10 - 300 characters:', 'Your comment should not have personal information. 10 - 300 characters:')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Your comment', 'Your comment')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Your review will be showed within the next 24h.', 'Your review will be showed within the next 24h.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Your review will be shown within the next 24h.', 'Your review will be shown within the next 24h.')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Zip Code', 'Zip Code')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage News Categories', 'Manage News Categories')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage News Items', 'Manage News Items')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'News Item List', 'News Item List')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'News Item Name', 'News Item Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create News Item', 'Create News Item')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Edit News Item', 'Edit News Item')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Thumbnail Image', 'Thumbnail Image')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Belong to categories', 'Belong to categories')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'records found', 'records found')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'After vendor is created. Go to user list and create or set users as managers', 'After vendor is created. Go to user list and create or set users as managers')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Contact Area Name', 'Contact Area Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Thumbnails', 'Thumbnails')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Product Published', 'Is Product Published')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Is Featured in this Category', 'Is Featured in this Category')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Customer Name', 'Customer Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Customer Email', 'Customer Email')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Customer Phone', 'Customer Phone')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Export Orders', 'Export Orders')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Export Orders with Order Lines', 'Export Orders with Order Lines')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Stock management for warehouse', 'Stock management for warehouse')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage products in warehouse', 'Manage products in warehouse')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Adjusted Quantity', 'Adjusted Quantity')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Note', 'Note')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Management products for warehouse', 'Management products for warehouse')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Exist', 'Exist')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Select to add', 'Select to add')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add All Products', 'Add All Products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add selected products', 'Add selected products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Usage limit per coupon', 'Usage limit per coupon')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Usage limit per customer', 'Usage limit per customer')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Discount Amount', 'Discount Amount')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Max Discount Amount', 'Max Discount Amount')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Products Selection', 'Products Selection')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Select products to apply or leave blank for all products', 'Select products to apply or leave blank for all products')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Manage Products Selection', 'Manage Products Selection')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Cart Pricing Rule', 'Create Cart Pricing Rule')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'IsSystem', 'IsSystem')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Items', 'Items')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Caption', 'Caption')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Sub Caption', 'Sub Caption')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Link Url', 'Link Url')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Link Text', 'Link Text')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Image', 'Image')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Add more', 'Add more')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create Carousel Widget', 'Create Carousel Widget')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'News Category List', 'News Category List')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create News Category', 'Create News Category')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'NewsCategory Name', 'NewsCategory Name')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Type', 'Type')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Create State or Province', 'Create State or Province')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'All State or Province', 'All State or Province')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Braintree Settings', 'Braintree Settings')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Public Key', 'Public Key')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Private Key', 'Private Key')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Merchaint Id', 'Merchaint Id')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Production Environment', 'Production Environment')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Payment providers', 'Payment providers')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Global.AssetBundling', 'Global.AssetBundling')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Global.CurrencyCulture', 'Global.CurrencyCulture')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Global.CurrencyDecimalPlace', 'Global.CurrencyDecimalPlace')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Global.DefaultCultureUI', 'Global.DefaultCultureUI')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Global.LocalizedConentEnable', 'Global.LocalizedConentEnable')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Display order', 'Display order')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Include in Menu', 'Include in Menu')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
INSERT INTO "t_vibecommerce_localization_resources" ("CultureId", "Key", "Value")
SELECT "CultureId", "Key", "Value" FROM (VALUES
('en-US', 'Review Title', 'Review Title')
) AS v ("CultureId", "Key", "Value")
WHERE NOT EXISTS (SELECT 1 FROM "t_vibecommerce_localization_resources" t WHERE t."CultureId" = v."CultureId" AND t."Key" = v."Key");
