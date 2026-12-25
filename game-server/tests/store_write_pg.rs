//! `update_player` trên PostgreSQL chỉ ghi phần đổi của túi, đồ đang mặc, kỹ năng (`docs/rules/storage.md`): đọc lại
//! phải ra đúng những gì vừa ghi, kể cả đổi chỗ hai ô, xoá ô, tháo và mặc đồ.

use std::sync::{Arc, Mutex};

use game_core::model::{Account, BagItem, Character, Equipped, Player, SkillLevel};
use game_storage::{PgStore, Store};

fn item(slot: u8, item_id: u32, qty: u16) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty,
        ..Default::default()
    }
}

async fn read(store: &dyn Store, id: i64) -> Player {
    let got = Arc::new(Mutex::new(None));
    let out = got.clone();
    store
        .update_player(
            id,
            Box::new(move |p| *out.lock().unwrap() = Some(p.clone())),
        )
        .await
        .unwrap();
    let p = got.lock().unwrap().take();
    p.unwrap()
}

async fn write(store: &dyn Store, id: i64, f: impl FnOnce(&mut Player) + Send + 'static) -> Player {
    store.update_player(id, Box::new(f)).await.unwrap();
    read(store, id).await
}

#[tokio::test]
async fn only_changed_rows_are_written_and_read_back() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = PgStore::connect_with(&url, 2).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 1_000_000;
    let user = format!("ghi_{tag}");
    store
        .insert_account(Account {
            username: user.clone(),
            full_name: "Ghi Phần Đổi".into(),
            birth_date: "2000-01-01".into(),
            email: format!("{user}@example.com"),
            salt: [1; 16],
            hash: [2; 32],
            iterations: 1,
            locked_until: None,
            lock_reason: None,
            clone: false,
            email_verified_at: None,
        })
        .await
        .unwrap();
    let c = store
        .insert_character(
            Character {
                username: user.clone(),
                name: format!("Ghi {tag}"),
                element: 1,
                level: 1,
                hp: 100,
                map: 1,
                x: 90,
                y: 640,
                ..Default::default()
            },
            vec![item(0, 3, 1), item(1, 4, 1), item(2, 10001, 5)],
        )
        .await
        .unwrap();
    let id = c.id;
    let p = read(&store, id).await;
    assert_eq!(p.bag, vec![item(0, 3, 1), item(1, 4, 1), item(2, 10001, 5)]);

    // Đổi chỗ ô 0 và 1, sửa số lượng ô 2, thêm ô 40.
    let p = write(&store, id, |p| {
        p.bag = vec![
            item(0, 4, 1),
            item(1, 3, 1),
            item(2, 10001, 9),
            item(40, 47, 2),
        ];
    })
    .await;
    assert_eq!(
        p.bag,
        vec![
            item(0, 4, 1),
            item(1, 3, 1),
            item(2, 10001, 9),
            item(40, 47, 2)
        ]
    );

    // Hạn khoá EXP (Ẩn Binh Phù) có cột riêng.
    let p = write(&store, id, |p| {
        p.character.exp_lock_until = 1_900_000_000_000
    })
    .await;
    assert_eq!(p.character.exp_lock_until, 1_900_000_000_000);

    // Mặc món ở ô 1 (bỏ khỏi túi), xoá ô 40, học hai kỹ năng. Cấp + cao nhất: ràng buộc của bảng phải nhận (0077).
    let sword = Equipped {
        slot: 0,
        item_id: 3,
        durability: 50,
        locked: true,
        plus: game_core::smith::PLUS_MAX,
        ..Default::default()
    };
    let p = write(&store, id, move |p| {
        p.bag.retain(|i| i.slot != 1 && i.slot != 40);
        p.equipment = vec![sword];
        p.skills = vec![
            SkillLevel {
                skill_id: 1001,
                level: 1,
            },
            SkillLevel {
                skill_id: 1002,
                level: 2,
            },
        ];
    })
    .await;
    assert_eq!(p.bag, vec![item(0, 4, 1), item(2, 10001, 9)]);
    assert_eq!(p.equipment, vec![sword]);
    assert_eq!(p.skills.len(), 2);

    // Tháo đồ về ô 5, nâng một kỹ năng, quên kỹ năng kia, túi rỗng phần còn lại.
    let p = write(&store, id, move |p| {
        p.equipment.clear();
        p.bag = vec![BagItem::unequipped(5, &sword)];
        p.skills = vec![SkillLevel {
            skill_id: 1002,
            level: 3,
        }];
    })
    .await;
    assert_eq!(p.bag, vec![BagItem::unequipped(5, &sword)]);
    assert!(p.equipment.is_empty());
    assert_eq!(
        p.skills,
        vec![SkillLevel {
            skill_id: 1002,
            level: 3
        }]
    );

    // Không đổi gì: vẫn y nguyên.
    let again = write(&store, id, |_| {}).await;
    assert_eq!(again.bag, p.bag);
}
