/**
 * Dialog header band: mirrors DialogFooter's own styling (edge-to-edge, border, muted background) so every
 * dialog reads as header / scrolling body / footer. pr-12 keeps long titles clear of the close (×) button.
 */
export const dialogHeaderBar = "-mx-4 -mt-4 rounded-t-xl border-b bg-muted/50 p-4 pr-12"

/** Scrolling body of an app dialog; tinted when it holds Section cards so they stand out (Medusa-style containers). */
export const dialogBody =
  "-mx-4 min-h-0 overflow-y-auto px-4 py-1 has-data-[slot=card]:-my-4 has-data-[slot=card]:bg-muted/40 has-data-[slot=card]:py-4"
