import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ArrowLeftIcon, MinusIcon, PencilIcon, PlusIcon, SearchIcon, Trash2Icon, UserRoundIcon } from "lucide-react"
import { useEffect, useMemo, useState, type FormEvent } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { toast } from "sonner"
import { api, ApiError, fetchGrid } from "@/lib/api"
import { formatDateTime, useMoney } from "@/lib/format"
import { ConfirmAction } from "@/components/confirm"
import { DataTable, useUrlSort } from "@/components/data-table"
import { EmptyState, ErrorState, Field, PageHeader, Section, SwitchField } from "@/components/common"
import { NativeSelect, NativeSelectOption } from "@/components/ui/native-select"
import { ProductPicker, type ProductLink } from "@/pages/products/parts"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"
import { Textarea } from "@/components/ui/textarea"
import { InputGroup, InputGroupAddon, InputGroupInput } from "@/components/ui/input-group"
import { Field as UiField, FieldContent, FieldDescription, FieldLabel, FieldTitle } from "@/components/ui/field"
import { Item, ItemContent, ItemDescription, ItemGroup, ItemMedia, ItemTitle, ItemActions } from "@/components/ui/item"
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group"
import { DialogForm, DialogLoading, useRouteDialog, DialogView } from "@/components/form-dialog"
import { usePageSize } from "@/lib/ui-store"
import { t } from "@/lib/i18n"

type Named = { id: number; name: string }

function toLocalInput(value: string | null | undefined) {
  if (!value) return ""
  const date = new Date(value)
  return new Date(date.getTime() - date.getTimezoneOffset() * 60_000).toISOString().slice(0, 16)
}
const fromLocalInput = (value: string) => (value ? new Date(value).toISOString() : null)

/* =====================================================================
 * Shipments
 * ===================================================================== */

type ShipmentRow = { id: number; trackingNumber: string | null; orderId: number; warehouseName: string; createdOn: string }

export function ShipmentListPage() {
  const [page, setPage] = useState(1)
  const [term, setTerm] = useState("")
  const [search, setSearch] = useState("")
  const [sort, setSort] = useUrlSort({ predicate: "CreatedOn", reverse: true }, () => setPage(1))
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["shipments", page, pageSize, sort, search],
    queryFn: () =>
      fetchGrid<ShipmentRow>("/api/shipments/grid", {
        page,
        pageSize,
        search: /^\d+$/.test(search) ? { OrderId: search } : { TrackingNumber: search },
        sort,
      }),
    placeholderData: keepPreviousData,
  })
  return (
    <>
      <PageHeader title={t("Vận đơn")} description={t("Các lần xuất hàng từ kho cho đơn hàng. Tạo vận đơn từ trang chi tiết đơn hàng.")} />
      <form
        className="mb-4 flex flex-wrap items-center gap-2"
        role="search"
        onSubmit={(e) => {
          e.preventDefault()
          setPage(1)
          setSearch(term.trim())
        }}
      >
        <InputGroup className="w-full max-w-sm">
          <InputGroupInput aria-label={t("Tìm vận đơn")} placeholder={t("Mã đơn hàng hoặc mã vận đơn…")} value={term} onChange={(e) => setTerm(e.target.value)} />
          <InputGroupAddon>
            <SearchIcon />
          </InputGroupAddon>
        </InputGroup>
        <Button type="submit" variant="secondary">
          {t("Tìm")}
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Vận đơn")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={search ? t("Không có vận đơn phù hợp") : t("Chưa có vận đơn nào")} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            { key: "id", sortKey: "Id", header: t("Vận đơn"), cell: (r) => <Link className="font-medium text-primary hover:underline" to={`/shipments/${r.id}`}>#{r.id}</Link> },
            { key: "order", sortKey: "OrderId", header: t("Đơn hàng"), cell: (r) => <Link className="hover:underline" to={`/orders/${r.orderId}`}>#{r.orderId}</Link> },
            { key: "tracking", sortKey: "TrackingNumber", header: t("Mã vận đơn"), cell: (r) => r.trackingNumber ?? <span className="text-muted-foreground">—</span> },
            { key: "warehouse", sortKey: "Warehouse.Name", header: t("Kho hàng"), cell: (r) => r.warehouseName },
            { key: "created", sortKey: "CreatedOn", header: t("Tạo lúc"), className: "text-right text-muted-foreground", cell: (r) => formatDateTime(r.createdOn) },
          ]}
        />
      )}
    </>
  )
}

type ShipmentDetail = {
  id: number
  orderId: number
  warehouseName: string
  trackingNumber: string | null
  createdOn: string
  shippingAddress: { addressLine1: string | null; addressLine2: string | null; contactName: string | null; districtName: string | null; stateOrProvinceName: string | null; phone: string | null }
  items: { id: number; productId: number; productName: string; productSku: string | null; quantity: number }[]
}

export function ShipmentDetailPage() {
  const { id } = useParams()
  const query = useQuery({ queryKey: ["shipments", id], queryFn: () => api<ShipmentDetail>(`/api/shipments/${id}`) })
  if (!query.data) return <DialogLoading title={t("Vận đơn")} error={query.error} />
  const s = query.data
  const a = s.shippingAddress
  return (
    <DialogView
      title={t("Vận đơn #{0}", [s.id])}
      description={t("Tạo lúc {0}", [formatDateTime(s.createdOn)])}
      actions={
        <>
          <Button variant="outline" render={<Link to={`/orders/${s.orderId}`} />}>
              {t("Đơn hàng #")}{s.orderId}
            </Button>
        </>
      }
    >
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <Section title={t("Sản phẩm trong vận đơn")}>
          <ul className="divide-y">
            {s.items.map((item) => (
              <li key={item.id} className="flex items-center justify-between gap-3 py-2.5 first:pt-0 last:pb-0 text-sm">
                <span>
                  <Link to={`/products/${item.productId}`} className="font-medium hover:underline">
                    {item.productName}
                  </Link>
                  {item.productSku ? <span className="block text-xs text-muted-foreground">{item.productSku}</span> : null}
                </span>
                <span className="tabular-nums">× {item.quantity}</span>
              </li>
            ))}
          </ul>
        </Section>
        <div className="grid content-start gap-6">
          <Section title={t("Thông tin")}>
            <dl className="grid gap-1.5 text-sm">
              <div className="flex justify-between gap-3"><dt className="text-muted-foreground">{t("Kho xuất")}</dt><dd>{s.warehouseName}</dd></div>
              <div className="flex justify-between gap-3"><dt className="text-muted-foreground">{t("Mã vận đơn")}</dt><dd>{s.trackingNumber ?? "—"}</dd></div>
            </dl>
          </Section>
          <Section title={t("Giao tới")}>
            <div className="grid gap-0.5 text-sm">
              <span className="font-medium">{a?.contactName ?? "—"}</span>
              {a?.phone ? <span>{a.phone}</span> : null}
              <span className="text-muted-foreground">{[a?.addressLine1, a?.addressLine2, a?.districtName, a?.stateOrProvinceName].filter(Boolean).join(", ")}</span>
            </div>
          </Section>
        </div>
      </div>
    </DialogView>
  )
}

type ItemToShip = { productId: number; productName: string; productSku: string | null; orderItemId: number; orderedQuantity: number; shippedQuantity: number; availableQuantity: number; quantityToShip: number }

export function ShipmentCreatePage() {
  const { id: orderId } = useParams()
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const warehouses = useQuery({ queryKey: ["warehouses-list"], queryFn: () => api<Named[]>("/api/warehouses/") })
  const [warehouseId, setWarehouseId] = useState("")
  const [tracking, setTracking] = useState("")
  const [items, setItems] = useState<ItemToShip[]>([])
  useEffect(() => {
    if (!warehouseId && warehouses.data?.length) setWarehouseId(String(warehouses.data[0].id))
  }, [warehouses.data, warehouseId])
  const toShip = useQuery({
    queryKey: ["items-to-ship", orderId, warehouseId],
    queryFn: () => api<{ items: ItemToShip[] }>(`/api/orders/${orderId}/items-to-ship?warehouseId=${warehouseId}`),
    enabled: !!warehouseId,
  })
  useEffect(() => {
    if (toShip.data) setItems(toShip.data.items.map((i) => ({ ...i, quantityToShip: Math.max(0, Math.min(i.quantityToShip, i.availableQuantity)) })))
  }, [toShip.data])

  const total = items.reduce((sum, i) => sum + (i.quantityToShip || 0), 0)
  const create = useMutation({
    mutationFn: () =>
      api("/api/shipments", {
        method: "POST",
        json: { orderId: Number(orderId), warehouseId: Number(warehouseId), trackingNumber: tracking || null, items: items.filter((i) => i.quantityToShip > 0) },
      }),
    onSuccess: () => {
      toast.success(t("Đã tạo vận đơn"))
      queryClient.invalidateQueries({ queryKey: ["order", orderId] })
      queryClient.invalidateQueries({ queryKey: ["shipments"] })
      close()
    },
  })

  return (
    <DialogForm
      title={t("Tạo vận đơn cho đơn #{0}", [orderId])}
      description={t("Chọn kho xuất và số lượng giao lần này. Có thể giao một đơn thành nhiều lần.")}
      onSubmit={(e) => {
        e.preventDefault()
        if (total) create.mutate()
      }}
      submitting={create.isPending}
      submitLabel={t("Tạo vận đơn")}
      submitDisabled={!total}
    >
      <div className="grid gap-6">
        <Section title={t("Kho và mã vận đơn")}>
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t("Kho xuất hàng")} htmlFor="wh">
              <NativeSelect className="w-full" id="wh" value={warehouseId} onChange={(e) => setWarehouseId(e.target.value)}>
                {warehouses.data?.map((w) => (
                  <NativeSelectOption key={w.id} value={w.id}>
                    {w.name}
                  </NativeSelectOption>
                ))}
              </NativeSelect>
            </Field>
            <Field label={t("Mã vận đơn của đơn vị vận chuyển")} htmlFor="tracking">
              <Input id="tracking" value={tracking} onChange={(e) => setTracking(e.target.value)} placeholder={t("Không bắt buộc")} />
            </Field>
          </div>
        </Section>
        {toShip.error ? <ErrorState error={toShip.error} /> : null}
        <DataTable
          caption={t("Sản phẩm cần giao")}
          rows={items}
          isLoading={toShip.isLoading}
          getRowKey={(i) => i.orderItemId}
          empty={<EmptyState title={t("Không còn sản phẩm nào cần giao từ kho này")} />}
          columns={[
            { key: "name", header: t("Sản phẩm"), cell: (i) => <span className="font-medium">{i.productName}</span> },
            { key: "ordered", header: t("Đã đặt"), className: "text-right", cell: (i) => i.orderedQuantity },
            { key: "shipped", header: t("Đã giao"), className: "text-right", cell: (i) => i.shippedQuantity },
            { key: "available", header: t("Tồn kho"), className: "text-right", cell: (i) => i.availableQuantity },
            {
              key: "qty",
              header: t("Giao lần này"),
              cell: (i) => (
                <Input
                  className="w-24"
                  type="number"
                  min={0}
                  max={Math.min(i.orderedQuantity - i.shippedQuantity, i.availableQuantity)}
                  aria-label={t("Số lượng giao {0}", [i.productName])}
                  value={i.quantityToShip}
                  onChange={(e) => setItems(items.map((x) => (x.orderItemId === i.orderItemId ? { ...x, quantityToShip: Math.max(0, Number(e.target.value)) } : x)))}
                />
              ),
            },
          ]}
        />
      </div>
    </DialogForm>
  )
}

/* =====================================================================
 * Create order on behalf of a customer
 * ===================================================================== */

type Customer = { id: number; fullName: string; email: string; phoneNumber: string | null }
type Line = { productId: number; name: string; quantity: number }
type CheckoutItem = { id: number; productId: number; productName: string; productPrice: number; quantity: number }
type Checkout = {
  id: string
  subTotal: number
  discount: number
  taxAmount: number | null
  shippingAmount: number | null
  isProductPriceIncludeTax: boolean
  couponValidationErrorMessage: string | null
  items: CheckoutItem[]
}
type ShippingPrice = { name: string; price: number; description: string | null }
type SavedAddress = { userAddressId: number; contactName: string; phone: string | null; addressLine1: string; districtName: string | null; stateOrProvinceName: string | null; countryName: string }
type NewAddress = { contactName: string; phone: string; addressLine1: string; countryId: string; stateOrProvinceId: number | null; districtId: number | null; city: string; zipCode: string }

const EMPTY_ADDRESS: NewAddress = { contactName: "", phone: "", addressLine1: "", countryId: "VN", stateOrProvinceId: null, districtId: null, city: "", zipCode: "" }

function CustomerSearch({ onPick }: { onPick: (c: Customer) => void }) {
  const [term, setTerm] = useState("")
  const [debounced, setDebounced] = useState("")
  useEffect(() => {
    const timer = setTimeout(() => setDebounced(term.trim()), 250)
    return () => clearTimeout(timer)
  }, [term])
  const results = useQuery({
    queryKey: ["user-quick-search", debounced],
    queryFn: () => api<Customer[]>(`/api/users/quick-search/?name=${encodeURIComponent(debounced)}`),
    enabled: debounced.length > 1,
  })
  return (
    <div className="grid gap-2">
      <InputGroup>
        <InputGroupInput aria-label={t("Tìm khách hàng")} placeholder={t("Tên, email hoặc số điện thoại…")} value={term} onChange={(e) => setTerm(e.target.value)} />
        <InputGroupAddon>
          <SearchIcon />
        </InputGroupAddon>
      </InputGroup>
      {debounced.length > 1 ? (
        <ItemGroup aria-label={t("Kết quả tìm khách hàng")}>
          {results.isLoading ? <p className="text-sm text-muted-foreground">{t("Đang tìm…")}</p> : null}
          {results.data?.length === 0 ? <p className="text-sm text-muted-foreground">{t("Không tìm thấy khách hàng.")}</p> : null}
          {results.data?.map((c) => (
            <Item key={c.id} variant="outline" size="sm" render={<button type="button" onClick={() => onPick(c)} />}>
              <ItemMedia variant="icon">
                <UserRoundIcon />
              </ItemMedia>
              <ItemContent>
                <ItemTitle>{c.fullName}</ItemTitle>
                <ItemDescription>
                  {c.email}
                  {c.phoneNumber ? `, ${c.phoneNumber}` : ""}
                </ItemDescription>
              </ItemContent>
            </Item>
          ))}
        </ItemGroup>
      ) : null}
    </div>
  )
}

export function OrderCreatePage() {
  const money = useMoney()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [customer, setCustomer] = useState<Customer | null>(null)
  const [lines, setLines] = useState<Line[]>([])
  const [coupon, setCoupon] = useState("")
  const [checkout, setCheckout] = useState<Checkout | null>(null)
  const [addressId, setAddressId] = useState<string>("0")
  const [address, setAddress] = useState<NewAddress>(EMPTY_ADDRESS)
  const [shippingOptions, setShippingOptions] = useState<ShippingPrice[]>([])
  const [shippingMethod, setShippingMethod] = useState("")
  const [note, setNote] = useState("")

  const addresses = useQuery({
    queryKey: ["user-addresses", customer?.id],
    queryFn: () => api<{ addresses: SavedAddress[]; defaultShippingAddressId: number }>(`/api/users/${customer!.id}/addresses`),
    enabled: !!customer,
  })
  useEffect(() => {
    if (addresses.data) setAddressId(String(addresses.data.defaultShippingAddressId || addresses.data.addresses[0]?.userAddressId || 0))
  }, [addresses.data])

  const countries = useQuery({ queryKey: ["countries-shipping"], queryFn: () => api<{ id: string; name: string }[]>("/api/countries?shippingEnabled=true") })
  const states = useQuery({
    queryKey: ["states", address.countryId],
    queryFn: () => api<Named[]>(`/api/countries/${address.countryId}/states-provinces`),
    enabled: !!address.countryId,
  })
  const districts = useQuery({
    queryKey: ["districts", address.stateOrProvinceId],
    queryFn: () => api<Named[]>(`/api/states-provinces/${address.stateOrProvinceId}/districts`),
    enabled: !!address.stateOrProvinceId,
  })

  // Any change to the basket invalidates the checkout; it is rebuilt on "Tính phí".
  useEffect(() => {
    setCheckout(null)
    setShippingOptions([])
  }, [lines, coupon, customer])

  const usingNewAddress = addressId === "0"
  const addressReady = usingNewAddress ? !!(address.contactName && address.addressLine1 && address.stateOrProvinceId) : true

  const quote = useMutation({
    mutationFn: async () => {
      const created = await api<Checkout>("/api/checkout/for-customer", {
        method: "POST",
        json: { customerId: customer!.id, couponCode: coupon || null, items: lines.map((l) => ({ productId: l.productId, quantity: l.quantity })) },
      })
      const priced = await api<{ shippingPrices: ShippingPrice[]; selectedShippingMethodName: string; checkoutVm: Checkout }>(
        `/api/checkout/${created.id}/update-tax-and-shipping-prices`,
        {
          method: "POST",
          json: {
            existingShippingAddressId: Number(addressId),
            newShippingAddress: usingNewAddress ? { ...address, countryId: address.countryId, stateOrProvinceId: address.stateOrProvinceId ?? 0 } : null,
            selectedShippingMethodName: shippingMethod || null,
          },
        }
      )
      return { created, priced }
    },
    onSuccess: ({ priced }) => {
      setCheckout(priced.checkoutVm)
      setShippingOptions(priced.shippingPrices)
      setShippingMethod(priced.selectedShippingMethodName ?? priced.shippingPrices[0]?.name ?? "")
      if (!priced.shippingPrices.length) toast.error(t("Không có phương thức vận chuyển nào cho địa chỉ này."))
      if (priced.checkoutVm.couponValidationErrorMessage) toast.error(priced.checkoutVm.couponValidationErrorMessage)
    },
  })

  const place = useMutation({
    mutationFn: () =>
      api<{ id: number }>(`/api/checkout/${checkout!.id}/order`, {
        method: "POST",
        json: {
          shippingMethod,
          shippingAddressId: Number(addressId),
          newAddressForm: usingNewAddress ? { ...address, stateOrProvinceId: address.stateOrProvinceId ?? 0 } : null,
          useShippingAddressAsBillingAddress: true,
          orderNote: note || null,
        },
      }),
    onSuccess: (result) => {
      toast.success(t("Đã tạo đơn hàng #{0}", [result.id]))
      queryClient.invalidateQueries({ queryKey: ["orders"] })
      // Open the new order instead of returning to the list.
      navigate(`/orders/${result.id}`, { replace: true })
    },
    onError: (error) => {
      if (error instanceof ApiError && error.status === 400) toast.error(error.message)
    },
    meta: { silent: true },
  })

  const productLinks: ProductLink[] = useMemo(() => lines.map((l) => ({ id: l.productId, name: l.name, isPublished: true })), [lines])
  const setAddr = (patch: Partial<NewAddress>) => setAddress((a) => ({ ...a, ...patch }))

  return (
    <DialogForm
      title={t("Tạo đơn hàng")}
      description={t("Đặt hàng thay khách, ví dụ đơn qua điện thoại. Đơn được tạo với hình thức thanh toán khi nhận hàng.")}
      onSubmit={(e) => {
        e.preventDefault()
        if (checkout && shippingMethod) place.mutate()
      }}
      submitting={place.isPending}
      submitLabel={t("Tạo đơn hàng")}
      submitDisabled={!checkout || !shippingMethod}
    >
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_24rem]">
        <div className="grid min-w-0 content-start gap-6">
          <Section title={t("1. Khách hàng")}>
            {customer ? (
              <Item variant="outline">
                <ItemContent>
                  <ItemTitle>{customer.fullName}</ItemTitle>
                  <ItemDescription>{customer.email}</ItemDescription>
                </ItemContent>
                <ItemActions>
                  <Button variant="outline" size="sm" onClick={() => setCustomer(null)}>
                    {t("Đổi khách")}
                  </Button>
                </ItemActions>
              </Item>
            ) : (
              <CustomerSearch onPick={setCustomer} />
            )}
          </Section>

          <Section title={t("2. Sản phẩm")}>
            <ProductPicker
              label={t("Thêm sản phẩm vào đơn")}
              value={productLinks}
              onChange={(next) => {
                const added = next.filter((p) => !lines.some((l) => l.productId === p.id))
                const kept = lines.filter((l) => next.some((p) => p.id === l.productId))
                setLines([...kept, ...added.map((p) => ({ productId: p.id, name: p.name, quantity: 1 }))])
              }}
            />
            {lines.length ? (
              <ul className="divide-y rounded-lg border">
                {lines.map((l) => (
                  <li key={l.productId} className="flex items-center justify-between gap-3 px-3 py-2 text-sm">
                    <span className="font-medium">{l.name}</span>
                    <span className="flex items-center gap-1">
                      <Button variant="outline" size="icon-xs" aria-label={t("Bớt {0}", [l.name])} disabled={l.quantity <= 1} onClick={() => setLines(lines.map((x) => (x.productId === l.productId ? { ...x, quantity: x.quantity - 1 } : x)))}>
                        <MinusIcon />
                      </Button>
                      <span className="w-8 text-center tabular-nums">{l.quantity}</span>
                      <Button variant="outline" size="icon-xs" aria-label={t("Thêm {0}", [l.name])} onClick={() => setLines(lines.map((x) => (x.productId === l.productId ? { ...x, quantity: x.quantity + 1 } : x)))}>
                        <PlusIcon />
                      </Button>
                    </span>
                  </li>
                ))}
              </ul>
            ) : null}
            <Field label={t("Mã giảm giá")} htmlFor="coupon">
              <Input id="coupon" className="max-w-xs" value={coupon} onChange={(e) => setCoupon(e.target.value)} placeholder={t("Không bắt buộc")} />
            </Field>
          </Section>

          <Section title={t("3. Địa chỉ giao hàng")}>
            {!customer ? (
              <p className="text-sm text-muted-foreground">{t("Chọn khách hàng trước.")}</p>
            ) : (
              <>
                {addresses.data?.addresses.length ? (
                  <RadioGroup aria-label={t("Chọn địa chỉ")} value={addressId} onValueChange={(value) => setAddressId(String(value))}>
                    {addresses.data.addresses.map((a) => (
                      <FieldLabel key={a.userAddressId} htmlFor={`addr-${a.userAddressId}`}>
                        <UiField orientation="horizontal">
                          <RadioGroupItem value={String(a.userAddressId)} id={`addr-${a.userAddressId}`} />
                          <FieldContent>
                            <FieldTitle>
                              {a.contactName}
                              {a.phone ? `, ${a.phone}` : ""}
                            </FieldTitle>
                            <FieldDescription>{[a.addressLine1, a.districtName, a.stateOrProvinceName, a.countryName].filter(Boolean).join(", ")}</FieldDescription>
                          </FieldContent>
                        </UiField>
                      </FieldLabel>
                    ))}
                    <FieldLabel htmlFor="addr-new">
                      <UiField orientation="horizontal">
                        <RadioGroupItem value="0" id="addr-new" />
                        <FieldContent>
                          <FieldTitle>{t("Giao tới địa chỉ khác")}</FieldTitle>
                        </FieldContent>
                      </UiField>
                    </FieldLabel>
                  </RadioGroup>
                ) : null}
                {usingNewAddress ? (
                  <div className="grid gap-4 sm:grid-cols-2">
                    <Field label={t("Người nhận")} htmlFor="a-name" required>
                      <Input id="a-name" value={address.contactName} onChange={(e) => setAddr({ contactName: e.target.value })} />
                    </Field>
                    <Field label={t("Điện thoại")} htmlFor="a-phone">
                      <Input id="a-phone" type="tel" value={address.phone} onChange={(e) => setAddr({ phone: e.target.value })} />
                    </Field>
                    <Field label={t("Địa chỉ")} htmlFor="a-line" required className="sm:col-span-2">
                      <Input id="a-line" value={address.addressLine1} onChange={(e) => setAddr({ addressLine1: e.target.value })} />
                    </Field>
                    <Field label={t("Quốc gia")} htmlFor="a-country">
                      <NativeSelect className="w-full" id="a-country" value={address.countryId} onChange={(e) => setAddr({ countryId: e.target.value, stateOrProvinceId: null, districtId: null })}>
                        {countries.data?.map((c) => (
                          <NativeSelectOption key={c.id} value={c.id}>
                            {c.name}
                          </NativeSelectOption>
                        ))}
                      </NativeSelect>
                    </Field>
                    <Field label={t("Tỉnh / thành")} htmlFor="a-state" required>
                      <NativeSelect className="w-full" id="a-state" value={address.stateOrProvinceId ?? ""} onChange={(e) => setAddr({ stateOrProvinceId: e.target.value ? Number(e.target.value) : null, districtId: null })}>
                        <NativeSelectOption value="">{t("— Chọn —")}</NativeSelectOption>
                        {states.data?.map((s) => (
                          <NativeSelectOption key={s.id} value={s.id}>
                            {s.name}
                          </NativeSelectOption>
                        ))}
                      </NativeSelect>
                    </Field>
                    <Field label={t("Quận / huyện")} htmlFor="a-district">
                      <NativeSelect className="w-full" id="a-district" value={address.districtId ?? ""} onChange={(e) => setAddr({ districtId: e.target.value ? Number(e.target.value) : null })}>
                        <NativeSelectOption value="">{t("— Chọn —")}</NativeSelectOption>
                        {districts.data?.map((d) => (
                          <NativeSelectOption key={d.id} value={d.id}>
                            {d.name}
                          </NativeSelectOption>
                        ))}
                      </NativeSelect>
                    </Field>
                  </div>
                ) : null}
              </>
            )}
          </Section>
        </div>

        <div className="grid content-start gap-6">
          <Section title={t("4. Tạm tính và vận chuyển")}>
            <Button variant="outline" disabled={!customer || !lines.length || !addressReady || quote.isPending} onClick={() => quote.mutate()}>
              {quote.isPending ? t("Đang tính…") : checkout ? t("Tính lại") : t("Tính tiền và phí vận chuyển")}
            </Button>
            {checkout ? (
              <>
                <ul className="divide-y text-sm">
                  {checkout.items.map((i) => (
                    <li key={i.id} className="flex justify-between gap-2 py-1.5">
                      <span>
                        {i.productName} × {i.quantity}
                      </span>
                      <span className="tabular-nums">{money(i.productPrice * i.quantity)}</span>
                    </li>
                  ))}
                </ul>
                {shippingOptions.length ? (
                  <Field label={t("Phương thức vận chuyển")} htmlFor="ship">
                    <NativeSelect className="w-full" id="ship" value={shippingMethod} onChange={(e) => setShippingMethod(e.target.value)}>
                      {shippingOptions.map((o) => (
                        <NativeSelectOption key={o.name} value={o.name}>
                          {o.name} ({money(o.price)})
                        </NativeSelectOption>
                      ))}
                    </NativeSelect>
                  </Field>
                ) : null}
                <dl className="grid gap-1 border-t pt-3 text-sm">
                  <div className="flex justify-between"><dt className="text-muted-foreground">{t("Tạm tính")}</dt><dd className="tabular-nums">{money(checkout.subTotal)}</dd></div>
                  {checkout.discount ? <div className="flex justify-between"><dt className="text-muted-foreground">{t("Giảm giá")}</dt><dd className="tabular-nums">−{money(checkout.discount)}</dd></div> : null}
                  <div className="flex justify-between"><dt className="text-muted-foreground">{t("Vận chuyển")}</dt><dd className="tabular-nums">{money(shippingOptions.find((o) => o.name === shippingMethod)?.price ?? checkout.shippingAmount ?? 0)}</dd></div>
                  {checkout.taxAmount ? (
                    <div className="flex justify-between">
                      <dt className="text-muted-foreground">{t("Thuế")}{checkout.isProductPriceIncludeTax ? t(" (đã gồm trong giá)") : ""}</dt>
                      <dd className="tabular-nums">{money(checkout.taxAmount)}</dd>
                    </div>
                  ) : null}
                  <div className="mt-1 flex justify-between border-t pt-2 font-semibold">
                    <dt>{t("Tổng cộng")}</dt>
                    <dd className="tabular-nums">
                      {money(
                        checkout.subTotal -
                          checkout.discount +
                          (shippingOptions.find((o) => o.name === shippingMethod)?.price ?? checkout.shippingAmount ?? 0) +
                          (checkout.isProductPriceIncludeTax ? 0 : checkout.taxAmount ?? 0)
                      )}
                    </dd>
                  </div>
                </dl>
                <Field label={t("Ghi chú đơn hàng")} htmlFor="note">
                  <Textarea id="note" rows={2} value={note} onChange={(e) => setNote(e.target.value)} />
                </Field>
              </>
            ) : (
              <p className="text-sm text-muted-foreground">{t("Chọn khách, sản phẩm và địa chỉ rồi bấm tính tiền để xem phí vận chuyển.")}</p>
            )}
          </Section>
        </div>
      </div>
    </DialogForm>
  )
}

/* =====================================================================
 * Cart rules (discounts / coupons)
 * ===================================================================== */

type CartRuleRow = { id: number; name: string; startOn: string | null; endOn: string | null; isActive: boolean }

export function CartRuleListPage() {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [page, setPage] = useState(1)
  const [sort, setSort] = useUrlSort(undefined, () => setPage(1))
  const pageSize = usePageSize()
  const query = useQuery({ queryKey: ["cart-rules", page, pageSize, sort], queryFn: () => fetchGrid<CartRuleRow>("/api/cart-rules/grid", { page, pageSize, sort }), placeholderData: keepPreviousData })
  const remove = useMutation({
    mutationFn: (r: CartRuleRow) => api(`/api/cart-rules/${r.id}`, { method: "DELETE" }),
    onSuccess: (_, r) => {
      toast.success(t("Đã xoá “{0}”", [r.name]))
      queryClient.invalidateQueries({ queryKey: ["cart-rules"] })
    },
  })
  return (
    <>
      <PageHeader
        title={t("Khuyến mãi và mã giảm giá")}
        description={t("Giảm giá theo đơn hàng hoặc theo sản phẩm, có thể yêu cầu nhập mã.")}
        actions={
          <>
            <Button variant="outline" render={<Link to="/cart-rule-usages" />}>
              {t("Lịch sử dùng mã")}
            </Button>
            <Button render={<Link to="/cart-rules/new" />}>
              <PlusIcon aria-hidden /> {t("Thêm khuyến mãi")}
            </Button>
          </>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Khuyến mãi")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={t("Chưa có khuyến mãi nào")} action={<Button render={<Link to="/cart-rules/new" />}>{t("Thêm khuyến mãi")}</Button>} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            { key: "name", sortKey: "Name", header: t("Tên"), cell: (r) => <Link className="font-medium hover:underline" to={`/cart-rules/${r.id}`}>{r.name}</Link> },
            { key: "start", sortKey: "StartOn", header: t("Bắt đầu"), className: "text-muted-foreground", cell: (r) => formatDateTime(r.startOn) },
            { key: "end", sortKey: "EndOn", header: t("Kết thúc"), className: "text-muted-foreground", cell: (r) => formatDateTime(r.endOn) },
            { key: "active", sortKey: "IsActive", header: t("Trạng thái"), cell: (r) => (r.isActive ? <Badge>{t("Đang chạy")}</Badge> : <Badge variant="outline">{t("Tắt")}</Badge>) },
            {
              key: "actions",
              header: <span className="sr-only">{t("Thao tác")}</span>,
              className: "w-24 text-right",
              cell: (r) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={t("Sửa {0}", [r.name])} onClick={() => navigate(`/cart-rules/${r.id}`)}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={t("Xoá {0}", [r.name])} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={t("Xoá “{0}”?", [r.name])}
                    description={t("Mã giảm giá của khuyến mãi này sẽ không dùng được nữa.")}
                    confirmLabel={t("Xoá")}
                    onConfirm={() => remove.mutateAsync(r)}
                  />
                </div>
              ),
            },
          ]}
        />
      )}
    </>
  )
}

type CartRuleForm = {
  id: number
  name: string
  description: string | null
  isActive: boolean
  startOn: string | null
  endOn: string | null
  isCouponRequired: boolean
  couponCode: string | null
  ruleToApply: string
  discountAmount: number
  maxDiscountAmount: number | null
  discountStep: number | null
  usageLimitPerCoupon: number | null
  usageLimitPerCustomer: number | null
  products: ProductLink[]
}

const EMPTY_RULE: CartRuleForm = {
  id: 0,
  name: "",
  description: "",
  isActive: true,
  startOn: null,
  endOn: null,
  isCouponRequired: true,
  couponCode: "",
  ruleToApply: "cart_fixed",
  discountAmount: 0,
  maxDiscountAmount: null,
  discountStep: null,
  usageLimitPerCoupon: null,
  usageLimitPerCustomer: null,
  products: [],
}

const intOrNull = (v: string) => (v === "" ? null : Number(v))

export function CartRuleFormPage() {
  const { id } = useParams()
  const isNew = !id || id === "new"
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const detail = useQuery({ queryKey: ["cart-rules", "detail", id], queryFn: () => api<CartRuleForm>(`/api/cart-rules/${id}`), enabled: !isNew })
  const [form, setForm] = useState<CartRuleForm>(EMPTY_RULE)
  const [errors, setErrors] = useState<Record<string, string>>({})
  useEffect(() => {
    if (detail.data) setForm({ ...EMPTY_RULE, ...detail.data })
  }, [detail.data])
  const set = <K extends keyof CartRuleForm>(key: K, value: CartRuleForm[K]) => setForm((f) => ({ ...f, [key]: value }))

  const save = useMutation({
    mutationFn: () => (isNew ? api("/api/cart-rules", { method: "POST", json: form }) : api(`/api/cart-rules/${id}`, { method: "PUT", json: form })),
    onSuccess: () => {
      toast.success(isNew ? t("Đã thêm “{0}”", [form.name]) : t("Đã lưu “{0}”", [form.name]))
      queryClient.invalidateQueries({ queryKey: ["cart-rules"] })
      close()
    },
  })

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = t("Nhập tên khuyến mãi.")
    if (form.isCouponRequired && !form.couponCode?.trim()) next.couponCode = t("Nhập mã giảm giá.")
    if (!(form.discountAmount > 0)) next.discountAmount = t("Mức giảm phải lớn hơn 0.")
    if (form.ruleToApply === "by_percent" && form.discountAmount > 100) next.discountAmount = t("Phần trăm giảm tối đa là 100.")
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }
  if (!isNew && !detail.data) return <DialogLoading title={t("Sửa khuyến mãi")} error={detail.error} />
  const percent = form.ruleToApply === "by_percent"

  return (
    <DialogForm
      title={isNew ? t("Thêm khuyến mãi") : form.name}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? t("Thêm") : t("Lưu thay đổi")}
    >
      <div className="grid gap-6 xl:grid-cols-2">
        <Section title={t("Thông tin")}>
          <Field label={t("Tên khuyến mãi")} htmlFor="cr-name" required error={errors.name}>
            <Input id="cr-name" value={form.name} onChange={(e) => set("name", e.target.value)} />
          </Field>
          <Field label={t("Mô tả")} htmlFor="cr-desc">
            <Textarea id="cr-desc" rows={2} value={form.description ?? ""} onChange={(e) => set("description", e.target.value)} />
          </Field>
          <SwitchField id="cr-active" label={t("Đang chạy")} checked={form.isActive} onCheckedChange={(v) => set("isActive", v)} />
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label={t("Bắt đầu")} htmlFor="cr-start">
              <Input id="cr-start" type="datetime-local" value={toLocalInput(form.startOn)} onChange={(e) => set("startOn", fromLocalInput(e.target.value))} />
            </Field>
            <Field label={t("Kết thúc")} htmlFor="cr-end">
              <Input id="cr-end" type="datetime-local" value={toLocalInput(form.endOn)} onChange={(e) => set("endOn", fromLocalInput(e.target.value))} />
            </Field>
          </div>
        </Section>
        <Section title={t("Mã giảm giá")}>
          <SwitchField id="cr-coupon" label={t("Yêu cầu nhập mã")} description={t("Tắt để giảm giá tự động cho mọi đơn đủ điều kiện.")} checked={form.isCouponRequired} onCheckedChange={(v) => set("isCouponRequired", v)} />
          {form.isCouponRequired ? (
            <>
              <Field label={t("Mã")} htmlFor="cr-code" required error={errors.couponCode}>
                <Input id="cr-code" className="font-mono uppercase" value={form.couponCode ?? ""} onChange={(e) => set("couponCode", e.target.value.toUpperCase())} />
              </Field>
              <div className="grid gap-4 sm:grid-cols-2">
                <Field label={t("Số lần dùng tối đa của mã")} htmlFor="cr-limit" hint={t("Để trống nếu không giới hạn.")}>
                  <Input id="cr-limit" type="number" min={0} value={form.usageLimitPerCoupon ?? ""} onChange={(e) => set("usageLimitPerCoupon", intOrNull(e.target.value))} />
                </Field>
                <Field label={t("Số lần mỗi khách")} htmlFor="cr-limit-c" hint={t("Để trống nếu không giới hạn.")}>
                  <Input id="cr-limit-c" type="number" min={0} value={form.usageLimitPerCustomer ?? ""} onChange={(e) => set("usageLimitPerCustomer", intOrNull(e.target.value))} />
                </Field>
              </div>
            </>
          ) : null}
        </Section>
        <Section title={t("Mức giảm")} className="xl:col-span-2">
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <Field label={t("Kiểu giảm giá")} htmlFor="cr-rule">
              <NativeSelect className="w-full" id="cr-rule" value={form.ruleToApply} onChange={(e) => set("ruleToApply", e.target.value)}>
                <NativeSelectOption value="cart_fixed">{t("Giảm số tiền cố định cho cả đơn")}</NativeSelectOption>
                <NativeSelectOption value="by_percent">{t("Giảm % giá sản phẩm")}</NativeSelectOption>
              </NativeSelect>
            </Field>
            <Field label={percent ? t("Phần trăm giảm (%)") : t("Số tiền giảm")} htmlFor="cr-amount" required error={errors.discountAmount}>
              <Input id="cr-amount" type="number" min={0} step="any" value={form.discountAmount} onChange={(e) => set("discountAmount", Number(e.target.value))} />
            </Field>
            {percent ? (
              <Field label={t("Giảm tối đa")} htmlFor="cr-max" hint={t("Để trống nếu không giới hạn.")}>
                <Input id="cr-max" type="number" min={0} step="any" value={form.maxDiscountAmount ?? ""} onChange={(e) => set("maxDiscountAmount", intOrNull(e.target.value))} />
              </Field>
            ) : null}
          </div>
          {percent ? (
            <Field label={t("Áp dụng cho sản phẩm")} hint={t("Để trống để áp dụng cho mọi sản phẩm.")}>
              <ProductPicker label={t("Tìm sản phẩm áp dụng khuyến mãi")} value={form.products} onChange={(v) => set("products", v)} />
            </Field>
          ) : null}
        </Section>
      </div>
    </DialogForm>
  )
}

type UsageRow = { id: number; cartRuleId: number; cartRuleName: string; userId: number; fullName: string; couponCode: string | null; orderId: number; createdOn: string }

export function CartRuleUsagePage() {
  const [page, setPage] = useState(1)
  const [term, setTerm] = useState("")
  const [search, setSearch] = useState("")
  const [sort, setSort] = useUrlSort({ predicate: "CreatedOn", reverse: true }, () => setPage(1))
  const pageSize = usePageSize()
  const query = useQuery({
    queryKey: ["cart-rule-usages", page, pageSize, sort, search],
    queryFn: () => fetchGrid<UsageRow>("/api/cart-rule-usages/grid", { page, pageSize, search: { CouponCode: search }, sort }),
    placeholderData: keepPreviousData,
  })
  return (
    <>
      <PageHeader
        title={t("Lịch sử dùng mã")}
        description={t("Mỗi lần khách dùng khuyến mãi khi đặt hàng.")}
        actions={
          <Button variant="outline" render={<Link to="/cart-rules" />}>
            <ArrowLeftIcon aria-hidden /> {t("Khuyến mãi")}
          </Button>
        }
      />
      <form
        className="mb-4 flex flex-wrap items-center gap-2"
        role="search"
        onSubmit={(e) => {
          e.preventDefault()
          setPage(1)
          setSearch(term.trim())
        }}
      >
        <Input aria-label={t("Tìm theo mã")} placeholder={t("Mã giảm giá…")} className="max-w-xs" value={term} onChange={(e) => setTerm(e.target.value)} />
        <Button type="submit" variant="secondary">
          {t("Tìm")}
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption={t("Lịch sử dùng mã")}
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={t("Chưa có lượt dùng nào")} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            { key: "rule", sortKey: "CartRule.Name", header: t("Khuyến mãi"), cell: (r) => <Link className="hover:underline" to={`/cart-rules/${r.cartRuleId}`}>{r.cartRuleName}</Link> },
            { key: "code", sortKey: "Coupon.Code", header: t("Mã"), className: "font-mono", cell: (r) => r.couponCode ?? "—" },
            { key: "user", sortKey: "User.FullName", header: t("Khách hàng"), cell: (r) => <Link className="hover:underline" to={`/customers/${r.userId}`}>{r.fullName}</Link> },
            { key: "order", sortKey: "OrderId", header: t("Đơn hàng"), cell: (r) => <Link className="text-primary hover:underline" to={`/orders/${r.orderId}`}>#{r.orderId}</Link> },
            { key: "created", sortKey: "CreatedOn", header: t("Thời gian"), className: "text-right text-muted-foreground", cell: (r) => formatDateTime(r.createdOn) },
          ]}
        />
      )}
    </>
  )
}
