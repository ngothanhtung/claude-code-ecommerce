"use client";

import { useId, useState, useSyncExternalStore, useTransition } from "react";
import { Check, Copy, Download, QrCode, Trash2, Wallet } from "lucide-react";
import { applyAffiliate, createAffiliateShortLink, deleteAffiliateShortLink, requestAffiliatePayout, updateAffiliateProfile } from "@/app/actions/affiliate";
import { useRegions } from "@/components/address-fields";
import { SubmitButton, formValues } from "@/components/form-bits";
import { useT } from "@/components/i18n-provider";
import type { AffiliateAccount, AffiliateShortLink, Country } from "@/lib/types";

type Message = { ok: boolean; text: string } | null;

function PayoutFields({ values }: { values?: { payoutBankName: string | null; payoutAccountNumber: string | null; payoutAccountHolder: string | null } }) {
  const t = useT();
  return (
    <div className="grid gap-4 sm:grid-cols-3">
      <div>
        <label className="label" htmlFor="aff-bank">
          {t("Ngân hàng")}
        </label>
        <input id="aff-bank" name="payoutBankName" className="input" maxLength={450} defaultValue={values?.payoutBankName ?? ""} />
      </div>
      <div>
        <label className="label" htmlFor="aff-account">
          {t("Số tài khoản")}
        </label>
        <input id="aff-account" name="payoutAccountNumber" className="input" maxLength={450} defaultValue={values?.payoutAccountNumber ?? ""} />
      </div>
      <div>
        <label className="label" htmlFor="aff-holder">
          {t("Chủ tài khoản")}
        </label>
        <input id="aff-holder" name="payoutAccountHolder" className="input" maxLength={450} defaultValue={values?.payoutAccountHolder ?? ""} />
      </div>
    </div>
  );
}

/** Application to the affiliate program. */
export function AffiliateApplyForm({ countries, termsHtml, fullName, phone }: { countries: Country[]; termsHtml: string | null; fullName: string; phone: string | null }) {
  const t = useT();
  const [countryId, setCountryId] = useState(countries.find((c) => c.id === "VN")?.id ?? countries[0]?.id ?? "");
  const [stateId, setStateId] = useState("");
  const states = useRegions(countryId ? `countries/${countryId}/states-provinces` : null);
  const [message, setMessage] = useState<Message>(null);
  const [pending, start] = useTransition();

  return (
    <form
      className="card space-y-5 p-6"
      onSubmit={(e) => {
        e.preventDefault();
        const v = formValues(e.currentTarget);
        start(async () => {
          const result = await applyAffiliate({
            fullName: v.fullName,
            phone: v.phone,
            countryId,
            stateOrProvinceId: stateId ? Number(stateId) : null,
            friendlyUrlName: v.friendlyUrlName,
            channels: v.channels,
            payoutBankName: v.payoutBankName,
            payoutAccountNumber: v.payoutAccountNumber,
            payoutAccountHolder: v.payoutAccountHolder,
            acceptTerms: v.acceptTerms === "true",
          });
          if (!result.ok) setMessage({ ok: false, text: result.error });
        });
      }}
    >
      <h3 className="font-sans text-base font-semibold">{t("Đăng ký làm cộng tác viên")}</h3>
      {message && <p className={message.ok ? "alert-success" : "alert-error"}>{message.text}</p>}
      <div className="grid gap-4 sm:grid-cols-2">
        <div>
          <label className="label" htmlFor="aff-name">
            {t("Họ tên")}
          </label>
          <input id="aff-name" name="fullName" className="input" required maxLength={450} autoComplete="name" defaultValue={fullName} />
        </div>
        <div>
          <label className="label" htmlFor="aff-phone">
            {t("Số điện thoại")}
          </label>
          <input id="aff-phone" name="phone" type="tel" className="input" required maxLength={450} autoComplete="tel" defaultValue={phone ?? ""} />
        </div>
        <div>
          <label className="label" htmlFor="aff-country">
            {t("Quốc gia")}
          </label>
          <select
            id="aff-country"
            className="input"
            value={countryId}
            onChange={(e) => {
              setCountryId(e.target.value);
              setStateId("");
            }}
          >
            {countries.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </div>
        <div>
          <label className="label" htmlFor="aff-state">
            {t("Tỉnh / thành phố")}
          </label>
          <select id="aff-state" className="input" required value={stateId} onChange={(e) => setStateId(e.target.value)}>
            <option value="">{t("Chọn tỉnh / thành phố")}</option>
            {states.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </select>
        </div>
        <div className="sm:col-span-2">
          <label className="label" htmlFor="aff-channels">
            {t("Bạn sẽ giới thiệu cửa hàng ở đâu?")}
          </label>
          <textarea id="aff-channels" name="channels" className="input" rows={3} maxLength={2000} placeholder={t("Ví dụ: trang Facebook, kênh TikTok, địa chỉ blog…")} />
        </div>
        <div className="sm:col-span-2">
          <label className="label" htmlFor="aff-link">
            {t("Tên trong link (không bắt buộc)")}
          </label>
          <input id="aff-link" name="friendlyUrlName" className="input" maxLength={200} placeholder="blog-me-bim" />
          <p className="mt-1 text-sm text-muted">{t("Chữ thường, số và dấu gạch ngang. Để trống thì link dùng mã cộng tác viên của bạn.")}</p>
        </div>
      </div>
      <div>
        <p className="label">{t("Tài khoản nhận hoa hồng")}</p>
        <PayoutFields />
        <p className="mt-1 text-sm text-muted">{t("Có thể bổ sung sau, cần có trước lần chi trả đầu tiên.")}</p>
      </div>
      {termsHtml && (
        <div>
          <p className="label">{t("Điều khoản chương trình")}</p>
          <div className="rich-text max-h-60 overflow-y-auto rounded-lg border border-line p-4 text-sm" dangerouslySetInnerHTML={{ __html: termsHtml }} />
          <label className="mt-3 flex items-center gap-2 text-sm">
            <input type="checkbox" name="acceptTerms" value="true" required className="size-4 accent-brand" />
            {t("Tôi đồng ý điều khoản chương trình cộng tác viên")}
          </label>
        </div>
      )}
      <SubmitButton pending={pending}>{t("Gửi đăng ký")}</SubmitButton>
    </form>
  );
}

type Profile = NonNullable<AffiliateAccount["affiliate"]>;

/** Phone, link name, channels and bank account. */
export function AffiliateProfileForm({ affiliate }: { affiliate: Profile }) {
  const t = useT();
  const [message, setMessage] = useState<Message>(null);
  const [pending, start] = useTransition();
  return (
    <details className="card" open={message !== null && !message.ok}>
      <summary className="cursor-pointer px-6 py-4 font-medium">{t("Thông tin cộng tác viên và tài khoản ngân hàng")}</summary>
      <form
        className="space-y-5 border-t border-line p-6"
        onSubmit={(e) => {
          e.preventDefault();
          const v = formValues(e.currentTarget);
          start(async () => {
            const result = await updateAffiliateProfile({
              phone: v.phone,
              friendlyUrlName: v.friendlyUrlName,
              channels: v.channels,
              payoutBankName: v.payoutBankName,
              payoutAccountNumber: v.payoutAccountNumber,
              payoutAccountHolder: v.payoutAccountHolder,
            });
            setMessage(result.ok ? { ok: true, text: t("Đã lưu thông tin cộng tác viên.") } : { ok: false, text: result.error });
          });
        }}
      >
        {message && <p className={message.ok ? "alert-success" : "alert-error"}>{message.text}</p>}
        <div className="grid gap-4 sm:grid-cols-2">
          <div>
            <label className="label" htmlFor="pf-phone">
              {t("Số điện thoại")}
            </label>
            <input id="pf-phone" name="phone" type="tel" className="input" required maxLength={450} defaultValue={affiliate.phone ?? ""} />
          </div>
          <div>
            <label className="label" htmlFor="pf-link">
              {t("Tên trong link (không bắt buộc)")}
            </label>
            <input id="pf-link" name="friendlyUrlName" className="input" maxLength={200} defaultValue={affiliate.friendlyUrlName ?? ""} />
            <p className="mt-1 text-sm text-muted">{t("Đổi tên sẽ làm hỏng các link đã chia sẻ với tên cũ.")}</p>
          </div>
          <div className="sm:col-span-2">
            <label className="label" htmlFor="pf-channels">
              {t("Bạn sẽ giới thiệu cửa hàng ở đâu?")}
            </label>
            <textarea id="pf-channels" name="channels" className="input" rows={2} maxLength={2000} defaultValue={affiliate.channels ?? ""} />
          </div>
        </div>
        <PayoutFields values={affiliate} />
        <SubmitButton pending={pending}>{t("Lưu thay đổi")}</SubmitButton>
      </form>
    </details>
  );
}

/** Asks for a payout of the approved commissions. */
export function AffiliatePayoutButton({ disabled, label }: { disabled: boolean; label: string }) {
  const t = useT();
  const [message, setMessage] = useState<Message>(null);
  const [pending, start] = useTransition();
  return (
    <div className="grid justify-items-end gap-2">
      <button
        type="button"
        className="btn-primary"
        disabled={disabled || pending}
        onClick={() =>
          start(async () => {
            const result = await requestAffiliatePayout();
            setMessage(result.ok ? { ok: true, text: t("Đã gửi yêu cầu chi trả. Bạn sẽ nhận email khi tiền được chuyển.") } : { ok: false, text: result.error });
          })
        }
      >
        <Wallet className="size-4" /> {label}
      </button>
      {message && <p className={message.ok ? "alert-success" : "alert-error"}>{message.text}</p>}
    </div>
  );
}

function CopyButton({ value }: { value: string }) {
  const t = useT();
  const [copied, setCopied] = useState(false);
  return (
    <button
      type="button"
      className="btn-outline shrink-0"
      disabled={!value}
      onClick={async () => {
        await navigator.clipboard.writeText(value);
        setCopied(true);
        setTimeout(() => setCopied(false), 1500);
      }}
    >
      {copied ? <Check className="size-4" /> : <Copy className="size-4" />} {copied ? t("Đã sao chép") : t("Sao chép")}
    </button>
  );
}

/** The home page link and a builder for a link to any page of this store. */
export function AffiliateLinks({ parameter, value, homeQr }: { parameter: string; value: string; homeQr?: string }) {
  const t = useT();
  const [input, setInput] = useState("");
  const [built, setBuilt] = useState<string | null>(null);
  const [invalid, setInvalid] = useState(false);
  // The storefront's own origin; empty while rendering on the server.
  const origin = useSyncExternalStore(
    () => () => {},
    () => window.location.origin,
    () => "",
  );
  const build = (raw: string) => {
    try {
      const url = new URL(raw.trim() || "/", origin);
      if (url.origin !== origin) return null;
      url.searchParams.delete(parameter === "affiliate" ? "affiliateid" : "affiliate");
      url.searchParams.set(parameter, value);
      return url.toString();
    } catch {
      return null;
    }
  };
  const home = origin ? build("/") ?? "" : "";

  return (
    <div className="card space-y-4 p-6">
      <h3 className="font-sans text-base font-semibold">{t("Link giới thiệu của bạn")}</h3>
      <div>
        <label className="label" htmlFor="aff-home">
          {t("Trang chủ")}
        </label>
        <div className="flex gap-2">
          <input id="aff-home" className="input font-mono" readOnly value={home} onFocus={(e) => e.target.select()} />
          <CopyButton value={home} />
          {homeQr && <QrPopover src={homeQr} name={`qr-${value}`} />}
        </div>
      </div>
      <form
        onSubmit={(e) => {
          e.preventDefault();
          const link = build(input);
          setInvalid(link === null);
          setBuilt(link);
        }}
      >
        <label className="label" htmlFor="aff-url">
          {t("Link tới trang bất kỳ của cửa hàng")}
        </label>
        <div className="flex gap-2">
          <input id="aff-url" className="input" value={input} onChange={(e) => setInput(e.target.value)} placeholder={t("Dán địa chỉ trang sản phẩm hoặc danh mục")} />
          <button type="submit" className="btn-outline shrink-0">
            {t("Tạo link")}
          </button>
        </div>
        {invalid && <p className="mt-2 text-sm text-danger">{t("Hãy dùng địa chỉ một trang của cửa hàng này.")}</p>}
        {built && (
          <div className="mt-3 flex gap-2">
            <input className="input font-mono" readOnly value={built} aria-label={t("Link giới thiệu")} onFocus={(e) => e.target.select()} />
            <CopyButton value={built} />
          </div>
        )}
      </form>
    </div>
  );
}

/** "QR" button opening the code (PNG data URL) with a download link, in a popover (top layer: never clipped by a scrolling table). */
function QrPopover({ src, name }: { src: string; name: string }) {
  const t = useT();
  const id = useId();
  return (
    <>
      <button type="button" className="btn-outline shrink-0" popoverTarget={id} title={t("Mã QR")}>
        <QrCode className="size-4" /> <span className="sr-only sm:not-sr-only">QR</span>
      </button>
      <div id={id} popover="auto" className="card m-auto w-64 space-y-3 p-4 shadow-xl backdrop:bg-black/30">
        {/* eslint-disable-next-line @next/next/no-img-element -- data URL generated on the server */}
        <img src={src} alt={t("Mã QR")} className="aspect-square w-full" />
        <a className="btn-outline w-full justify-center" href={src} download={`${name}.png`}>
          <Download className="size-4" /> {t("Tải về")}
        </a>
      </div>
    </>
  );
}

/** url = {this site}/go/{code}; qr = PNG data URL; lastOpened = formatted date of the last open. */
export type ShortLinkRow = AffiliateShortLink & { url: string; qr: string; lastOpened: string | null };

/** Short links /go/{code} with their QR codes: create (a page of this store), copy, delete. */
export function AffiliateShortLinks({ links }: { links: ShortLinkRow[] }) {
  const t = useT();
  const [pending, start] = useTransition();
  const [message, setMessage] = useState<Message>(null);
  const [created, setCreated] = useState<string | null>(null);
  const origin = useSyncExternalStore(
    () => () => {},
    () => window.location.origin,
    () => "",
  );

  return (
    <div id="short-links" className="card space-y-4 p-6">
      <div>
        <h3 className="font-sans text-base font-semibold">{t("Link rút gọn và mã QR")}</h3>
        <p className="mt-1 text-sm text-muted">{t("Link rút gọn dễ chia sẻ trong bài đăng, video và ấn phẩm in. Mỗi bài đăng một link riêng để biết bài nào mang lại lượt truy cập.")}</p>
      </div>
      <form
        className="grid gap-4 sm:grid-cols-[2fr_1fr_1fr_auto] sm:items-end"
        onSubmit={(e) => {
          e.preventDefault();
          const form = e.currentTarget;
          const values = formValues(form);
          // Only pages of this store; the API gets the path (it never trusts another host).
          let path: string | null = null;
          try {
            const url = new URL(values.url.trim() || "/", origin);
            if (url.origin === origin) path = url.pathname + url.search + url.hash;
          } catch {
            path = null;
          }
          if (!path) {
            setMessage({ ok: false, text: t("Hãy dùng địa chỉ một trang của cửa hàng này.") });
            return;
          }
          start(async () => {
            const result = await createAffiliateShortLink({ url: path, name: values.name, source: values.source });
            if (result.ok) {
              form.reset();
              setCreated(result.data.code);
              setMessage({ ok: true, text: t("Link rút gọn đã sẵn sàng: sao chép hoặc tải mã QR bên dưới.") });
            } else {
              setMessage({ ok: false, text: result.error });
            }
          });
        }}
      >
        <div>
          <label className="label" htmlFor="sl-url">
            {t("Trang của cửa hàng")}
          </label>
          <input id="sl-url" name="url" className="input" maxLength={2000} placeholder={t("Dán địa chỉ trang sản phẩm hoặc danh mục")} />
        </div>
        <div>
          <label className="label" htmlFor="sl-name">
            {t("Tên (không bắt buộc)")}
          </label>
          <input id="sl-name" name="name" className="input" maxLength={200} placeholder={t("Bài Facebook 12/12")} />
        </div>
        <div>
          <label className="label" htmlFor="sl-source">
            {t("Nguồn (không bắt buộc)")}
          </label>
          <input id="sl-source" name="source" className="input" maxLength={100} placeholder="facebook" />
        </div>
        <SubmitButton pending={pending} className="py-2.5">
          {t("Tạo link rút gọn")}
        </SubmitButton>
      </form>
      {message && <p className={message.ok ? "alert-success" : "alert-error"}>{message.text}</p>}
      {links.length > 0 && (
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead className="border-b border-line text-left text-muted">
              <tr>
                <th className="py-3 pr-4 font-medium">{t("Link rút gọn")}</th>
                <th className="py-3 pr-4 font-medium">{t("Trang đích")}</th>
                <th className="py-3 pr-4 text-right font-medium">{t("Lượt mở")}</th>
                <th className="py-3 font-medium">
                  <span className="sr-only">{t("Thao tác")}</span>
                </th>
              </tr>
            </thead>
            <tbody className="divide-y divide-line">
              {links.map((link) => (
                <tr key={link.id} className={`align-top ${link.code === created ? "bg-stone-50" : ""}`}>
                  <td className="py-3 pr-4">
                    <span className="font-mono">{link.url.replace(/^https?:\/\//, "")}</span>
                    {link.name && <span className="block text-muted">{link.name}</span>}
                  </td>
                  <td className="max-w-64 py-3 pr-4">
                    <span className="block truncate font-mono" title={link.path}>
                      {link.path}
                    </span>
                    {link.source && <span className="block text-muted">utm_source={link.source}</span>}
                  </td>
                  <td className="whitespace-nowrap py-3 pr-4 text-right">
                    {link.clicks}
                    {link.lastOpened && <span className="block text-muted">{link.lastOpened}</span>}
                  </td>
                  <td className="py-3">
                    <div className="flex justify-end gap-2">
                      <CopyButton value={link.url} />
                      <QrPopover src={link.qr} name={`qr-${link.code}`} />
                      <button
                        type="button"
                        className="btn-ghost shrink-0 text-danger"
                        title={t("Xoá")}
                        aria-label={t("Xoá")}
                        disabled={pending}
                        onClick={() => {
                          if (!confirm(t("Xoá link rút gọn này? Link đã chia sẻ sẽ chỉ dẫn về trang chủ."))) return;
                          start(async () => {
                            const result = await deleteAffiliateShortLink(link.id);
                            setMessage(result.ok ? null : { ok: false, text: result.error });
                          });
                        }}
                      >
                        <Trash2 className="size-4" />
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
