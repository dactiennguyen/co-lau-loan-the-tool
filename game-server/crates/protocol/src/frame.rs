#[cfg(feature = "io")]
use tokio::io::{AsyncRead, AsyncReadExt, AsyncWrite, AsyncWriteExt};

use crate::MAX_FRAME;

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Frame {
    pub opcode: u16,
    pub payload: Vec<u8>,
}

#[derive(Debug)]
pub enum FrameError {
    /// Kết nối đóng đúng chỗ giữa hai gói.
    Closed,
    BadLength(u32),
    Io(std::io::Error),
}

impl From<std::io::Error> for FrameError {
    fn from(e: std::io::Error) -> Self {
        FrameError::Io(e)
    }
}

#[cfg(feature = "io")]
pub async fn read_frame<R: AsyncRead + Unpin>(r: &mut R) -> Result<Frame, FrameError> {
    let mut head = [0u8; 4];
    match r.read_exact(&mut head).await {
        Ok(_) => {}
        Err(e) if e.kind() == std::io::ErrorKind::UnexpectedEof => return Err(FrameError::Closed),
        Err(e) => return Err(e.into()),
    }
    let n = u32::from_be_bytes(head);
    if !(2..=MAX_FRAME).contains(&n) {
        return Err(FrameError::BadLength(n));
    }
    let mut body = vec![0u8; n as usize];
    r.read_exact(&mut body).await?;
    let opcode = u16::from_be_bytes([body[0], body[1]]);
    body.drain(..2);
    Ok(Frame {
        opcode,
        payload: body,
    })
}

#[cfg(feature = "io")]
pub async fn write_frame<W: AsyncWrite + Unpin>(
    w: &mut W,
    opcode: u16,
    payload: &[u8],
) -> std::io::Result<()> {
    let n = 2 + payload.len();
    if n > MAX_FRAME as usize {
        return Err(std::io::Error::new(
            std::io::ErrorKind::InvalidInput,
            "gói quá lớn",
        ));
    }
    let mut buf = Vec::with_capacity(4 + n);
    buf.extend_from_slice(&(n as u32).to_be_bytes());
    buf.extend_from_slice(&opcode.to_be_bytes());
    buf.extend_from_slice(payload);
    w.write_all(&buf).await?;
    w.flush().await
}
