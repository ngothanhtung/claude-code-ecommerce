import "server-only";

import { getCulture } from "./api";
import { langOf, translator } from "./i18n";

/** UI translator of the current request (server components, actions, metadata). */
export async function getT() {
  const culture = await getCulture();
  const lang = langOf(culture);
  return { t: translator(lang), lang, culture };
}
