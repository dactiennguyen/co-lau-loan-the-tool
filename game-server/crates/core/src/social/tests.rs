use super::*;

#[test]
fn op_and_reason_codes_follow_the_original() {
    assert_eq!(BlockOp::from_code(0), Some(BlockOp::List));
    assert_eq!(BlockOp::from_code(1), Some(BlockOp::Block));
    assert_eq!(BlockOp::from_code(2), Some(BlockOp::Unblock));
    assert_eq!(BlockOp::from_code(3), None);
    for op in [BlockOp::List, BlockOp::Block, BlockOp::Unblock] {
        assert_eq!(BlockOp::from_code(op.code()), Some(op));
    }
    // Thứ tự trên hộp: Spam, Xúc phạm, Lừa đảo, Khác; mã gửi 1, 2, 3, 0.
    assert_eq!(ReportReason::Spam.code(), 1);
    assert_eq!(ReportReason::Insult.code(), 2);
    assert_eq!(ReportReason::Scam.code(), 3);
    assert_eq!(ReportReason::Other.code(), 0);
    assert_eq!(ReportReason::from_code(4), None);
    for r in [
        ReportReason::Other,
        ReportReason::Spam,
        ReportReason::Insult,
        ReportReason::Scam,
    ] {
        assert_eq!(ReportReason::from_code(r.code()), Some(r));
    }
}

#[test]
fn self_block_and_self_report_are_refused() {
    assert_eq!(
        check_block(7, BlockOp::Block, 7),
        Err(SocialError::BlockSelf.into())
    );
    assert_eq!(check_block(7, BlockOp::Unblock, 7), Ok(()));
    assert_eq!(check_block(7, BlockOp::Block, 8), Ok(()));
    assert_eq!(check_report(7, 7), Err(SocialError::ReportSelf.into()));
    assert_eq!(check_report(7, 8), Ok(()));
}

#[test]
fn block_results_map_to_errors() {
    assert_eq!(block_error(&BlockResult::Done), None);
    assert_eq!(
        block_error(&BlockResult::Full),
        Some(SocialError::BlockFull { max: BLOCKS_MAX }.into())
    );
    assert_eq!(
        block_error(&BlockResult::NoSuchCharacter),
        Some(SocialError::NotFound.into())
    );
}

#[test]
fn the_block_list_is_sorted_by_name_then_id() {
    let b = |id: i64, name: &str| Blocked {
        id,
        name: name.into(),
    };
    let mut list = vec![b(3, "Cường"), b(2, "an"), b(1, "An"), b(4, "Bình")];
    order(&mut list);
    let ids: Vec<i64> = list.iter().map(|x| x.id).collect();
    assert_eq!(ids, vec![1, 2, 4, 3]);
}
