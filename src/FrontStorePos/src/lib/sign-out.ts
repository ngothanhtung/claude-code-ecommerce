import { post, stopRefresh } from "@/lib/api"
import { queryClient } from "@/lib/query"
import { session } from "@/lib/session"

/** Records the sign-out on the server (best effort) and forgets the tokens. The shift stays open. */
export async function signOut() {
  stopRefresh()
  try {
    await post("auth/logout", undefined, { timeoutMs: 5_000 })
  } catch {
    // offline or token expired: signing out locally is enough
  }
  // A revoked device already went back to pairing (with its notice) while the logout call failed.
  if (session.get().stage === "signed-in") session.signedOut()
  queryClient.clear()
}
