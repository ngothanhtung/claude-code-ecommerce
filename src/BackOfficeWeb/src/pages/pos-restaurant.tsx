import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { ArrowDownIcon, ArrowUpIcon, PlusIcon, Trash2Icon } from "lucide-react"
import { Fragment, useState } from "react"
import { Link, useParams } from "react-router"
import { toast } from "sonner"
import { api } from "@/lib/api"
import { useMoney } from "@/lib/format"
import { t } from "@/lib/i18n"
import { Can, useCan } from "@/lib/session"
import { ConfirmAction } from "@/components/confirm"
import { EmptyState, ErrorState, Field, PageHeader, Section, SelectInput } from "@/components/common"
import { DialogForm, DialogLoading, useRouteDialog } from "@/components/form-dialog"
import { NumberInput } from "@/components/number-input"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  Combobox,
  ComboboxChip,
  ComboboxChips,
  ComboboxChipsInput,
  ComboboxContent,
  ComboboxEmpty,
  ComboboxItem,
  ComboboxList,
  ComboboxValue,
  useComboboxAnchor,
} from "@/components/ui/combobox"
import { Input } from "@/components/ui/input"
import { Skeleton } from "@/components/ui/skeleton"
import { Switch } from "@/components/ui/switch"
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table"
import { ProductPicker, type ProductLink } from "./products/parts"

/*
  Restaurant set-up of the cash registers: the floor (areas and tables) of each restaurant register
  (api/pos-registers/{id}/floor), and for every restaurant register the kitchen stations with the categories they prepare
  and the modifier groups (sizes, toppings…) of dishes (api/pos-kitchen).
*/

type Named = { id: number; name: string }

type FloorArea = { id: number; name: string }
type FloorTable = { id: number; name: string; areaId: number | null; seats: number; isActive: boolean; hasOpenTab: boolean }
type Floor = { registerId: number; registerName: string; template: number; areas: FloorArea[]; tables: FloorTable[] }

type Station = { id: number; name: string; displayOrder: number; categories: Named[] }

type ModifierOption = { id: number; name: string; productId: number | null; productName: string | null; productSku: string | null; productPrice: number | null; displayOrder: number }
type ModifierGroup = {
  id: number
  name: string
  minSelect: number
  maxSelect: number
  displayOrder: number
  options: ModifierOption[]
  categories: Named[]
  products: Named[]
}

/** Base UI clears a multiple combobox on Escape; here Escape only closes the popup. */
function keepOnEscape(reason: string, apply: () => void) {
  if (reason !== "escape-key") apply()
}

let keySeed = 0
const newKey = () => `k${++keySeed}`

/* ---------- Floor ---------- */

/** Summary of a restaurant register's floor inside its dialog, with the link to the floor editor. */
export function FloorSummarySection({ registerId }: { registerId: number }) {
  const floor = useQuery({ queryKey: ["pos-floor", registerId], queryFn: () => api<Floor>(`/api/pos-registers/${registerId}/floor`) })
  const active = floor.data?.tables.filter((x) => x.isActive) ?? []
  const busy = active.filter((x) => x.hasOpenTab).length
  return (
    <Section
      title={t("Sơ đồ bàn")}
      description={t("Khu vực và bàn hiện trên màn hình bán hàng của máy này.")}
      actions={
        <Button type="button" variant="outline" size="sm" render={<Link to="floor" />}>
          {t("Sửa sơ đồ bàn")}
        </Button>
      }
    >
      {floor.error ? (
        <ErrorState error={floor.error} />
      ) : !floor.data ? (
        <Skeleton className="h-10" />
      ) : active.length ? (
        <p className="text-sm">
          {t("{0} khu vực, {1} bàn", [floor.data.areas.length, active.length])}
          {busy ? <span className="text-muted-foreground"> · {t("{0} bàn đang có khách", [busy])}</span> : null}
        </p>
      ) : (
        <p className="text-sm text-muted-foreground">{t("Chưa có bàn. Máy vẫn bán mang đi và giao hàng được.")}</p>
      )}
    </Section>
  )
}

type AreaDraft = { key: string; id: number | null; name: string }
type TableDraft = { key: string; id: number | null; name: string; areaKey: string; seats: number | null; isActive: boolean; hasOpenTab: boolean }

/** Route dialog "/pos-registers/:id/floor". */
export function PosFloorPage() {
  const { id } = useParams()
  const floor = useQuery({ queryKey: ["pos-floor", Number(id)], queryFn: () => api<Floor>(`/api/pos-registers/${id}/floor`) })
  if (!floor.data) return <DialogLoading title={t("Sơ đồ bàn")} error={floor.error} />
  return <FloorEditor floor={floor.data} />
}

function FloorEditor({ floor }: { floor: Floor }) {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const canManage = useCan()("pos.manage")
  const [initial] = useState(() => {
    const areas: AreaDraft[] = floor.areas.map((a) => ({ key: newKey(), id: a.id, name: a.name }))
    const tables: TableDraft[] = floor.tables.map((x) => ({
      key: newKey(),
      id: x.id,
      name: x.name,
      areaKey: areas.find((a) => a.id === x.areaId)?.key ?? "",
      seats: x.seats,
      isActive: x.isActive,
      hasOpenTab: x.hasOpenTab,
    }))
    return { areas, tables }
  })
  const [areas, setAreas] = useState(initial.areas)
  const [tables, setTables] = useState(initial.tables)

  const setTable = (key: string, patch: Partial<TableDraft>) => setTables((list) => list.map((x) => (x.key === key ? { ...x, ...patch } : x)))
  const move = (index: number, delta: number) =>
    setTables((list) => {
      const next = [...list]
      const [row] = next.splice(index, 1)
      next.splice(Math.max(0, Math.min(next.length, index + delta)), 0, row)
      return next
    })
  const addTable = (areaKey = "") => {
    const numbers = tables.map((x) => Number(x.name)).filter((n) => Number.isInteger(n))
    const name = String(numbers.length ? Math.max(...numbers) + 1 : tables.length + 1)
    setTables((list) => [...list, { key: newKey(), id: null, name, areaKey, seats: 4, isActive: true, hasOpenTab: false }])
  }

  const save = useMutation({
    mutationFn: () =>
      api<Floor>(`/api/pos-registers/${floor.registerId}/floor`, {
        method: "PUT",
        json: {
          areas: areas.map((a) => ({ id: a.id, name: a.name })),
          tables: tables.map((x) => {
            const areaIndex = areas.findIndex((a) => a.key === x.areaKey)
            return { id: x.id, name: x.name, areaIndex: areaIndex < 0 ? null : areaIndex, seats: x.seats ?? 0, isActive: x.isActive }
          }),
        },
      }),
    onSuccess: (saved) => {
      queryClient.setQueryData(["pos-floor", floor.registerId], saved)
      toast.success(t("Đã lưu sơ đồ bàn"))
      close()
    },
  })

  const areaOptions = areas.filter((a) => a.name.trim()).map((a) => ({ value: a.key, label: a.name }))

  return (
    <DialogForm
      title={t("Sơ đồ bàn: {0}", [floor.registerName])}
      description={t("Thứ tự ở đây là thứ tự hiện trên máy bán hàng. Bàn đã có đơn khi xoá sẽ được ẩn để giữ lịch sử.")}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitLabel={t("Lưu sơ đồ")}
      submitDisabled={!canManage}
    >
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,20rem)_minmax(0,1fr)]">
        <Section
          title={t("Khu vực")}
          description={t("Ví dụ Tầng 1, Sân vườn, Phòng VIP. Không bắt buộc.")}
          actions={
            canManage ? (
              <Button type="button" variant="outline" size="sm" onClick={() => setAreas((list) => [...list, { key: newKey(), id: null, name: "" }])}>
                <PlusIcon aria-hidden /> {t("Thêm")}
              </Button>
            ) : undefined
          }
        >
          {areas.length ? (
            <div className="grid gap-2">
              {areas.map((a, i) => (
                <div key={a.key} className="flex items-center gap-2">
                  <Input
                    aria-label={t("Tên khu vực {0}", [i + 1])}
                    maxLength={100}
                    value={a.name}
                    disabled={!canManage}
                    placeholder={t("Tên khu vực")}
                    onChange={(e) => setAreas((list) => list.map((x) => (x.key === a.key ? { ...x, name: e.target.value } : x)))}
                  />
                  {canManage ? (
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      aria-label={t("Xoá khu vực {0}", [a.name])}
                      className="text-destructive hover:text-destructive"
                      onClick={() => {
                        setAreas((list) => list.filter((x) => x.key !== a.key))
                        setTables((list) => list.map((x) => (x.areaKey === a.key ? { ...x, areaKey: "" } : x)))
                      }}
                    >
                      <Trash2Icon />
                    </Button>
                  ) : null}
                </div>
              ))}
            </div>
          ) : (
            <p className="text-sm text-muted-foreground">{t("Chưa có khu vực.")}</p>
          )}
        </Section>

        <Section
          title={t("Bàn")}
          actions={
            canManage ? (
              <Button type="button" variant="outline" size="sm" onClick={() => addTable(areas.at(-1)?.key ?? "")}>
                <PlusIcon aria-hidden /> {t("Thêm bàn")}
              </Button>
            ) : undefined
          }
        >
          {tables.length ? (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t("Tên bàn")}</TableHead>
                  <TableHead>{t("Khu vực")}</TableHead>
                  <TableHead className="w-24">{t("Số chỗ")}</TableHead>
                  <TableHead>{t("Đang dùng")}</TableHead>
                  {canManage ? <TableHead className="w-28" /> : null}
                </TableRow>
              </TableHeader>
              <TableBody>
                {tables.map((x, i) => (
                  <TableRow key={x.key}>
                    <TableCell>
                      <div className="flex items-center gap-2">
                        <Input
                          aria-label={t("Tên bàn")}
                          className="w-28"
                          maxLength={50}
                          value={x.name}
                          disabled={!canManage}
                          onChange={(e) => setTable(x.key, { name: e.target.value })}
                        />
                        {x.hasOpenTab ? <Badge variant="secondary">{t("Có khách")}</Badge> : null}
                      </div>
                    </TableCell>
                    <TableCell>
                      <SelectInput
                        aria-label={t("Khu vực")}
                        className="w-40"
                        value={x.areaKey}
                        disabled={!canManage}
                        clearLabel={t("Không có")}
                        onValueChange={(value) => setTable(x.key, { areaKey: value })}
                        options={areaOptions}
                      />
                    </TableCell>
                    <TableCell>
                      <NumberInput
                        aria-label={t("Số chỗ")}
                        decimals={0}
                        min={0}
                        max={100}
                        value={x.seats}
                        disabled={!canManage}
                        onValueChange={(value) => setTable(x.key, { seats: value })}
                      />
                    </TableCell>
                    <TableCell>
                      <Switch
                        aria-label={t("Đang dùng")}
                        checked={x.isActive}
                        disabled={!canManage || x.hasOpenTab}
                        onCheckedChange={(value) => setTable(x.key, { isActive: value })}
                      />
                    </TableCell>
                    {canManage ? (
                      <TableCell className="text-right">
                        <Button type="button" variant="ghost" size="icon-sm" aria-label={t("Lên")} disabled={i === 0} onClick={() => move(i, -1)}>
                          <ArrowUpIcon />
                        </Button>
                        <Button type="button" variant="ghost" size="icon-sm" aria-label={t("Xuống")} disabled={i === tables.length - 1} onClick={() => move(i, 1)}>
                          <ArrowDownIcon />
                        </Button>
                        <Button
                          type="button"
                          variant="ghost"
                          size="icon-sm"
                          aria-label={t("Xoá bàn {0}", [x.name])}
                          className="text-destructive hover:text-destructive"
                          disabled={x.hasOpenTab}
                          title={x.hasOpenTab ? t("Bàn đang có khách") : undefined}
                          onClick={() => setTables((list) => list.filter((row) => row.key !== x.key))}
                        >
                          <Trash2Icon />
                        </Button>
                      </TableCell>
                    ) : null}
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          ) : (
            <EmptyState title={t("Chưa có bàn")} description={t("Thêm bàn để thu ngân mở đơn tại bàn trên sơ đồ.")} />
          )}
        </Section>
      </div>
    </DialogForm>
  )
}

/* ---------- Kitchen stations and modifier groups ---------- */

function useCategories() {
  return useQuery({ queryKey: ["categories"], queryFn: () => api<Named[]>("/api/categories") })
}

/** Categories as chips, picked from the whole tree (names are full paths "Đồ uống >> Trà"). */
function CategoryChips({ id, value, onChange, disabled }: { id: string; value: Named[]; onChange: (next: Named[]) => void; disabled?: boolean }) {
  const anchor = useComboboxAnchor()
  const categories = useCategories()
  return (
    <Combobox
      multiple
      autoHighlight
      items={categories.data ?? []}
      value={value}
      disabled={disabled}
      onValueChange={(next: Named[], details) => keepOnEscape(details.reason, () => onChange(next))}
      itemToStringLabel={(c: Named) => c.name}
      isItemEqualToValue={(a: Named, b: Named) => a.id === b.id}
    >
      <ComboboxChips ref={anchor} className="w-full">
        <ComboboxValue>
          {(selected: Named[]) => (
            <Fragment>
              {selected.map((c) => (
                <ComboboxChip key={c.id}>{c.name}</ComboboxChip>
              ))}
              <ComboboxChipsInput id={id} placeholder={selected.length ? "" : t("Gõ tên danh mục…")} />
            </Fragment>
          )}
        </ComboboxValue>
      </ComboboxChips>
      <ComboboxContent anchor={anchor}>
        <ComboboxEmpty>{t("Không tìm thấy danh mục.")}</ComboboxEmpty>
        <ComboboxList>
          {(c: Named) => (
            <ComboboxItem key={c.id} value={c}>
              {c.name}
            </ComboboxItem>
          )}
        </ComboboxList>
      </ComboboxContent>
    </Combobox>
  )
}

const shortName = (name: string) => name.split(" >> ").at(-1) ?? name

/** "/pos-kitchen": kitchen stations and modifier groups shared by every restaurant register. */
export function PosKitchenPage() {
  const stations = useQuery({ queryKey: ["pos-stations"], queryFn: () => api<Station[]>("/api/pos-kitchen/stations") })
  const groups = useQuery({ queryKey: ["pos-modifier-groups"], queryFn: () => api<ModifierGroup[]>("/api/pos-kitchen/modifier-groups") })
  const money = useMoney()

  return (
    <>
      <PageHeader
        title={t("Bếp và tuỳ chọn món")}
        description={t("Dùng cho các máy bán hàng kiểu nhà hàng: món gửi bếp được in ở khu bếp phụ trách danh mục của món; tuỳ chọn món hiện khi thu ngân gọi món.")}
      />
      <div className="grid items-start gap-6 xl:grid-cols-2">
        <Section
          title={t("Khu bếp")}
          description={t("Bếp, quầy pha chế… Mỗi khu in phiếu ở máy in riêng (chọn trên từng máy bán hàng). Món không thuộc danh mục nào ở đây được gửi tới khu đầu tiên.")}
          actions={
            <Can permission="pos.manage">
              <Button size="sm" variant="outline" render={<Link to="/pos-kitchen/stations/new" />}>
                <PlusIcon aria-hidden /> {t("Thêm khu bếp")}
              </Button>
            </Can>
          }
        >
          {stations.error ? (
            <ErrorState error={stations.error} />
          ) : !stations.data ? (
            <Skeleton className="h-24" />
          ) : stations.data.length ? (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t("Khu bếp")}</TableHead>
                  <TableHead>{t("Danh mục")}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {stations.data.map((s, i) => (
                  <TableRow key={s.id}>
                    <TableCell className="whitespace-normal">
                      <Link to={`/pos-kitchen/stations/${s.id}`} className="font-medium hover:text-primary hover:underline">
                        {s.name}
                      </Link>
                      {i === 0 ? <span className="block text-xs text-muted-foreground">{t("Khu mặc định")}</span> : null}
                    </TableCell>
                    <TableCell className="whitespace-normal">
                      <div className="flex flex-wrap gap-1">
                        {s.categories.length ? s.categories.map((c) => <Badge key={c.id} variant="outline">{shortName(c.name)}</Badge>) : <span className="text-muted-foreground">—</span>}
                      </div>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          ) : (
            <EmptyState title={t("Chưa có khu bếp")} description={t("Không có khu bếp thì món gửi bếp không in phiếu.")} />
          )}
        </Section>

        <Section
          title={t("Tuỳ chọn món")}
          description={t("Nhóm lựa chọn như cỡ, độ ngọt, topping. Lựa chọn gắn sản phẩm là món thêm, tính tiền theo giá sản phẩm đó.")}
          actions={
            <Can permission="pos.manage">
              <Button size="sm" variant="outline" render={<Link to="/pos-kitchen/modifiers/new" />}>
                <PlusIcon aria-hidden /> {t("Thêm nhóm tuỳ chọn")}
              </Button>
            </Can>
          }
        >
          {groups.error ? (
            <ErrorState error={groups.error} />
          ) : !groups.data ? (
            <Skeleton className="h-24" />
          ) : groups.data.length ? (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>{t("Nhóm")}</TableHead>
                  <TableHead>{t("Lựa chọn")}</TableHead>
                  <TableHead>{t("Áp dụng cho")}</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {groups.data.map((g) => (
                  <TableRow key={g.id}>
                    <TableCell className="whitespace-normal">
                      <Link to={`/pos-kitchen/modifiers/${g.id}`} className="font-medium hover:text-primary hover:underline">
                        {g.name}
                      </Link>
                      <span className="block text-xs text-muted-foreground">{selectRule(g.minSelect, g.maxSelect)}</span>
                    </TableCell>
                    <TableCell className="whitespace-normal">
                      {g.options.map((o) => (o.productId ? `${o.name} (+${money(o.productPrice ?? 0)})` : o.name)).join(", ")}
                    </TableCell>
                    <TableCell className="whitespace-normal text-muted-foreground">
                      {[...g.categories.map((c) => shortName(c.name)), ...g.products.map((p) => p.name)].join(", ") || "—"}
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          ) : (
            <EmptyState title={t("Chưa có tuỳ chọn món")} />
          )}
        </Section>
      </div>
    </>
  )
}

function selectRule(min: number, max: number) {
  if (min === 0 && max === 0) return t("Chọn tuỳ ý")
  if (min === 0) return max === 1 ? t("Không bắt buộc, chọn 1") : t("Không bắt buộc, tối đa {0}", [max])
  if (min === max) return t("Bắt buộc chọn {0}", [min])
  return max === 0 ? t("Chọn ít nhất {0}", [min]) : t("Chọn {0} đến {1}", [min, max])
}

/** Route dialog "/pos-kitchen/stations/new" and "/pos-kitchen/stations/:id". */
export function PosStationFormPage() {
  const { id } = useParams()
  const stations = useQuery({ queryKey: ["pos-stations"], queryFn: () => api<Station[]>("/api/pos-kitchen/stations") })
  if (id === "new") return <StationEditor />
  if (!stations.data) return <DialogLoading title={t("Khu bếp")} error={stations.error} />
  const station = stations.data.find((s) => String(s.id) === id)
  if (!station) return <DialogLoading title={t("Khu bếp")} error={new Error(t("Không tìm thấy."))} />
  return <StationEditor station={station} />
}

function StationEditor({ station }: { station?: Station }) {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const canManage = useCan()("pos.manage")
  const [name, setName] = useState(station?.name ?? "")
  const [displayOrder, setDisplayOrder] = useState<number | null>(station?.displayOrder ?? 0)
  const [categories, setCategories] = useState<Named[]>(station?.categories ?? [])
  const done = (message: string) => {
    queryClient.invalidateQueries({ queryKey: ["pos-stations"] })
    toast.success(message)
    close()
  }
  const payload = () => ({ name, displayOrder: displayOrder ?? 0, categoryIds: categories.map((c) => c.id) })
  const save = useMutation({
    mutationFn: () =>
      station
        ? api(`/api/pos-kitchen/stations/${station.id}`, { method: "PUT", json: payload() })
        : api("/api/pos-kitchen/stations", { method: "POST", json: payload() }),
    onSuccess: () => done(t("Đã lưu khu bếp")),
  })
  const remove = useMutation({
    mutationFn: () => api(`/api/pos-kitchen/stations/${station?.id}`, { method: "DELETE" }),
    onSuccess: () => done(t("Đã xoá khu bếp")),
  })

  return (
    <DialogForm
      title={station ? station.name : t("Thêm khu bếp")}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitDisabled={!canManage}
      extra={
        station && canManage ? (
          <ConfirmAction
            trigger={
              <Button type="button" variant="ghost" className="text-destructive hover:text-destructive">
                <Trash2Icon aria-hidden /> {t("Xoá")}
              </Button>
            }
            title={t("Xoá khu bếp {0}?", [station.name])}
            description={t("Món của các danh mục này sẽ gửi tới khu bếp đầu tiên. Phiếu đã in không đổi.")}
            confirmLabel={t("Xoá")}
            onConfirm={() => remove.mutateAsync()}
          />
        ) : undefined
      }
    >
      <Section title={t("Khu bếp")}>
        <Field label={t("Tên")} htmlFor="station-name" required>
          <Input id="station-name" maxLength={100} value={name} disabled={!canManage} placeholder={t("Bếp nóng, Quầy pha chế…")} onChange={(e) => setName(e.target.value)} />
        </Field>
        <Field label={t("Thứ tự")} htmlFor="station-order" hint={t("Khu có thứ tự nhỏ nhất là khu mặc định.")}>
          <NumberInput id="station-order" decimals={0} allowNegative value={displayOrder} disabled={!canManage} onValueChange={setDisplayOrder} />
        </Field>
        <Field label={t("Danh mục")} htmlFor="station-categories" hint={t("Gồm cả danh mục con. Món thuộc nhiều khu thì gửi tới khu có thứ tự nhỏ nhất.")}>
          <CategoryChips id="station-categories" value={categories} onChange={setCategories} disabled={!canManage} />
        </Field>
      </Section>
    </DialogForm>
  )
}

/** Route dialog "/pos-kitchen/modifiers/new" and "/pos-kitchen/modifiers/:id". */
export function PosModifierGroupFormPage() {
  const { id } = useParams()
  const groups = useQuery({ queryKey: ["pos-modifier-groups"], queryFn: () => api<ModifierGroup[]>("/api/pos-kitchen/modifier-groups") })
  if (id === "new") return <ModifierGroupEditor />
  if (!groups.data) return <DialogLoading title={t("Tuỳ chọn món")} error={groups.error} />
  const group = groups.data.find((g) => String(g.id) === id)
  if (!group) return <DialogLoading title={t("Tuỳ chọn món")} error={new Error(t("Không tìm thấy."))} />
  return <ModifierGroupEditor group={group} />
}

type OptionDraft = { key: string; id: number | null; name: string; product: ProductLink | null; price: number | null }

function ModifierGroupEditor({ group }: { group?: ModifierGroup }) {
  const { close } = useRouteDialog()
  const queryClient = useQueryClient()
  const canManage = useCan()("pos.manage")
  const money = useMoney()
  const [name, setName] = useState(group?.name ?? "")
  const [minSelect, setMinSelect] = useState<number | null>(group?.minSelect ?? 0)
  const [maxSelect, setMaxSelect] = useState<number | null>(group?.maxSelect ?? 1)
  const [displayOrder, setDisplayOrder] = useState<number | null>(group?.displayOrder ?? 0)
  const [options, setOptions] = useState<OptionDraft[]>(
    () =>
      group?.options.map((o) => ({
        key: newKey(),
        id: o.id,
        name: o.name,
        product: o.productId ? { id: o.productId, name: o.productName ?? "", isPublished: true } : null,
        price: o.productPrice,
      })) ?? [{ key: newKey(), id: null, name: "", product: null, price: null }],
  )
  const [categories, setCategories] = useState<Named[]>(group?.categories ?? [])
  const [products, setProducts] = useState<ProductLink[]>(group?.products.map((p) => ({ id: p.id, name: p.name, isPublished: true })) ?? [])
  const setOption = (key: string, patch: Partial<OptionDraft>) => setOptions((list) => list.map((x) => (x.key === key ? { ...x, ...patch } : x)))

  const done = (message: string) => {
    queryClient.invalidateQueries({ queryKey: ["pos-modifier-groups"] })
    toast.success(message)
    close()
  }
  const payload = () => ({
    name,
    minSelect: minSelect ?? 0,
    maxSelect: maxSelect ?? 0,
    displayOrder: displayOrder ?? 0,
    options: options.map((o) => ({ id: o.id, name: o.name, productId: o.product?.id ?? null })),
    categoryIds: categories.map((c) => c.id),
    productIds: products.map((p) => p.id),
  })
  const save = useMutation({
    mutationFn: () =>
      group
        ? api(`/api/pos-kitchen/modifier-groups/${group.id}`, { method: "PUT", json: payload() })
        : api("/api/pos-kitchen/modifier-groups", { method: "POST", json: payload() }),
    onSuccess: () => done(t("Đã lưu nhóm tuỳ chọn")),
  })
  const remove = useMutation({
    mutationFn: () => api(`/api/pos-kitchen/modifier-groups/${group?.id}`, { method: "DELETE" }),
    onSuccess: () => done(t("Đã xoá nhóm tuỳ chọn")),
  })

  return (
    <DialogForm
      title={group ? group.name : t("Thêm nhóm tuỳ chọn")}
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
      submitting={save.isPending}
      submitDisabled={!canManage}
      extra={
        group && canManage ? (
          <ConfirmAction
            trigger={
              <Button type="button" variant="ghost" className="text-destructive hover:text-destructive">
                <Trash2Icon aria-hidden /> {t("Xoá")}
              </Button>
            }
            title={t("Xoá nhóm tuỳ chọn {0}?", [group.name])}
            description={t("Món đã gọi vẫn giữ tuỳ chọn đã chọn.")}
            confirmLabel={t("Xoá")}
            onConfirm={() => remove.mutateAsync()}
          />
        ) : undefined
      }
    >
      <div className="grid items-start gap-4 lg:grid-cols-2">
        <div className="grid content-start gap-4">
          <Section title={t("Nhóm tuỳ chọn")}>
            <Field label={t("Tên")} htmlFor="mod-name" required>
              <Input id="mod-name" maxLength={100} value={name} disabled={!canManage} placeholder={t("Cỡ, Độ ngọt, Topping…")} onChange={(e) => setName(e.target.value)} />
            </Field>
            <Field label={t("Chọn ít nhất")} htmlFor="mod-min" hint={t("0 = không bắt buộc.")}>
              <NumberInput id="mod-min" decimals={0} min={0} value={minSelect} disabled={!canManage} onValueChange={setMinSelect} />
            </Field>
            <Field label={t("Chọn nhiều nhất")} htmlFor="mod-max" hint={t("0 = không giới hạn.")}>
              <NumberInput id="mod-max" decimals={0} min={0} value={maxSelect} disabled={!canManage} onValueChange={setMaxSelect} />
            </Field>
            <Field label={t("Thứ tự")} htmlFor="mod-order">
              <NumberInput id="mod-order" decimals={0} allowNegative value={displayOrder} disabled={!canManage} onValueChange={setDisplayOrder} />
            </Field>
          </Section>
          <Section title={t("Áp dụng cho")} description={t("Món thuộc các danh mục này (gồm danh mục con) hoặc các sản phẩm này; biến thể theo sản phẩm cha.")}>
            <Field label={t("Danh mục")} htmlFor="mod-categories">
              <CategoryChips id="mod-categories" value={categories} onChange={setCategories} disabled={!canManage} />
            </Field>
            <Field label={t("Sản phẩm")}>
              <ProductPicker label={t("Sản phẩm")} value={products} onChange={setProducts} />
            </Field>
          </Section>
        </div>
        <Section
          title={t("Lựa chọn")}
          description={t("Không gắn sản phẩm: miễn phí, chỉ in cho bếp. Gắn sản phẩm: bán thêm sản phẩm đó theo số lượng món.")}
          actions={
            canManage ? (
              <Button type="button" variant="outline" size="sm" onClick={() => setOptions((list) => [...list, { key: newKey(), id: null, name: "", product: null, price: null }])}>
                <PlusIcon aria-hidden /> {t("Thêm")}
              </Button>
            ) : undefined
          }
        >
          <div className="grid gap-3">
            {options.map((o, i) => (
              <div key={o.key} className="grid gap-2 rounded-lg border p-3">
                <div className="flex items-center gap-2">
                  <Input
                    aria-label={t("Tên lựa chọn {0}", [i + 1])}
                    maxLength={100}
                    value={o.name}
                    disabled={!canManage}
                    placeholder={t("Tên lựa chọn")}
                    onChange={(e) => setOption(o.key, { name: e.target.value })}
                  />
                  {canManage ? (
                    <Button
                      type="button"
                      variant="ghost"
                      size="icon-sm"
                      aria-label={t("Xoá lựa chọn {0}", [o.name])}
                      className="text-destructive hover:text-destructive"
                      disabled={options.length === 1}
                      onClick={() => setOptions((list) => list.filter((x) => x.key !== o.key))}
                    >
                      <Trash2Icon />
                    </Button>
                  ) : null}
                </div>
                <ProductPicker
                  label={t("Sản phẩm bán thêm")}
                  value={o.product ? [o.product] : []}
                  onChange={(next) => {
                    const product = next.at(-1) ?? null
                    setOption(o.key, { product, price: product?.price ?? null, name: o.name || product?.name || "" })
                  }}
                />
                {o.product && o.price != null ? <span className="text-xs text-muted-foreground">{t("Giá hiện tại: {0}", [money(o.price)])}</span> : null}
              </div>
            ))}
          </div>
        </Section>
      </div>
    </DialogForm>
  )
}
