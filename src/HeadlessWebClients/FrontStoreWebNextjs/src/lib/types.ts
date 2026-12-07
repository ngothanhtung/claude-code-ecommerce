// Shapes returned by FrontStoreApi (/store/v1, camelCase JSON). See https://localhost:7300/docs.

export type Problem = {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
};

export type Meta = { title: string | null; keywords: string | null; description: string | null };

export type StoreInfo = {
  defaultCulture: string;
  cultures: { id: string; name: string }[];
  currency: { culture: string; code: string; decimalPlaces: number };
  timeZone: string;
  storefrontUrl: string;
};

export type Price = {
  price: number;
  oldPrice: number | null;
  percentOfSaving: number;
  priceText: string | null;
  oldPriceText: string | null;
};

export type Category = {
  id: number;
  name: string;
  slug: string;
  parentId: number | null;
  displayOrder: number;
  includeInMenu: boolean;
  thumbnailUrl: string | null;
};

export type CategoryDetail = Category & { description: string | null; meta: Meta };

export type Brand = { id: number; name: string; slug: string; description: string | null };

export type ProductSummary = {
  id: number;
  name: string;
  slug: string;
  thumbnailUrl: string | null;
  price: Price;
  isCallForPricing: boolean;
  isAllowToOrder: boolean;
  reviewsCount: number;
  ratingAverage: number | null;
};

export type Facet = { id: number; name: string; slug: string; parentId: number | null; count: number };

export type ProductList = {
  total: number;
  page: number;
  pageSize: number;
  items: ProductSummary[];
  facets: { minPrice: number; maxPrice: number; categories: Facet[]; brands: Facet[] } | null;
};

export type ProductOption = {
  id: number;
  name: string;
  values: { value: string; display: string; displayType: string }[];
};

export type ProductVariation = {
  id: number;
  name: string;
  normalizedName: string;
  price: Price;
  isAllowToOrder: boolean;
  isCallForPricing: boolean;
  stockTrackingIsEnabled: boolean;
  stockQuantity: number;
  options: { optionId: number; optionName: string; value: string }[];
  images: ProductImage[];
};

export type ProductImage = { url: string; thumbnailUrl: string };

export type ProductDetail = {
  id: number;
  name: string;
  slug: string;
  shortDescription: string | null;
  description: string | null;
  specification: string | null;
  meta: Meta;
  price: Price;
  isCallForPricing: boolean;
  isAllowToOrder: boolean;
  stockTrackingIsEnabled: boolean;
  stockQuantity: number;
  reviewsCount: number;
  ratingAverage: number | null;
  brand: { id: number; name: string; slug: string } | null;
  categories: { id: number; name: string; slug: string }[];
  attributes: { name: string; value: string }[];
  images: ProductImage[];
  options: ProductOption[];
  variations: ProductVariation[];
  relatedProducts: ProductSummary[];
  crossSellProducts: ProductSummary[];
};

export type SlugTarget = {
  slug: string;
  entityType: "Product" | "Category" | "Brand" | "Page" | "PageCategory" | "NewsItem" | "NewsCategory" | "Vendor";
  entityId: number;
  name: string;
};

export type MenuItem = {
  id: number;
  name: string;
  link: string | null;
  entityType: string | null;
  entityId: number | null;
  children: MenuItem[];
};

export type Menu = { id: number; name: string; items: MenuItem[] };

export type PageLink = { id: number; name: string; slug: string };

/** `categories`: the page's category and its parents, root first; `sectionPages`: published pages of that category. */
export type CmsPage = { id: number; name: string; slug: string; body: string | null; meta: Meta; categories: PageLink[]; sectionPages: PageLink[] };

export type PageCategory = {
  id: number;
  name: string;
  slug: string;
  description: string | null;
  metaTitle: string | null;
  metaDescription: string | null;
  parents: PageLink[];
  children: PageLink[];
  pages: PageLink[];
};

export type NewsSummary = {
  id: number;
  name: string;
  slug: string;
  shortContent: string | null;
  thumbnailUrl: string | null;
  publishedOn: string;
};

export type NewsItem = NewsSummary & {
  fullContent: string | null;
  categories: { id: number; name: string; slug: string }[];
  meta: Meta;
};

export type NewsCategory = { id: number; name: string; slug: string };

export type Paged<T> = { total: number; page: number; pageSize: number; items: T[] };

export type CartItem = {
  id: number;
  productId: number;
  productName: string;
  imageUrl: string | null;
  quantity: number;
  price: number;
  oldPrice: number | null;
  priceText: string | null;
  lineTotal: number;
  lineTotalText: string | null;
  isAvailable: boolean;
  stockQuantity: number | null;
  options: { name: string; value: string }[];
  /** Gift card product: one card per unit, for the recipient in giftCard (the buyer when empty). */
  isGiftCard: boolean;
  giftCardType: "virtual" | "physical" | null;
  giftCard: GiftCardInfo | null;
};

export type GiftCardInfo = {
  recipientName: string | null;
  recipientEmail: string | null;
  senderName: string | null;
  senderEmail: string | null;
  message: string | null;
};

export type Cart = {
  items: CartItem[];
  itemCount: number;
  subTotal: number;
  discount: number;
  subTotalWithDiscount: number;
  subTotalText: string | null;
  discountText: string | null;
  subTotalWithDiscountText: string | null;
  isValid: boolean;
};

export type CouponResult = { couponCode: string; couponRuleName: string; discountAmount: number; discountText: string };

export type TokenResponse = { tokenType: string; accessToken: string; expiresIn: number; refreshToken: string };

export type Profile = {
  id: number;
  email: string;
  fullName: string | null;
  phoneNumber: string | null;
  culture: string | null;
  defaultShippingAddressId: number | null;
};

export type Country = {
  id: string;
  name: string;
  isDistrictEnabled: boolean;
  isCityEnabled: boolean;
  isZipCodeEnabled: boolean;
};

export type Region = { id: number; name: string };

export type AddressInput = {
  contactName: string;
  phone: string;
  addressLine1: string;
  addressLine2?: string | null;
  countryId: string;
  stateOrProvinceId: number;
  districtId?: number | null;
  city?: string | null;
  zipCode?: string | null;
};

export type SavedAddress = {
  id: number;
  type: string;
  isDefaultShipping: boolean;
  contactName: string | null;
  phone: string | null;
  addressLine1: string | null;
  addressLine2: string | null;
  city: string | null;
  zipCode: string | null;
  districtId: number | null;
  districtName: string | null;
  stateOrProvinceId: number;
  stateOrProvinceName: string | null;
  countryId: string;
  countryName: string | null;
};

export type Checkout = {
  id: string;
  couponCode: string | null;
  couponError: string | null;
  items: {
    productId: number;
    productName: string;
    imageUrl: string | null;
    quantity: number;
    price: number;
    priceText: string | null;
    isAvailable: boolean;
    options: { key: string; value: string }[];
    giftCardType: "virtual" | "physical" | null;
    giftCardRecipient: string | null;
  }[];
  subTotal: number;
  discount: number;
  taxAmount: number | null;
  isProductPriceIncludeTax: boolean;
  shippingAmount: number | null;
  shippingMethod: string | null;
  orderTotal: number;
  subTotalText: string | null;
  discountText: string | null;
  taxAmountText: string | null;
  shippingAmountText: string | null;
  orderTotalText: string | null;
  hasDeliveryInformation: boolean;
  isOrdered: boolean;
  /** The shopper's reward points; null when the store has no reward points program. */
  rewardPoints: CheckoutRewardPoints | null;
  /** Gift cards entered at checkout; what they pay is already taken off orderTotal. */
  giftCards: CheckoutGiftCards;
  /** False when reward points and gift cards cover the order: place it with the "NoPayment" method. */
  paymentRequired: boolean;
};

export type CheckoutGiftCards = {
  enabled: boolean;
  applied: { code: string; amount: number; amountText: string; remainingAfter: number; remainingAfterText: string }[];
  amount: number;
  amountText: string;
};

/** Reward points at checkout: the redeemed amount is already taken off orderTotal. */
export type CheckoutRewardPoints = {
  balance: number;
  minimumToUse: number;
  usablePoints: number;
  usableAmount: number;
  usableAmountText: string;
  use: boolean;
  redeemedPoints: number;
  redeemedAmount: number;
  redeemedAmountText: string;
  /** Points the order will earn, when the store shows it. */
  pointsToEarn: number | null;
};

/** GET me/reward-points. */
export type RewardPoints = {
  balance: number;
  balanceAmount: number;
  balanceAmountText: string;
  pending: number;
  expiringPoints: number;
  nextExpiry: string | null;
  exchangeRate: number;
  exchangeRateText: string;
  minimumPointsToUse: number;
  items: RewardPointsEntry[];
  page: number;
  pageSize: number;
  total: number;
};

export type RewardPointsEntry = {
  id: number;
  createdOn: string;
  points: number;
  type: "Registration" | "Purchase" | "Redeemed" | "Admin" | "PurchaseReversed" | "RedeemedReturned" | "Expired";
  message: string | null;
  orderId: number | null;
  remainingPoints: number | null;
  state: "pending" | "active" | "used" | "expired" | null;
  activatedOn: string;
  endOn: string | null;
};

export type ShippingOption = { name: string; description: string | null; price: number; priceText: string | null };

export type ShippingQuote = {
  shippingOptions: ShippingOption[];
  selectedShippingMethod: string | null;
  checkout: Checkout;
};

export type DeliveryRequest = {
  shippingAddressId?: number | null;
  shippingAddress?: AddressInput | null;
  shippingMethod?: string | null;
  useShippingAddressAsBillingAddress: boolean;
  billingAddressId?: number | null;
  billingAddress?: AddressInput | null;
  orderNote?: string | null;
};

export type PaymentMethod = {
  id: string;
  name: string;
  flow: "offline" | "redirect" | "clientSdk" | null;
  availableInApi: boolean;
};

export type OrderPayment = {
  orderId: number;
  status: string;
  orderTotal: number;
  payment: { status: "placed" | "paid" | "redirect" | "failed" | "pending"; redirectUrl: string | null; message: string | null };
};

export type OrderSummary = {
  id: number;
  createdOn: string;
  status: string;
  orderTotal: number;
  orderTotalText: string | null;
  itemCount: number;
};

export type OrderDetail = {
  id: number;
  createdOn: string;
  status: string;
  paymentMethod: string | null;
  shippingMethod: string | null;
  orderNote: string | null;
  couponCode: string | null;
  /** True when GET orders/{id}/return gives a return form (returns enabled, order shipped/complete, in time, units left). */
  canRequestReturn: boolean;
  totals: {
    subTotal: number;
    discountAmount: number;
    shippingFeeAmount: number;
    taxAmount: number;
    paymentFeeAmount: number;
    orderTotal: number;
    subTotalText: string;
    discountAmountText: string;
    shippingFeeAmountText: string;
    taxAmountText: string;
    paymentFeeAmountText: string;
    redeemedRewardPointsAmount: number;
    redeemedRewardPointsAmountText: string;
    giftCardAmount: number;
    giftCardAmountText: string;
    orderTotalText: string;
  };
  /** Gift cards that paid part of the order; returned once given back (canceled or refunded). */
  giftCards: { code: string; amount: number; amountText: string; returned: boolean }[];
  rewardPoints: { redeemedPoints: number; earnedPoints: number; earnedReversed: boolean; redeemedReturned: boolean };
  shippingAddress: {
    contactName: string | null;
    phone: string | null;
    addressLine1: string | null;
    addressLine2: string | null;
    city: string | null;
    zipCode: string | null;
    districtName: string | null;
    stateOrProvinceName: string | null;
    countryName: string | null;
  } | null;
  items: {
    productId: number;
    productName: string;
    imageUrl: string | null;
    options: { name: string; value: string }[];
    quantity: number;
    productPrice: number;
    productPriceText: string;
    lineTotal: number;
    lineTotalText: string;
    giftCardRecipient: string | null;
  }[];
};

export type WishListItem = {
  productId: number;
  name: string;
  slug: string;
  thumbnailUrl: string | null;
  price: number;
  oldPrice: number | null;
  priceText: string | null;
  isAllowToOrder: boolean;
  addedOn: string;
};

/** Result of a Server Action: the data, or a message for the shopper (and the API's problem code). */
export type ActionResult<T = void> = { ok: true; data: T } | { ok: false; error: string; code?: string; fields?: Record<string, string[]> };

/** Widgets (GET store/v1/widgets), managed in the back office under "Widget"; `zone` is a zone key (see ZONE). */
type WidgetBase = { id: number; name: string; zone: string; zoneId: number; displayOrder: number };

export type CarouselSlide = { imageUrl: string; caption: string | null; subCaption: string | null; linkText: string | null; targetUrl: string | null };

export type SpaceBarItem = { iconHtml: string | null; title: string | null; description: string | null; imageUrl: string | null };

export type HeroContent = {
  kicker: string | null;
  title: string;
  description: string | null;
  imageUrl: string | null;
  /** The first one is the main button. */
  buttons: { text: string; url: string }[];
};

/** RichTextWidget layout; the title is the widget name, the content its `html`. */
export type RichTextLayout = { showTitle: boolean; width: "narrow" | "wide"; align: "left" | "center"; highlight: boolean };

export type Widget = WidgetBase &
  (
    | { type: "HeroWidget"; html: null; content: HeroContent }
    | { type: "CarouselWidget"; html: null; content: { items: CarouselSlide[] } }
    | { type: "ProductWidget" | "SimpleProductWidget"; html: null; content: { products: ProductSummary[] } }
    | { type: "CategoryWidget"; html: null; content: { category: { id: number; name: string; slug: string; description: string | null; thumbnailUrl: string | null } } }
    | { type: "SpaceBarWidget"; html: null; content: { items: SpaceBarItem[] } }
    | { type: "HtmlWidget"; html: string; content: null }
    | { type: "RichTextWidget"; html: string; content: RichTextLayout }
    // Types without data for clients (e.g. RecentlyViewedWidget) or added later: rendered as nothing.
    | { type: "RecentlyViewedWidget"; html: null; content: null }
  );

/** Return requests (GET store/v1/orders/{id}/return, POST orders/{id}/return-requests, GET return-requests). */
export type ReturnOption = { id: number; name: string };

export type ReturnForm = {
  orderId: number;
  orderedOn: string;
  items: {
    orderItemId: number;
    productId: number;
    productName: string;
    imageUrl: string | null;
    options: { name: string; value: string }[];
    productPrice: number;
    productPriceText: string;
    orderedQuantity: number;
    availableQuantity: number;
  }[];
  /** Empty list: the form does not ask. */
  reasons: ReturnOption[];
  actions: ReturnOption[];
};

export type ReturnRequestInput = { items: { orderItemId: number; quantity: number }[]; reasonId: number | null; actionId: number | null; comments: string };

export type ReturnRequest = {
  customNumber: string;
  orderId: number;
  productId: number;
  productName: string;
  imageUrl: string | null;
  options: { name: string; value: string }[];
  quantity: number;
  reasonForReturn: string | null;
  requestedAction: string | null;
  customerComments: string | null;
  /** Pending, Received, ReturnAuthorized, ItemsRepaired, ItemsRefunded, RequestRejected, Cancelled. */
  status: string;
  createdOn: string;
};

/** Amount + formatted text (affiliate API). */
export type MoneyText = { amount: number; text: string };

export type AffiliateStatus = "Pending" | "Active" | "Suspended" | "Rejected";

export type AffiliatePayout = {
  id: number;
  createdOn: string;
  amount: MoneyText;
  status: "Requested" | "Processing" | "Paid" | "Rejected";
  bankName: string | null;
  /** Masked ("•••• 6789"). */
  accountNumber: string | null;
  transactionReference: string | null;
  note: string | null;
  paidOn: string | null;
  commissionCount: number;
};

/** GET me/affiliate: affiliate is null until the customer applies. */
export type AffiliateAccount = {
  program: { enabled: boolean; termsHtml: string | null; defaultCommissionRate: number; attributionDays: number; holdDays: number; minimumPayout: MoneyText };
  isRegistered: boolean;
  canApply: boolean;
  canRequestPayout: boolean;
  affiliate: {
    id: number;
    status: AffiliateStatus;
    statusReason: string | null;
    fullName: string;
    email: string | null;
    phone: string | null;
    countryId: string;
    stateOrProvinceId: number;
    friendlyUrlName: string | null;
    channels: string | null;
    payoutBankName: string | null;
    payoutAccountNumber: string | null;
    payoutAccountHolder: string | null;
    commissionRate: number;
    createdOn: string;
    approvedOn: string | null;
    /** Links are any store URL plus linkParameter=linkValue. */
    linkParameter: string;
    linkValue: string;
  } | null;
  balance: { pending: MoneyText; available: MoneyText; inPayout: MoneyText; paid: MoneyText } | null;
  openPayout: AffiliatePayout | null;
  /** Tier progress (null before approval). */
  tier: AffiliateTierStatus | null;
  /** Base rate and the category / brand / product rules that beat it (null before approval). */
  rates: AffiliateRates | null;
};

export type AffiliateTier = { id: number; name: string; rate: number; minSales: MoneyText; description: string | null };

export type AffiliateTierStatus = {
  current: AffiliateTier | null;
  /** Null at the top tier or when the store fixed the tier. */
  next: AffiliateTier | null;
  sales: MoneyText;
  remaining: MoneyText | null;
  /** Sales of the last N days; 0 = all time. */
  periodDays: number;
  isLocked: boolean;
  tiers: AffiliateTier[];
};

export type AffiliateRateSource = "Default" | "Tier" | "Affiliate" | "Brand" | "Category" | "Product";

export type AffiliateRates = {
  base: { rate: number; source: AffiliateRateSource; sourceName: string | null };
  rules: { targetType: "Category" | "Brand" | "Product"; targetId: number; name: string; slug: string | null; rate: number }[];
};

/** A short link /go/{code} of the affiliate (path = root-relative store page). */
export type AffiliateShortLink = {
  id: number;
  code: string;
  path: string;
  name: string | null;
  source: string | null;
  clicks: number;
  lastClickedOn: string | null;
  createdOn: string;
};

/** GET me/affiliate/dashboard. */
export type AffiliateDashboard = {
  days: number;
  clicks: number;
  orders: number;
  conversionRate: number;
  sales: MoneyText;
  commission: MoneyText;
  series: { day: string; clicks: number; orders: number; commission: number }[];
  sources: { source: string; clicks: number }[];
};

export type AffiliateCommission = {
  id: number;
  /** Adjustment = taken back (negative) or added after the order's commission was paid. */
  kind: "Commission" | "Adjustment";
  orderId: number;
  orderedOn: string;
  /** Masked name ("N*** V*** A***"). */
  customer: string;
  baseAmount: MoneyText;
  rate: number;
  amount: MoneyText;
  status: "Pending" | "Approved" | "Paid" | "Canceled";
  eligibleOn: string | null;
  note: string | null;
  payoutId: number | null;
};

export type AffiliateApplicationInput = {
  fullName: string;
  phone: string;
  countryId: string;
  stateOrProvinceId: number | null;
  friendlyUrlName: string;
  channels: string;
  payoutBankName: string;
  payoutAccountNumber: string;
  payoutAccountHolder: string;
  acceptTerms: boolean;
};

export type AffiliateProfileInput = Pick<AffiliateApplicationInput, "phone" | "friendlyUrlName" | "channels" | "payoutBankName" | "payoutAccountNumber" | "payoutAccountHolder">;

export type MapPoint = { latitude: number; longitude: number };

/** GET store/v1/orders/{id}/shipments. status: 10 waiting for pickup … 50 delivered, 60 failed, 70/80 returning/returned, 90 cancelled, 95 problem. */
export type ShipmentTracking = {
  id: number;
  orderId: number;
  carrierId: string;
  carrierName: string;
  serviceName: string | null;
  trackingNumber: string | null;
  trackingUrl: string | null;
  status: number;
  statusKey: string;
  statusReason: string | null;
  isFinal: boolean;
  isLive: boolean;
  createdOn: string;
  expectedDeliveryOn: string | null;
  pickedUpOn: string | null;
  deliveredOn: string | null;
  courier: { name: string | null; phone: string | null; vehicle: string | null; photoUrl: string | null; location: MapPoint | null; locatedOn: string | null } | null;
  origin: MapPoint | null;
  destination: MapPoint | null;
  route: MapPoint[];
  events: { occurredOn: string; status: number; statusKey: string; description: string | null; location: string | null }[];
  items: { productId: number; productName: string; quantity: number }[];
};

/** GET store/v1/shipping/map. */
export type MapSettings = { tileUrl: string; attribution: string };
