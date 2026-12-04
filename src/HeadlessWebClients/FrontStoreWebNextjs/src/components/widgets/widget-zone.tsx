import Image from "next/image";
import Link from "next/link";
import { ArrowRight } from "lucide-react";
import { DynamicIcon, type IconName } from "lucide-react/dynamic";
import { getT } from "@/lib/server-i18n";
import { getWidgets, type ZoneKey } from "@/lib/widgets";
import type { CarouselSlide, HeroContent, SpaceBarItem, Widget } from "@/lib/types";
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

/**
 * Home page banner managed in the back office ("Banner đầu trang (hero)"). The home page shows it instead of
 * its built-in hero; the first one on the page gets the h1 and a priority image.
 */
export function HeroBanner({ hero, first = false, wrap = "container-page" }: { hero: HeroContent; first?: boolean; wrap?: string }) {
  const Heading = first ? "h1" : "h2";
  return (
    <section className="border-b border-line bg-brand-soft">
      <div className={`${wrap} grid items-center gap-10 py-14 md:py-20 ${hero.imageUrl ? "md:grid-cols-2" : ""}`}>
        <div>
          {hero.kicker && <p className="text-sm font-semibold uppercase tracking-[0.2em] text-brand">{hero.kicker}</p>}
          <Heading className="mt-4 text-4xl font-semibold sm:text-5xl lg:text-6xl">{hero.title}</Heading>
          {hero.description && <p className="mt-5 max-w-md whitespace-pre-line text-lg leading-8 text-stone-600">{hero.description}</p>}
          {hero.buttons.length > 0 && (
            <div className="mt-8 flex flex-wrap gap-3">
              {hero.buttons.map((button, i) => (
                <SmartLink key={`${button.url}-${i}`} href={button.url} className={`${i === 0 ? "btn-primary" : "btn-outline"} px-7 py-3`}>
                  {button.text}
                  {i === 0 && <ArrowRight className="size-4" />}
                </SmartLink>
              ))}
            </div>
          )}
        </div>
        {hero.imageUrl && (
          <div className="relative aspect-[4/3] overflow-hidden rounded-3xl bg-white shadow-sm md:aspect-square lg:aspect-[4/3]">
            <Image src={hero.imageUrl} alt="" fill priority={first} sizes="(min-width: 768px) 50vw, 100vw" className="object-cover" />
          </div>
        )}
      </div>
    </section>
  );
}

/** Lookbook panels, swipeable on phones (scroll-snap), three across on desktops. */
function Carousel({ items, label, seeMore, wrap }: { items: CarouselSlide[]; label: string; seeMore: string; wrap: string }) {
  return (
    <section className={`${wrap} py-10`} aria-label={label}>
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
function SpaceBar({ items, label, wrap }: { items: SpaceBarItem[]; label: string; wrap: string }) {
  return (
    <section className={`${wrap} py-8`} aria-label={label}>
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

/**
 * Renders widgets in their display order, like the WidgetZone view component of the theme shop. A widget placed in
 * several zones comes once per zone (same id), so keys include the zone. `inset`: the
 * zone sits inside a page that already has the page container (category, product, cart), so sections don't add
 * their own.
 */
export async function WidgetZone({ widgets, firstHero, inset = false }: { widgets: Widget[]; firstHero?: Widget; inset?: boolean }) {
  if (widgets.length === 0) return null;
  const { t } = await getT();
  const labels = { callForPricing: t("Liên hệ"), outOfStock: t("Hết hàng") };
  const wrap = inset ? "" : "container-page";

  return (
    <>
      {widgets.map((widget) => {
        switch (widget.type) {
          case "HeroWidget":
            return <HeroBanner key={`${widget.zone}:${widget.id}`} hero={widget.content} first={widget === firstHero} wrap={wrap} />;
          case "CarouselWidget":
            return <Carousel key={`${widget.zone}:${widget.id}`} items={widget.content.items} label={widget.name} seeMore={t("Xem bộ sưu tập")} wrap={wrap} />;
          case "ProductWidget":
          case "SimpleProductWidget":
            return (
              <section key={`${widget.zone}:${widget.id}`} className={`${wrap} py-10`}>
                <h2 className="mb-8 text-3xl font-semibold">{widget.name}</h2>
                <ProductGrid products={widget.content.products} labels={labels} />
              </section>
            );
          case "CategoryWidget": {
            const category = widget.content.category;
            return (
              <section key={`${widget.zone}:${widget.id}`} className={`${wrap} py-10`}>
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
            return <SpaceBar key={`${widget.zone}:${widget.id}`} items={widget.content.items} label={widget.name} wrap={wrap} />;
          case "RichTextWidget": {
            const layout = widget.content;
            const column = `${layout.width === "wide" ? "" : "mx-auto max-w-3xl"} ${layout.align === "center" ? "text-center [&_p]:mx-auto" : ""}`;
            return (
              <section key={`${widget.zone}:${widget.id}`} className={`${wrap} py-10`} aria-label={layout.showTitle ? undefined : widget.name}>
                <div className={layout.highlight ? "rounded-2xl bg-brand-soft px-6 py-8 sm:px-10" : ""}>
                  <div className={column}>
                    {layout.showTitle && <h2 className="mb-4 text-3xl font-semibold">{widget.name}</h2>}
                    {/* HTML is sanitised by the back office on save. */}
                    <div className="rich-text [&>:last-child]:mb-0" dangerouslySetInnerHTML={{ __html: widget.html }} />
                  </div>
                </div>
              </section>
            );
          }
          case "HtmlWidget":
            // HTML is sanitised by the back office on save.
            return <section key={`${widget.zone}:${widget.id}`} className={`${wrap} rich-text py-10`} dangerouslySetInnerHTML={{ __html: widget.html }} />;
          default:
            return null;
        }
      })}
    </>
  );
}

/** One zone of a page: `<WidgetSlot zone={ZONE.categoryTop} inset />`. Renders nothing when the zone is empty. */
export async function WidgetSlot({ zone, inset = false }: { zone: ZoneKey; inset?: boolean }) {
  const widgets = (await getWidgets())?.filter((w) => w.zone === zone) ?? [];
  return <WidgetZone widgets={widgets} inset={inset} />;
}
