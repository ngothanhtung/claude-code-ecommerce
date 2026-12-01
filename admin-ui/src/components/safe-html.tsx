import DOMPurify from "dompurify"
import { useMemo } from "react"
import { cn } from "@/lib/utils"

/** Renders stored rich text for preview. Content is sanitised in the browser as well, so HTML saved
 * before server-side sanitising existed cannot run script inside the admin. */
export function SafeHtml({ html, className }: { html: string | null | undefined; className?: string }) {
  const clean = useMemo(() => DOMPurify.sanitize(html ?? "", { USE_PROFILES: { html: true }, FORBID_TAGS: ["style", "form", "input"], FORBID_ATTR: ["style"] }), [html])
  return <div className={cn("rte-content", className)} dangerouslySetInnerHTML={{ __html: clean || "<p>—</p>" }} />
}
