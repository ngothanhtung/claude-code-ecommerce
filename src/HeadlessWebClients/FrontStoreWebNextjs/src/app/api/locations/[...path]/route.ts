import { NextResponse } from "next/server";
import { STORE_API_BASE } from "@/lib/session-cookies";

/** Only the public location lists of the Store API (used by the address forms in the browser). */
const ALLOWED = [/^countries$/, /^countries\/[A-Za-z]{2,3}\/states-provinces$/, /^states-provinces\/\d+\/districts$/];

export async function GET(_request: Request, { params }: RouteContext<"/api/locations/[...path]">) {
  const path = (await params).path.join("/");
  if (!ALLOWED.some((re) => re.test(path))) {
    return NextResponse.json({ title: "Not found" }, { status: 404 });
  }
  const res = await fetch(`${STORE_API_BASE}/${path}`, { next: { revalidate: 3600 } });
  return NextResponse.json(await res.json(), { status: res.status, headers: { "Cache-Control": "public, max-age=3600" } });
}
