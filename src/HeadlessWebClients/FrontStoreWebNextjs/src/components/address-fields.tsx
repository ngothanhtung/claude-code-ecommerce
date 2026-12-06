"use client";

import { useEffect, useState } from "react";
import type { AddressInput, Country, Region } from "@/lib/types";
import { useT } from "./i18n-provider";

export type AddressDraft = Omit<AddressInput, "stateOrProvinceId"> & { stateOrProvinceId: number | null };

export function emptyAddress(countries: Country[]): AddressDraft {
  const country = countries.find((c) => c.id === "VN") ?? countries[0];
  return { contactName: "", phone: "", addressLine1: "", addressLine2: "", countryId: country?.id ?? "", stateOrProvinceId: null, districtId: null, city: "", zipCode: "" };
}

/** True when the draft has every field its country requires. */
export function isAddressComplete(a: AddressDraft, countries: Country[]): a is AddressInput {
  const country = countries.find((c) => c.id === a.countryId);
  return Boolean(
    a.contactName.trim() && a.phone.trim() && a.addressLine1.trim() && a.countryId && a.stateOrProvinceId && (!country?.isDistrictEnabled || a.districtId),
  );
}

const cache = new Map<string, Promise<Region[]>>();
function loadRegions(path: string) {
  if (!cache.has(path)) {
    cache.set(
      path,
      fetch(`/api/locations/${path}`).then((r) => (r.ok ? r.json() : [])),
    );
  }
  return cache.get(path)!;
}

/** Regions of a location path (countries/VN/states-provinces), loaded through /api/locations. */
export function useRegions(path: string | null) {
  const [state, setState] = useState<{ path: string | null; regions: Region[] }>({ path: null, regions: [] });
  useEffect(() => {
    if (!path) return;
    let active = true;
    loadRegions(path).then((regions) => active && setState({ path, regions }));
    return () => {
      active = false;
    };
  }, [path]);
  return path && state.path === path ? state.regions : [];
}

export function AddressFields({ value, onChange, countries, idPrefix = "address" }: { value: AddressDraft; onChange: (value: AddressDraft) => void; countries: Country[]; idPrefix?: string }) {
  const t = useT();
  const country = countries.find((c) => c.id === value.countryId);
  const states = useRegions(value.countryId ? `countries/${value.countryId}/states-provinces` : null);
  const districts = useRegions(country?.isDistrictEnabled && value.stateOrProvinceId ? `states-provinces/${value.stateOrProvinceId}/districts` : null);
  const set = (changes: Partial<AddressDraft>) => onChange({ ...value, ...changes });
  const id = (name: string) => `${idPrefix}-${name}`;

  return (
    <div className="grid gap-4 sm:grid-cols-2">
      <div>
        <label className="label" htmlFor={id("name")}>
          {t("Họ tên người nhận")}
        </label>
        <input id={id("name")} className="input" required autoComplete="name" value={value.contactName} onChange={(e) => set({ contactName: e.target.value })} />
      </div>
      <div>
        <label className="label" htmlFor={id("phone")}>
          {t("Số điện thoại")}
        </label>
        <input id={id("phone")} className="input" required type="tel" autoComplete="tel" value={value.phone} onChange={(e) => set({ phone: e.target.value })} />
      </div>
      <div className="sm:col-span-2">
        <label className="label" htmlFor={id("line1")}>
          {t("Địa chỉ")}
        </label>
        <input
          id={id("line1")}
          className="input"
          required
          autoComplete="address-line1"
          placeholder={t("Số nhà, tên đường")}
          value={value.addressLine1}
          onChange={(e) => set({ addressLine1: e.target.value })}
        />
      </div>
      {countries.length > 1 && (
        <div>
          <label className="label" htmlFor={id("country")}>
            {t("Quốc gia")}
          </label>
          <select id={id("country")} className="input" value={value.countryId} onChange={(e) => set({ countryId: e.target.value, stateOrProvinceId: null, districtId: null })}>
            {countries.map((c) => (
              <option key={c.id} value={c.id}>
                {c.name}
              </option>
            ))}
          </select>
        </div>
      )}
      <div>
        <label className="label" htmlFor={id("state")}>
          {t("Tỉnh / thành phố")}
        </label>
        <select
          id={id("state")}
          className="input"
          required
          value={value.stateOrProvinceId ?? ""}
          onChange={(e) => set({ stateOrProvinceId: e.target.value ? Number(e.target.value) : null, districtId: null })}
        >
          <option value="">{t("Chọn…")}</option>
          {states.map((s) => (
            <option key={s.id} value={s.id}>
              {s.name}
            </option>
          ))}
        </select>
      </div>
      {country?.isDistrictEnabled && (
        <div>
          <label className="label" htmlFor={id("district")}>
            {t("Phường / xã")}
          </label>
          <select
            id={id("district")}
            className="input"
            required
            disabled={!value.stateOrProvinceId}
            value={value.districtId ?? ""}
            onChange={(e) => set({ districtId: e.target.value ? Number(e.target.value) : null })}
          >
            <option value="">{t("Chọn…")}</option>
            {districts.map((d) => (
              <option key={d.id} value={d.id}>
                {d.name}
              </option>
            ))}
          </select>
        </div>
      )}
      {country?.isCityEnabled && (
        <div>
          <label className="label" htmlFor={id("city")}>
            {t("Thành phố")}
          </label>
          <input id={id("city")} className="input" autoComplete="address-level2" value={value.city ?? ""} onChange={(e) => set({ city: e.target.value })} />
        </div>
      )}
      {country?.isZipCodeEnabled && (
        <div>
          <label className="label" htmlFor={id("zip")}>
            {t("Mã bưu chính")}
          </label>
          <input id={id("zip")} className="input" autoComplete="postal-code" value={value.zipCode ?? ""} onChange={(e) => set({ zipCode: e.target.value })} />
        </div>
      )}
    </div>
  );
}
