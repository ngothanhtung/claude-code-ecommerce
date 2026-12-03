import Image from "next/image";
import Link from "next/link";
import { ArrowRight } from "lucide-react";
import { DynamicIcon, type IconName } from "lucide-react/dynamic";
import { getT } from "@/lib/server-i18n";
import type { CarouselSlide, SpaceBarItem, Widget } from "@/lib/types";
import { ProductGrid } from "../product-card";

/** Storefront paths ("/thoi-trang-nu") open in the app; absolute URLs as plain links. */
function SmartLink({ href, className, children }: { href: string; className?: string; children: React.ReactNode }) {
  return href.startsWith("/") && !href.startsWith("//") ? (
    <Link href={href} className={className}>
      {children}
    </Link>
  ) : (
    <a href={href} className={className}>
      {children}
    </a>
  );
}

/** Lookbook panels, swipeable on phones (scroll-snap), three across on desktops. */
function Carousel({ items, label, seeMore }: { items: CarouselSlide[]; label: string; seeMore: string }) {
  return (
    <section className="container-page py-10" aria-label={label}>
      <ul className="-mx-4 flex snap-x snap-mandatory gap-4 overflow-x-auto px-4 pb-2 sm:mx-0 sm:px-0">
        {items.map((slide, i) => (
          <li
            key={`${slide.imageUrl}-${i}`}
            className="relative w-[85%] shrink-0 snap-start overflow-hidden rounded-2xl bg-ink md:w-[calc(50%-0.5rem)] lg:w-[calc(33.333%-0.667rem)]"
          >
            <Image src={slide.imageUrl} alt="" fill sizes="(min-width: 1024px) 33vw, (min-width: 768px) 50vw, 85vw" priority={i === 0} className="object-cover" />
            <div className="absolute inset-0 bg-gradient-to-t from-black/75 via-black/20 to-transparent" aria-hidden="true" />
            <div className="relative flex min-h-[26rem] flex-col justify-end gap-2 p-6 text-white">
              {slide.subCaption && <p className="text-sm text-white/85">{slide.subCaption}</p>}
              {slide.caption && <h2 className="max-w-[14ch] text-4xl font-semibold text-white">{slide.caption}</h2>}
              {slide.targetUrl && (
                <SmartLink href={slide.targetUrl} className="btn mt-3 self-start bg-white text-ink hover:bg-brand-soft">
                  {slide.linkText || seeMore}
                </SmartLink>
              )}
            </div>
          </li>
        ))}
      </ul>
    </section>
  );
}

function iconName(html: string | null): IconName | null {
  const match = html?.match(/data-lucide=["']([a-z0-9-]+)["']/i);
  return match ? (match[1].toLowerCase() as IconName) : null;
}

/** Small "why shop here" strip: icon (lucide name from the admin's icon HTML) or image, title, text. */
function SpaceBar({ items, label }: { items: SpaceBarItem[]; label: string }) {
  return (
    <section className="container-page py-8" aria-label={label}>
      <ul className="grid gap-6 border-y border-line py-8 sm:grid-cols-2 lg:grid-cols-4">
        {items.map((item, i) => {
          const icon = iconName(item.iconHtml);
          return (
            <li key={i} className="flex items-center gap-4">
              {icon ? (
                <span className="flex size-11 shrink-0 items-center justify-center rounded-full bg-brand-soft text-brand">
                  <DynamicIcon name={icon} className="size-5" />
                </span>
              ) : item.imageUrl ? (
                <Image src={item.imageUrl} alt="" width={44} height={44} className="size-11 shrink-0 rounded-full object-cover" />
              ) : null}
              <div>
                {item.title && <p className="text-sm font-semibold">{item.title}</p>}
                {item.description && <p className="text-sm text-muted">{item.description}</p>}
              </div>
            </li>
          );
        })}
      </ul>
    </section>
  );
}

/** Renders the widgets of one home page zone in their display order, like _WidgetInstances in the theme shop. */
export async function WidgetZone({ widgets }: { widgets: Widget[] }) {
  if (widgets.length === 0) return null;
  const { t } = await getT();
  const labels = { callForPricing: t("Liên hệ"), outOfStock: t("Hết hàng") };

  return (
    <>
      {widgets.map((widget) => {
        switch (widget.type) {
          case "CarouselWidget":
            return <Carousel key={widget.id} items={widget.content.items} label={widget.name} seeMore={t("Xem bộ sưu tập")} />;
          case "ProductWidget":
          case "SimpleProductWidget":
            return (
              <section key={widget.id} className="container-page py-10">
                <h2 className="mb-8 text-3xl font-semibold">{widget.name}</h2>
                <ProductGrid products={widget.content.products} labels={labels} />
              </section>
            );
          case "CategoryWidget": {
            const category = widget.content.category;
            return (
              <section key={widget.id} className="container-page py-10">
                <h2 className="mb-6 text-3xl font-semibold">{widget.name}</h2>
                <Link href={`/${category.slug}`} className="group relative flex aspect-[16/7] items-end overflow-hidden rounded-2xl bg-brand p-6">
                  {category.thumbnailUrl && (
                    <Image src={category.thumbnailUrl} alt="" fill sizes="(min-width: 1280px) 1216px, 100vw" className="object-cover transition-transform duration-500 group-hover:scale-105" />
                  )}
                  <span className="relative inline-flex items-center gap-2 rounded-full bg-white px-5 py-2.5 font-semibold text-ink">
                    {category.name} <ArrowRight className="size-4 transition-transform group-hover:translate-x-1" />
                  </span>
                </Link>
              </section>
            );
          }
          case "SpaceBarWidget":
            return <SpaceBar key={widget.id} items={widget.content.items} label={widget.name} />;
          case "HtmlWidget":
            // HTML is sanitised by the back office on save.
            return <section key={widget.id} className="container-page rich-text py-10" dangerouslySetInnerHTML={{ __html: widget.html }} />;
          default:
            return null;
        }
      })}
    </>
  );
}
