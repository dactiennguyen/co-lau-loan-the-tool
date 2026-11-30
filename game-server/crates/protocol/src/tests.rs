use super::*;

#[cfg(feature = "io")]
#[tokio::test]
async fn a_frame_round_trips() {
    let payload = Writer::new().str("Nguyễn Văn An").u16(7).into_bytes();
    let mut wire = Vec::new();
    write_frame(&mut wire, c2s::LOGIN, &payload).await.unwrap();
    assert_eq!(&wire[..4], &((2 + payload.len()) as u32).to_be_bytes());
    let f = read_frame(&mut wire.as_slice()).await.unwrap();
    assert_eq!(f.opcode, c2s::LOGIN);
    let mut r = Reader::new(&f.payload);
    assert_eq!(r.str().as_deref(), Some("Nguyễn Văn An"));
    assert_eq!(r.u16(), Some(7));
    assert!(r.done());
}

#[cfg(feature = "io")]
#[tokio::test]
async fn bad_lengths_are_refused() {
    let wire = 1u32.to_be_bytes();
    assert!(matches!(
        read_frame(&mut &wire[..]).await,
        Err(FrameError::BadLength(1))
    ));
    let wire = (MAX_FRAME + 1).to_be_bytes();
    assert!(matches!(
        read_frame(&mut &wire[..]).await,
        Err(FrameError::BadLength(_))
    ));
    assert!(matches!(
        read_frame(&mut &[][..]).await,
        Err(FrameError::Closed)
    ));
}

#[test]
fn a_short_string_reads_as_none() {
    let mut r = Reader::new(&[0, 5, b'a', b'b']);
    assert_eq!(r.str(), None);
}
