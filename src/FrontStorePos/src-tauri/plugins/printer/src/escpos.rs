//! ESC/POS byte sequences. Receipts are printed as images (`GS v 0`), so Vietnamese text, logos and QR codes come
//! out the same on every printer whatever code pages it has.

const ESC: u8 = 0x1B;
const GS: u8 = 0x1D;

/// Rows sent per `GS v 0` command: small enough for the receive buffer of cheap printers.
const BAND_ROWS: usize = 240;
/// 80 mm printers have 576 dots, 58 mm 384; wider limits leave room for 104 mm models.
pub const MAX_WIDTH_DOTS: u32 = 832;
pub const MAX_HEIGHT_DOTS: u32 = 30_000;

/// Which pin of the drawer port kicks the drawer (most drawers use pin 2).
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum DrawerPin {
    Pin2,
    Pin5,
}

impl DrawerPin {
    pub fn from_number(pin: u8) -> Result<Self, String> {
        match pin {
            2 => Ok(Self::Pin2),
            5 => Ok(Self::Pin5),
            _ => Err(format!("drawer pin must be 2 or 5, not {pin}")),
        }
    }
}

/// `ESC @`: resets the printer (clears modes left by another program).
pub fn init() -> Vec<u8> {
    vec![ESC, b'@']
}

fn check_width(width_dots: u32) -> Result<(), String> {
    if width_dots == 0 || !width_dots.is_multiple_of(8) || width_dots > MAX_WIDTH_DOTS {
        return Err(format!("width must be a multiple of 8 up to {MAX_WIDTH_DOTS} dots, not {width_dots}"));
    }
    Ok(())
}

/// A 1-bit image, rows top to bottom, 8 dots per byte, most significant bit left, 1 = black.
pub fn raster(width_dots: u32, height: u32, data: &[u8]) -> Result<Vec<u8>, String> {
    check_width(width_dots)?;
    if height == 0 || height > MAX_HEIGHT_DOTS {
        return Err(format!("height must be 1 to {MAX_HEIGHT_DOTS} dots, not {height}"));
    }
    let row_bytes = (width_dots / 8) as usize;
    if data.len() != row_bytes * height as usize {
        return Err(format!("image has {} bytes, expected {} ({} x {})", data.len(), row_bytes * height as usize, width_dots, height));
    }
    let mut out = Vec::with_capacity(data.len() + data.len() / (row_bytes * BAND_ROWS) * 8 + 8);
    for band in data.chunks(row_bytes * BAND_ROWS) {
        let rows = band.len() / row_bytes;
        // GS v 0 m xL xH yL yH: m = 0 normal size, x in bytes, y in dots
        out.extend_from_slice(&[GS, b'v', b'0', 0, (row_bytes & 0xFF) as u8, (row_bytes >> 8) as u8, (rows & 0xFF) as u8, (rows >> 8) as u8]);
        out.extend_from_slice(band);
    }
    Ok(out)
}

/// Feeds the printed part past the cutter, then `GS V 1` (partial cut: the receipt stays hanging, nothing falls).
pub fn cut() -> Vec<u8> {
    vec![ESC, b'd', 4, GS, b'V', 1]
}

/// `ESC p m t1 t2`: a 50 ms on / 500 ms off pulse on the chosen pin.
pub fn drawer(pin: DrawerPin) -> Vec<u8> {
    let m = match pin {
        DrawerPin::Pin2 => 0,
        DrawerPin::Pin5 => 1,
    };
    vec![ESC, b'p', m, 25, 250]
}

/// One print job: reset, image, optional cut and drawer kick (after the image, so the drawer opens as the receipt
/// comes out).
pub fn job(width_dots: u32, height: u32, data: &[u8], cut_paper: bool, drawer_pin: Option<DrawerPin>) -> Result<Vec<u8>, String> {
    let mut out = init();
    out.extend(raster(width_dots, height, data)?);
    if cut_paper {
        out.extend(cut());
    }
    if let Some(pin) = drawer_pin {
        out.extend(drawer(pin));
    }
    Ok(out)
}

/// A pattern needing no fonts: a frame at the printable edges, a ruler every 8 mm and diagonal stripes. Shows the
/// paper width is right (frame complete, nothing cut off) and the print head prints every dot.
pub fn test_pattern(width_dots: u32) -> Result<(u32, Vec<u8>), String> {
    let height: u32 = 200;
    check_width(width_dots)?;
    let row_bytes = (width_dots / 8) as usize;
    let mut data = vec![0u8; row_bytes * height as usize];
    let mut set = |x: u32, y: u32| data[y as usize * row_bytes + (x / 8) as usize] |= 0x80 >> (x % 8);
    for y in 0..height {
        for x in 0..width_dots {
            let frame = x < 3 || x >= width_dots - 3 || y < 3 || y >= height - 3;
            let ruler = y < 24 && x % 64 < 3;
            let stripe = y >= 40 && y < height - 20 && (x + y) % 24 < 4;
            if frame || ruler || stripe {
                set(x, y);
            }
        }
    }
    Ok((height, data))
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn raster_header_has_width_in_bytes_and_height_in_dots() {
        let data = vec![0xAA; 72 * 10];
        let bytes = raster(576, 10, &data).unwrap();
        assert_eq!(&bytes[..8], &[0x1D, b'v', b'0', 0, 72, 0, 10, 0]);
        assert_eq!(bytes.len(), 8 + data.len());
        assert_eq!(&bytes[8..], &data[..]);
    }

    #[test]
    fn tall_images_are_sent_in_bands() {
        let data = vec![0xFF; 48 * 500];
        let bytes = raster(384, 500, &data).unwrap();
        // 240 + 240 + 20 rows
        assert_eq!(&bytes[..8], &[0x1D, b'v', b'0', 0, 48, 0, 240, 0]);
        let second = 8 + 48 * 240;
        assert_eq!(&bytes[second..second + 8], &[0x1D, b'v', b'0', 0, 48, 0, 240, 0]);
        let third = second + 8 + 48 * 240;
        assert_eq!(&bytes[third..third + 8], &[0x1D, b'v', b'0', 0, 48, 0, 20, 0]);
        assert_eq!(bytes.len(), 3 * 8 + data.len());
    }

    #[test]
    fn bands_stay_under_256_rows_and_wide_rows_fit_one_byte() {
        let data = vec![0; 2 * 300];
        let bytes = super::raster(16, 300, &data).unwrap();
        // one band of 240 rows then 60
        assert_eq!(bytes[6..8], [240, 0]);
        let wide = vec![0; 104 * 2];
        let bytes = raster(832, 2, &wide).unwrap();
        assert_eq!(bytes[4..6], [104, 0]);
    }

    #[test]
    fn wrong_sizes_are_refused() {
        assert!(raster(570, 1, &[0; 72]).is_err());
        assert!(raster(576, 0, &[]).is_err());
        assert!(raster(576, 2, &[0; 72]).is_err());
        assert!(raster(1024, 1, &[0; 128]).is_err());
    }

    #[test]
    fn drawer_pulse_on_each_pin() {
        assert_eq!(drawer(DrawerPin::Pin2), [0x1B, b'p', 0, 25, 250]);
        assert_eq!(drawer(DrawerPin::Pin5), [0x1B, b'p', 1, 25, 250]);
        assert!(DrawerPin::from_number(3).is_err());
    }

    #[test]
    fn a_job_resets_prints_cuts_then_kicks_the_drawer() {
        let bytes = job(8, 1, &[0x80], true, Some(DrawerPin::Pin2)).unwrap();
        assert_eq!(
            bytes,
            [0x1B, b'@', 0x1D, b'v', b'0', 0, 1, 0, 1, 0, 0x80, 0x1B, b'd', 4, 0x1D, b'V', 1, 0x1B, b'p', 0, 25, 250]
        );
    }

    #[test]
    fn test_pattern_fills_the_paper_width() {
        let (height, data) = test_pattern(384).unwrap();
        assert_eq!(data.len(), 48 * height as usize);
        // frame: first row fully black, left and right edges set on a middle row
        assert!(data[..48].iter().all(|b| *b == 0xFF));
        let mid = 100 * 48;
        assert_eq!(data[mid] & 0x80, 0x80);
        assert_eq!(data[mid + 47] & 0x01, 0x01);
    }
}
