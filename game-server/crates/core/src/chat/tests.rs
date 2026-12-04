use super::*;

#[test]
fn whitespace_is_collapsed_and_trimmed() {
    assert_eq!(
        clean("  chào \t\n  mọi   người  ").as_deref(),
        Ok("chào mọi người")
    );
    assert_eq!(clean("a\r\nb").as_deref(), Ok("a b"));
    assert_eq!(clean("Vie\u{0302}\u{0323}t").as_deref(), Ok("Việt"));
}

#[test]
fn empty_and_invisible_only_messages_are_refused() {
    let empty = Err(ChatError::Empty.into());
    assert_eq!(clean(""), empty);
    assert_eq!(clean("   \n\t "), empty);
    assert_eq!(clean("\u{200B}\u{FEFF}\u{202E}"), empty);
    assert_eq!(clean("a\u{200B}b").as_deref(), Ok("ab"));
}

#[test]
fn length_counts_characters_not_bytes() {
    assert_eq!(
        clean("\u{3164}\u{2800} \u{FFA0}"),
        Err(ChatError::Empty.into())
    );
    assert_eq!(clean("a\u{061C}b\u{E0041}"), Ok("ab".into()));
    assert_eq!(clean_lossy(&"x".repeat(70_000)).len(), ANNOUNCE_MAX_CHARS);
    let ok = "ệ".repeat(MAX_CHARS);
    assert_eq!(clean(&ok).as_deref(), Ok(ok.as_str()));
    assert_eq!(
        clean(&"a".repeat(MAX_CHARS + 1)),
        Err(ChatError::TooLong { max: 120 }.into())
    );
    let padded = format!("   {}   ", "a".repeat(MAX_CHARS));
    assert!(clean(&padded).is_ok());
}

#[test]
fn rate_limit_allows_a_burst_then_refills() {
    let t0 = Instant::now();
    let mut r = RateLimit::new(3, Duration::from_secs(2));
    assert!(r.allow(t0));
    assert!(r.allow(t0));
    assert!(r.allow(t0));
    assert!(!r.allow(t0));
    assert!(!r.allow(t0 + Duration::from_millis(1500)));
    assert!(r.allow(t0 + Duration::from_secs(3)));
    assert!(!r.allow(t0 + Duration::from_secs(3)));
    let later = t0 + Duration::from_secs(600);
    assert!(r.allow(later) && r.allow(later) && r.allow(later));
    assert!(!r.allow(later));
}

#[test]
fn world_chat_is_one_message_per_ten_seconds() {
    let t0 = Instant::now();
    let mut r = RateLimit::world();
    assert!(r.allow(t0));
    assert!(!r.allow(t0 + Duration::from_secs(9)));
    assert!(r.allow(t0 + Duration::from_secs(20)));
}
