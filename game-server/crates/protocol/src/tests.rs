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

#[test]
fn lists_and_flags() {
    let mut r = Reader::new(&[2, 7, 9, 0, 1, 3, 0, 1]);
    assert_eq!(r.list_u8(|r| r.u8()), Some(vec![7, 9]));
    assert_eq!(r.list_u16(|r| r.u8()), Some(vec![3]));
    assert_eq!(r.flag(), Some(false));
    assert_eq!(r.flag(), Some(true));
    assert!(r.done());
    assert_eq!(Reader::new(&[2]).flag(), None, "chỉ 0 hoặc 1");
    assert_eq!(
        Reader::new(&[3, 1, 2]).list_u8(|r| r.u8()),
        None,
        "thiếu phần tử"
    );
}
