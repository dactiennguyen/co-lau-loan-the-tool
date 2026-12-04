use super::*;
use game_core::characters::gain_exp;
use game_storage::MemoryStore;

#[tokio::test]
async fn exp_levels_up_and_gives_points() {
    let cat = Catalog::sample();
    let store = MemoryStore::default();
    let mut c = create(&store, &cat, "an", "Lý Công Uẩn", [0; 6])
        .await
        .unwrap();
    // Bảng mốc của game gốc: cấp 1 cần 50, cấp 2 cần 100, cấp 3 cần 150.
    assert_eq!(gain_exp(&mut c, 49, &cat), 0);
    assert_eq!((c.level, c.exp, c.points), (1, 49, 0));
    assert_eq!(gain_exp(&mut c, 201, &cat), 2);
    assert_eq!((c.level, c.exp, c.points, c.skill_points), (3, 100, 8, 2));
    let max = cat.max_level();
    c.level = max;
    gain_exp(&mut c, u64::MAX, &cat);
    assert_eq!((c.level, c.exp), (max, cat.exp_to_next(max)));
}

#[tokio::test]
async fn one_character_per_account_and_unique_names() {
    let cat = Catalog::sample();
    let store = MemoryStore::default();
    let c = create(&store, &cat, "an", "Lý Công Uẩn", [1, 0, 0, 0, 0, 1])
        .await
        .unwrap();
    // Lôi cấp 1: HP 4 × Thể Lực 10.
    assert_eq!((c.element, c.level, c.hp), (2, 1, 40));
    assert_eq!((c.map, c.x, c.y), (1, 200, 400));
    assert!(c.id > 0);
    assert_eq!(store.bag(c.id).await.unwrap(), items::starter_bag(&cat));
    assert_eq!(
        create(&store, &cat, "an", "Lê Lợi Lợi", [0; 6])
            .await
            .unwrap_err(),
        GameError::from(CharactersError::HasCharacter)
    );
    assert_eq!(
        create(&store, &cat, "binh", "LÝ CÔNG UẨN", [0; 6])
            .await
            .unwrap_err(),
        GameError::from(CharactersError::NameTaken)
    );
    assert!(create(&store, &cat, "binh", "Trần Quốc", [0; 6])
        .await
        .is_ok());
}
