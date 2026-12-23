use super::*;
use game_core::ground::{Drop, GroundRules, EXPIRED};

fn drop_of(item_id: u32, qty: u32) -> Drop {
    Drop {
        item_id,
        qty,
        element: 0,
        quality: 0,
        roll: 0,
        unlocked: false,
    }
}

#[test]
fn packets_round_trip() {
    let cat = Catalog::sample();
    let g = Ground::new(GroundRules::default());
    let p = g.place((2, 0), 7, (320, 576), 2000, &[drop_of(41, 137)]);
    let (map, rows) = client::ground_items(&items_body(&cat, &g, 2, &p.added)).unwrap();
    assert_eq!(map, 2);
    let r = &rows[0];
    assert_eq!(
        (r.id, r.item_id, r.name.as_str(), r.qty, r.x, r.y, r.owner),
        (p.added[0].id, 41, "Xu khóa", 137, 320, 576, 7)
    );
    assert!(r.protect_ms > 15_000 && r.protect_ms <= 16_000);
    assert!(r.expire_ms > 599_000 && r.expire_ms <= 600_000);
    assert_eq!(
        client::ground_remove(&remove_body(2, 5, EXPIRED)),
        Some((2, 5, EXPIRED))
    );
}
