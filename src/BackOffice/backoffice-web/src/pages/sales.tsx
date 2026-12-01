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
      <PageHeader title="Vận đơn" description="Các lần xuất hàng từ kho cho đơn hàng. Tạo vận đơn từ trang chi tiết đơn hàng." />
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
          <InputGroupInput aria-label="Tìm vận đơn" placeholder="Mã đơn hàng hoặc mã vận đơn…" value={term} onChange={(e) => setTerm(e.target.value)} />
          <InputGroupAddon>
            <SearchIcon />
          </InputGroupAddon>
        </InputGroup>
        <Button type="submit" variant="secondary">
          Tìm
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Vận đơn"
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title={search ? "Không có vận đơn phù hợp" : "Chưa có vận đơn nào"} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            { key: "id", sortKey: "Id", header: "Vận đơn", cell: (r) => <Link className="font-medium text-primary hover:underline" to={`/shipments/${r.id}`}>#{r.id}</Link> },
            { key: "order", sortKey: "OrderId", header: "Đơn hàng", cell: (r) => <Link className="hover:underline" to={`/orders/${r.orderId}`}>#{r.orderId}</Link> },
            { key: "tracking", sortKey: "TrackingNumber", header: "Mã vận đơn", cell: (r) => r.trackingNumber ?? <span className="text-muted-foreground">—</span> },
            { key: "warehouse", sortKey: "Warehouse.Name", header: "Kho", cell: (r) => r.warehouseName },
            { key: "created", sortKey: "CreatedOn", header: "Tạo lúc", className: "text-right text-muted-foreground", cell: (r) => formatDateTime(r.createdOn) },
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
  if (!query.data) return <DialogLoading title="Vận đơn" error={query.error} />
  const s = query.data
  const a = s.shippingAddress
  return (
    <DialogView
      title={`Vận đơn #${s.id}`}
      description={`Tạo lúc ${formatDateTime(s.createdOn)}`}
      actions={
        <>
          <Button variant="outline" render={<Link to={`/orders/${s.orderId}`} />}>
              Đơn hàng #{s.orderId}
            </Button>
        </>
      }
    >
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <Section title="Sản phẩm trong vận đơn">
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
          <Section title="Thông tin">
            <dl className="grid gap-1.5 text-sm">
              <div className="flex justify-between gap-3"><dt className="text-muted-foreground">Kho xuất</dt><dd>{s.warehouseName}</dd></div>
              <div className="flex justify-between gap-3"><dt className="text-muted-foreground">Mã vận đơn</dt><dd>{s.trackingNumber ?? "—"}</dd></div>
            </dl>
          </Section>
          <Section title="Giao tới">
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
      toast.success("Đã tạo vận đơn")
      queryClient.invalidateQueries({ queryKey: ["order", orderId] })
      queryClient.invalidateQueries({ queryKey: ["shipments"] })
      close()
    },
  })

  return (
    <DialogForm
      title={`Tạo vận đơn cho đơn #${orderId}`}
      description="Chọn kho xuất và số lượng giao lần này. Có thể giao một đơn thành nhiều lần."
      onSubmit={(e) => {
        e.preventDefault()
        if (total) create.mutate()
      }}
      submitting={create.isPending}
      submitLabel="Tạo vận đơn"
      submitDisabled={!total}
    >
      <div className="grid gap-6">
        <Section title="Kho và mã vận đơn">
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Kho xuất hàng" htmlFor="wh">
              <NativeSelect className="w-full" id="wh" value={warehouseId} onChange={(e) => setWarehouseId(e.target.value)}>
                {warehouses.data?.map((w) => (
                  <NativeSelectOption key={w.id} value={w.id}>
                    {w.name}
                  </NativeSelectOption>
                ))}
              </NativeSelect>
            </Field>
            <Field label="Mã vận đơn của đơn vị vận chuyển" htmlFor="tracking">
              <Input id="tracking" value={tracking} onChange={(e) => setTracking(e.target.value)} placeholder="Không bắt buộc" />
            </Field>
          </div>
        </Section>
        {toShip.error ? <ErrorState error={toShip.error} /> : null}
        <DataTable
          caption="Sản phẩm cần giao"
          rows={items}
          isLoading={toShip.isLoading}
          getRowKey={(i) => i.orderItemId}
          empty={<EmptyState title="Không còn sản phẩm nào cần giao từ kho này" />}
          columns={[
            { key: "name", header: "Sản phẩm", cell: (i) => <span className="font-medium">{i.productName}</span> },
            { key: "ordered", header: "Đã đặt", className: "text-right", cell: (i) => i.orderedQuantity },
            { key: "shipped", header: "Đã giao", className: "text-right", cell: (i) => i.shippedQuantity },
            { key: "available", header: "Tồn kho", className: "text-right", cell: (i) => i.availableQuantity },
            {
              key: "qty",
              header: "Giao lần này",
              cell: (i) => (
                <Input
                  className="w-24"
                  type="number"
                  min={0}
                  max={Math.min(i.orderedQuantity - i.shippedQuantity, i.availableQuantity)}
                  aria-label={`Số lượng giao ${i.productName}`}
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
    const t = setTimeout(() => setDebounced(term.trim()), 250)
    return () => clearTimeout(t)
  }, [term])
  const results = useQuery({
    queryKey: ["user-quick-search", debounced],
    queryFn: () => api<Customer[]>(`/api/users/quick-search/?name=${encodeURIComponent(debounced)}`),
    enabled: debounced.length > 1,
  })
  return (
    <div className="grid gap-2">
      <InputGroup>
        <InputGroupInput aria-label="Tìm khách hàng" placeholder="Tên, email hoặc số điện thoại…" value={term} onChange={(e) => setTerm(e.target.value)} />
        <InputGroupAddon>
          <SearchIcon />
        </InputGroupAddon>
      </InputGroup>
      {debounced.length > 1 ? (
        <ItemGroup aria-label="Kết quả tìm khách hàng">
          {results.isLoading ? <p className="text-sm text-muted-foreground">Đang tìm…</p> : null}
          {results.data?.length === 0 ? <p className="text-sm text-muted-foreground">Không tìm thấy khách hàng.</p> : null}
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
      if (!priced.shippingPrices.length) toast.error("Không có phương thức vận chuyển nào cho địa chỉ này.")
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
      toast.success(`Đã tạo đơn hàng #${result.id}`)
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
      title="Tạo đơn hàng"
      description="Đặt hàng thay khách, ví dụ đơn qua điện thoại. Đơn được tạo với hình thức thanh toán khi nhận hàng."
      onSubmit={(e) => {
        e.preventDefault()
        if (checkout && shippingMethod) place.mutate()
      }}
      submitting={place.isPending}
      submitLabel="Tạo đơn hàng"
      submitDisabled={!checkout || !shippingMethod}
    >
      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_24rem]">
        <div className="grid min-w-0 content-start gap-6">
          <Section title="1. Khách hàng">
            {customer ? (
              <Item variant="outline">
                <ItemContent>
                  <ItemTitle>{customer.fullName}</ItemTitle>
                  <ItemDescription>{customer.email}</ItemDescription>
                </ItemContent>
                <ItemActions>
                  <Button variant="outline" size="sm" onClick={() => setCustomer(null)}>
                    Đổi khách
                  </Button>
                </ItemActions>
              </Item>
            ) : (
              <CustomerSearch onPick={setCustomer} />
            )}
          </Section>

          <Section title="2. Sản phẩm">
            <ProductPicker
              label="Thêm sản phẩm vào đơn"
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
                      <Button variant="outline" size="icon-xs" aria-label={`Bớt ${l.name}`} disabled={l.quantity <= 1} onClick={() => setLines(lines.map((x) => (x.productId === l.productId ? { ...x, quantity: x.quantity - 1 } : x)))}>
                        <MinusIcon />
                      </Button>
                      <span className="w-8 text-center tabular-nums">{l.quantity}</span>
                      <Button variant="outline" size="icon-xs" aria-label={`Thêm ${l.name}`} onClick={() => setLines(lines.map((x) => (x.productId === l.productId ? { ...x, quantity: x.quantity + 1 } : x)))}>
                        <PlusIcon />
                      </Button>
                    </span>
                  </li>
                ))}
              </ul>
            ) : null}
            <Field label="Mã giảm giá" htmlFor="coupon">
              <Input id="coupon" className="max-w-xs" value={coupon} onChange={(e) => setCoupon(e.target.value)} placeholder="Không bắt buộc" />
            </Field>
          </Section>

          <Section title="3. Địa chỉ giao hàng">
            {!customer ? (
              <p className="text-sm text-muted-foreground">Chọn khách hàng trước.</p>
            ) : (
              <>
                {addresses.data?.addresses.length ? (
                  <RadioGroup aria-label="Chọn địa chỉ" value={addressId} onValueChange={(value) => setAddressId(String(value))}>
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
                          <FieldTitle>Giao tới địa chỉ khác</FieldTitle>
                        </FieldContent>
                      </UiField>
                    </FieldLabel>
                  </RadioGroup>
                ) : null}
                {usingNewAddress ? (
                  <div className="grid gap-4 sm:grid-cols-2">
                    <Field label="Người nhận" htmlFor="a-name" required>
                      <Input id="a-name" value={address.contactName} onChange={(e) => setAddr({ contactName: e.target.value })} />
                    </Field>
                    <Field label="Điện thoại" htmlFor="a-phone">
                      <Input id="a-phone" type="tel" value={address.phone} onChange={(e) => setAddr({ phone: e.target.value })} />
                    </Field>
                    <Field label="Địa chỉ" htmlFor="a-line" required className="sm:col-span-2">
                      <Input id="a-line" value={address.addressLine1} onChange={(e) => setAddr({ addressLine1: e.target.value })} />
                    </Field>
                    <Field label="Quốc gia" htmlFor="a-country">
                      <NativeSelect className="w-full" id="a-country" value={address.countryId} onChange={(e) => setAddr({ countryId: e.target.value, stateOrProvinceId: null, districtId: null })}>
                        {countries.data?.map((c) => (
                          <NativeSelectOption key={c.id} value={c.id}>
                            {c.name}
                          </NativeSelectOption>
                        ))}
                      </NativeSelect>
                    </Field>
                    <Field label="Tỉnh / thành" htmlFor="a-state" required>
                      <NativeSelect className="w-full" id="a-state" value={address.stateOrProvinceId ?? ""} onChange={(e) => setAddr({ stateOrProvinceId: e.target.value ? Number(e.target.value) : null, districtId: null })}>
                        <NativeSelectOption value="">— Chọn —</NativeSelectOption>
                        {states.data?.map((s) => (
                          <NativeSelectOption key={s.id} value={s.id}>
                            {s.name}
                          </NativeSelectOption>
                        ))}
                      </NativeSelect>
                    </Field>
                    <Field label="Quận / huyện" htmlFor="a-district">
                      <NativeSelect className="w-full" id="a-district" value={address.districtId ?? ""} onChange={(e) => setAddr({ districtId: e.target.value ? Number(e.target.value) : null })}>
                        <NativeSelectOption value="">— Chọn —</NativeSelectOption>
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
          <Section title="4. Tạm tính và vận chuyển">
            <Button variant="outline" disabled={!customer || !lines.length || !addressReady || quote.isPending} onClick={() => quote.mutate()}>
              {quote.isPending ? "Đang tính…" : checkout ? "Tính lại" : "Tính tiền và phí vận chuyển"}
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
                  <Field label="Phương thức vận chuyển" htmlFor="ship">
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
                  <div className="flex justify-between"><dt className="text-muted-foreground">Tạm tính</dt><dd className="tabular-nums">{money(checkout.subTotal)}</dd></div>
                  {checkout.discount ? <div className="flex justify-between"><dt className="text-muted-foreground">Giảm giá</dt><dd className="tabular-nums">−{money(checkout.discount)}</dd></div> : null}
                  <div className="flex justify-between"><dt className="text-muted-foreground">Vận chuyển</dt><dd className="tabular-nums">{money(shippingOptions.find((o) => o.name === shippingMethod)?.price ?? checkout.shippingAmount ?? 0)}</dd></div>
                  {checkout.taxAmount ? (
                    <div className="flex justify-between">
                      <dt className="text-muted-foreground">Thuế{checkout.isProductPriceIncludeTax ? " (đã gồm trong giá)" : ""}</dt>
                      <dd className="tabular-nums">{money(checkout.taxAmount)}</dd>
                    </div>
                  ) : null}
                  <div className="mt-1 flex justify-between border-t pt-2 font-semibold">
                    <dt>Tổng cộng</dt>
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
                <Field label="Ghi chú đơn hàng" htmlFor="note">
                  <Textarea id="note" rows={2} value={note} onChange={(e) => setNote(e.target.value)} />
                </Field>
              </>
            ) : (
              <p className="text-sm text-muted-foreground">Chọn khách, sản phẩm và địa chỉ rồi bấm tính tiền để xem phí vận chuyển.</p>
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
      toast.success(`Đã xoá “${r.name}”`)
      queryClient.invalidateQueries({ queryKey: ["cart-rules"] })
    },
  })
  return (
    <>
      <PageHeader
        title="Khuyến mãi và mã giảm giá"
        description="Giảm giá theo đơn hàng hoặc theo sản phẩm, có thể yêu cầu nhập mã."
        actions={
          <>
            <Button variant="outline" render={<Link to="/cart-rule-usages" />}>
              Lịch sử dùng mã
            </Button>
            <Button render={<Link to="/cart-rules/new" />}>
              <PlusIcon aria-hidden /> Thêm khuyến mãi
            </Button>
          </>
        }
      />
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Khuyến mãi"
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title="Chưa có khuyến mãi nào" action={<Button render={<Link to="/cart-rules/new" />}>Thêm khuyến mãi</Button>} />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            { key: "name", sortKey: "Name", header: "Tên", cell: (r) => <Link className="font-medium hover:underline" to={`/cart-rules/${r.id}`}>{r.name}</Link> },
            { key: "start", sortKey: "StartOn", header: "Bắt đầu", className: "text-muted-foreground", cell: (r) => formatDateTime(r.startOn) },
            { key: "end", sortKey: "EndOn", header: "Kết thúc", className: "text-muted-foreground", cell: (r) => formatDateTime(r.endOn) },
            { key: "active", sortKey: "IsActive", header: "Trạng thái", cell: (r) => (r.isActive ? <Badge>Đang chạy</Badge> : <Badge variant="outline">Tắt</Badge>) },
            {
              key: "actions",
              header: <span className="sr-only">Thao tác</span>,
              className: "w-24 text-right",
              cell: (r) => (
                <div className="flex justify-end gap-1">
                  <Button variant="ghost" size="icon-sm" aria-label={`Sửa ${r.name}`} onClick={() => navigate(`/cart-rules/${r.id}`)}>
                    <PencilIcon />
                  </Button>
                  <ConfirmAction
                    trigger={
                      <Button variant="ghost" size="icon-sm" aria-label={`Xoá ${r.name}`} className="text-destructive hover:text-destructive">
                        <Trash2Icon />
                      </Button>
                    }
                    title={`Xoá “${r.name}”?`}
                    description="Mã giảm giá của khuyến mãi này sẽ không dùng được nữa."
                    confirmLabel="Xoá"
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
      toast.success(isNew ? `Đã thêm “${form.name}”` : `Đã lưu “${form.name}”`)
      queryClient.invalidateQueries({ queryKey: ["cart-rules"] })
      close()
    },
  })

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const next: Record<string, string> = {}
    if (!form.name.trim()) next.name = "Nhập tên khuyến mãi."
    if (form.isCouponRequired && !form.couponCode?.trim()) next.couponCode = "Nhập mã giảm giá."
    if (!(form.discountAmount > 0)) next.discountAmount = "Mức giảm phải lớn hơn 0."
    if (form.ruleToApply === "by_percent" && form.discountAmount > 100) next.discountAmount = "Phần trăm giảm tối đa là 100."
    setErrors(next)
    if (!Object.keys(next).length) save.mutate()
  }
  if (!isNew && !detail.data) return <DialogLoading title="Sửa khuyến mãi" error={detail.error} />
  const percent = form.ruleToApply === "by_percent"

  return (
    <DialogForm
      title={isNew ? "Thêm khuyến mãi" : form.name}
      onSubmit={submit}
      submitting={save.isPending}
      submitLabel={isNew ? "Thêm" : "Lưu thay đổi"}
    >
      <div className="grid gap-6 xl:grid-cols-2">
        <Section title="Thông tin">
          <Field label="Tên khuyến mãi" htmlFor="cr-name" required error={errors.name}>
            <Input id="cr-name" value={form.name} onChange={(e) => set("name", e.target.value)} />
          </Field>
          <Field label="Mô tả" htmlFor="cr-desc">
            <Textarea id="cr-desc" rows={2} value={form.description ?? ""} onChange={(e) => set("description", e.target.value)} />
          </Field>
          <SwitchField id="cr-active" label="Đang chạy" checked={form.isActive} onCheckedChange={(v) => set("isActive", v)} />
          <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Bắt đầu" htmlFor="cr-start">
              <Input id="cr-start" type="datetime-local" value={toLocalInput(form.startOn)} onChange={(e) => set("startOn", fromLocalInput(e.target.value))} />
            </Field>
            <Field label="Kết thúc" htmlFor="cr-end">
              <Input id="cr-end" type="datetime-local" value={toLocalInput(form.endOn)} onChange={(e) => set("endOn", fromLocalInput(e.target.value))} />
            </Field>
          </div>
        </Section>
        <Section title="Mã giảm giá">
          <SwitchField id="cr-coupon" label="Yêu cầu nhập mã" description="Tắt để giảm giá tự động cho mọi đơn đủ điều kiện." checked={form.isCouponRequired} onCheckedChange={(v) => set("isCouponRequired", v)} />
          {form.isCouponRequired ? (
            <>
              <Field label="Mã" htmlFor="cr-code" required error={errors.couponCode}>
                <Input id="cr-code" className="font-mono uppercase" value={form.couponCode ?? ""} onChange={(e) => set("couponCode", e.target.value.toUpperCase())} />
              </Field>
              <div className="grid gap-4 sm:grid-cols-2">
                <Field label="Số lần dùng tối đa của mã" htmlFor="cr-limit" hint="Để trống nếu không giới hạn.">
                  <Input id="cr-limit" type="number" min={0} value={form.usageLimitPerCoupon ?? ""} onChange={(e) => set("usageLimitPerCoupon", intOrNull(e.target.value))} />
                </Field>
                <Field label="Số lần mỗi khách" htmlFor="cr-limit-c" hint="Để trống nếu không giới hạn.">
                  <Input id="cr-limit-c" type="number" min={0} value={form.usageLimitPerCustomer ?? ""} onChange={(e) => set("usageLimitPerCustomer", intOrNull(e.target.value))} />
                </Field>
              </div>
            </>
          ) : null}
        </Section>
        <Section title="Mức giảm" className="xl:col-span-2">
          <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <Field label="Kiểu giảm giá" htmlFor="cr-rule">
              <NativeSelect className="w-full" id="cr-rule" value={form.ruleToApply} onChange={(e) => set("ruleToApply", e.target.value)}>
                <NativeSelectOption value="cart_fixed">Giảm số tiền cố định cho cả đơn</NativeSelectOption>
                <NativeSelectOption value="by_percent">Giảm % giá sản phẩm</NativeSelectOption>
              </NativeSelect>
            </Field>
            <Field label={percent ? "Phần trăm giảm (%)" : "Số tiền giảm"} htmlFor="cr-amount" required error={errors.discountAmount}>
              <Input id="cr-amount" type="number" min={0} step="any" value={form.discountAmount} onChange={(e) => set("discountAmount", Number(e.target.value))} />
            </Field>
            {percent ? (
              <Field label="Giảm tối đa" htmlFor="cr-max" hint="Để trống nếu không giới hạn.">
                <Input id="cr-max" type="number" min={0} step="any" value={form.maxDiscountAmount ?? ""} onChange={(e) => set("maxDiscountAmount", intOrNull(e.target.value))} />
              </Field>
            ) : null}
          </div>
          {percent ? (
            <Field label="Áp dụng cho sản phẩm" hint="Để trống để áp dụng cho mọi sản phẩm.">
              <ProductPicker label="Tìm sản phẩm áp dụng khuyến mãi" value={form.products} onChange={(v) => set("products", v)} />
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
        title="Lịch sử dùng mã"
        description="Mỗi lần khách dùng khuyến mãi khi đặt hàng."
        actions={
          <Button variant="outline" render={<Link to="/cart-rules" />}>
            <ArrowLeftIcon aria-hidden /> Khuyến mãi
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
        <Input aria-label="Tìm theo mã" placeholder="Mã giảm giá…" className="max-w-xs" value={term} onChange={(e) => setTerm(e.target.value)} />
        <Button type="submit" variant="secondary">
          Tìm
        </Button>
      </form>
      {query.error ? (
        <ErrorState error={query.error} />
      ) : (
        <DataTable
          caption="Lịch sử dùng mã"
          sort={sort}
          onSortChange={setSort}
          rows={query.data?.items}
          isLoading={query.isLoading}
          getRowKey={(r) => r.id}
          empty={<EmptyState title="Chưa có lượt dùng nào" />}
          page={page}
          pageCount={query.data?.numberOfPages}
          total={query.data?.totalRecord}
          onPageChange={setPage}
          columns={[
            { key: "rule", sortKey: "CartRule.Name", header: "Khuyến mãi", cell: (r) => <Link className="hover:underline" to={`/cart-rules/${r.cartRuleId}`}>{r.cartRuleName}</Link> },
            { key: "code", sortKey: "Coupon.Code", header: "Mã", className: "font-mono", cell: (r) => r.couponCode ?? "—" },
            { key: "user", sortKey: "User.FullName", header: "Khách hàng", cell: (r) => <Link className="hover:underline" to={`/customers/${r.userId}`}>{r.fullName}</Link> },
            { key: "order", sortKey: "OrderId", header: "Đơn hàng", cell: (r) => <Link className="text-primary hover:underline" to={`/orders/${r.orderId}`}>#{r.orderId}</Link> },
            { key: "created", sortKey: "CreatedOn", header: "Thời gian", className: "text-right text-muted-foreground", cell: (r) => formatDateTime(r.createdOn) },
          ]}
        />
      )}
    </>
  )
}
