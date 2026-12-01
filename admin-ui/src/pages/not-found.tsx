import { Link } from "react-router"
import { Button } from "@/components/ui/button"

export function NotFoundPage() {
  return (
    <div className="grid place-items-center gap-3 py-24 text-center">
      <p className="text-5xl font-semibold text-muted-foreground">404</p>
      <p className="font-medium">Không tìm thấy trang này trong quản trị.</p>
      <Button render={<Link to="/" />}>Về bảng điều khiển</Button>
    </div>
  )
}
