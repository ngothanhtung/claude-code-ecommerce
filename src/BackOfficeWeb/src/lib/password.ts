import { t } from "@/lib/i18n"

/** Same rule as the server's StaffPasswordValidator: at least 8 characters with a letter and a digit. Null when fine. */
export function staffPasswordProblem(password: string): string | undefined {
  if (password.length < 8 || !/\p{L}/u.test(password) || !/\d/.test(password)) return t("Mật khẩu nhân sự cần ít nhất 8 ký tự, gồm cả chữ và số.")
  return undefined
}
