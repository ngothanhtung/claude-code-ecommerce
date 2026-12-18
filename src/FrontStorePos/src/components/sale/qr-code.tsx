import { useEffect, useState } from "react"
import QRCode from "qrcode"

/** A QR code drawn in the app from the VietQR payload (no image service involved). */
export function QrImage({ payload, size = 280, className }: { payload: string; size?: number; className?: string }) {
  const [src, setSrc] = useState<string | null>(null)
  useEffect(() => {
    let cancelled = false
    QRCode.toDataURL(payload, { errorCorrectionLevel: "M", margin: 2, width: size }).then((url) => !cancelled && setSrc(url))
    return () => {
      cancelled = true
    }
  }, [payload, size])
  return src ? <img src={src} width={size} height={size} alt="VietQR" className={className} /> : <div style={{ width: size, height: size }} className={className} />
}
