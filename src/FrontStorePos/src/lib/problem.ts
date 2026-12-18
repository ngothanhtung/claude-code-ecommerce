import { t } from "@/lib/i18n"
import type { NativeResponse } from "@/lib/native"

/** An HTTP error answer of the POS API (ProblemDetails with a stable `code`). */
export class ApiProblem extends Error {
  readonly status: number
  readonly code: string | null
  readonly data: Record<string, unknown>

  constructor(status: number, code: string | null, message: string, data: Record<string, unknown> = {}) {
    super(message)
    this.name = "ApiProblem"
    this.status = status
    this.code = code
    this.data = data
  }
}

/** No answer from the server (network down, timeout); the request may or may not have been processed. */
export class NetworkError extends Error {
  readonly kind: string

  constructor(kind: string, message: string) {
    super(message)
    this.name = "NetworkError"
    this.kind = kind
  }
}

function fallbackMessage(status: number) {
  if (status === 429) return t("Thao tác quá nhanh, thử lại sau ít phút.")
  if (status >= 500) return t("Máy chủ gặp lỗi, thử lại sau.")
  if (status === 404) return t("Không tìm thấy.")
  if (status === 403) return t("Không có quyền.")
  return t("Yêu cầu không hợp lệ.")
}

export function problemOf(response: NativeResponse): ApiProblem {
  let data: Record<string, unknown> = {}
  try {
    data = JSON.parse(response.body) as Record<string, unknown>
  } catch {
    // not JSON (proxy error page…)
  }
  const code = typeof data.code === "string" ? data.code : null
  const errors = data.errors && typeof data.errors === "object" ? Object.values(data.errors as Record<string, string[]>).flat() : []
  const title = typeof data.title === "string" && data.title !== code ? data.title : null
  const message = errors[0] ?? (typeof data.detail === "string" ? data.detail : null) ?? title ?? fallbackMessage(response.status)
  return new ApiProblem(response.status, code, message, data)
}

/** Text to show for any error thrown by the API layer. */
export function errorMessage(error: unknown): string {
  if (error instanceof ApiProblem || error instanceof NetworkError) return error.message
  if (error instanceof Error) return error.message
  return t("Đã có lỗi xảy ra.")
}
