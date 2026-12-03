import { zodResolver } from "@hookform/resolvers/zod"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { DatabaseIcon } from "lucide-react"
import { Controller, useForm } from "react-hook-form"
import { toast } from "sonner"
import { z } from "zod"
import { ErrorState, Field, PageHeader, Section, SelectInput } from "@/components/common"
import { ConfirmAction } from "@/components/confirm"
import { Button } from "@/components/ui/button"
import { Skeleton } from "@/components/ui/skeleton"
import { api } from "@/lib/api"
import { useSession } from "@/lib/session"
import { t } from "@/lib/i18n"

const LABELS: Record<string, string> = {
  GreenStore: t("Rau củ quả (Green Store)"),
  FashionStore: t("Thời trang (Fashion Store)"),
}

const schema = z.object({ industry: z.string().min(1, t("Chọn một bộ dữ liệu.")) })
type Values = z.infer<typeof schema>

export default function SampleDataPage() {
  const session = useSession()
  const queryClient = useQueryClient()
  const sets = useQuery({ queryKey: ["sample-data"], queryFn: () => api<{ industries: string[] }>("/api/sample-data") })
  const form = useForm<Values>({ resolver: zodResolver(schema), values: { industry: sets.data?.industries.includes("GreenStore") ? "GreenStore" : (sets.data?.industries[0] ?? "") } })
  const reset = useMutation({
    mutationFn: (values: Values) => api("/api/sample-data/reset", { method: "POST", json: values }),
    onSuccess: () => {
      queryClient.invalidateQueries()
      toast.success(t("Đã nạp dữ liệu mẫu."))
    },
  })

  return (
    <>
      <PageHeader
        title={t("Dữ liệu mẫu")}
        description={t("Thay toàn bộ danh mục, sản phẩm, đơn hàng, khách hàng và nội dung hiện có bằng một cửa hàng mẫu. Chỉ dùng trên môi trường thử nghiệm.")}
      />
      {sets.error ? <ErrorState error={sets.error} /> : null}
      <Section title={t("Nạp dữ liệu mẫu")} description={t("Ảnh mẫu được chép vào thư mục ảnh dùng chung, cửa hàng thấy ngay sau khi nạp.")}>
        {sets.isPending ? (
          <Skeleton className="h-8 w-64" />
        ) : (
          <form className="flex flex-wrap items-end gap-3" onSubmit={(e) => e.preventDefault()} noValidate>
            <Field label={t("Bộ dữ liệu")} htmlFor="industry" error={form.formState.errors.industry?.message} className="w-full max-w-xs">
              <Controller
                control={form.control}
                name="industry"
                render={({ field }) => (
                  <SelectInput
                    id="industry"
                    className="w-full"
                    value={field.value}
                    onValueChange={field.onChange}
                    options={(sets.data?.industries ?? []).map((name) => ({ value: name, label: LABELS[name] ?? name }))}
                  />
                )}
              />
            </Field>
            <ConfirmAction
              trigger={
                <Button type="button" variant="destructive" disabled={reset.isPending || !sets.data?.industries.length}>
                  <DatabaseIcon aria-hidden /> {reset.isPending ? t("Đang nạp…") : t("Nạp dữ liệu mẫu")}
                </Button>
              }
              title={t("Xoá dữ liệu hiện tại?")}
              description={t("Toàn bộ sản phẩm, danh mục, đơn hàng, khách hàng và nội dung sẽ bị xoá và thay bằng dữ liệu mẫu. Không hoàn tác được.")}
              confirmLabel={t("Xoá và nạp dữ liệu mẫu")}
              onConfirm={() => form.handleSubmit((values) => reset.mutateAsync(values))()}
            />
          </form>
        )}
        <p className="text-sm text-muted-foreground">
          {t("Sau khi nạp, mở")}{" "}
          <a className="underline underline-offset-4" href={session.storefrontUrl} target="_blank" rel="noreferrer">
            {t("cửa hàng")}
          </a>{" "}
          {t("để xem kết quả.")}
        </p>
      </Section>
    </>
  )
}
