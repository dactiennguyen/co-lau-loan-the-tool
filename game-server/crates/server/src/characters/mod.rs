//! Tạo nhân vật; luật ở `game_core::characters` (`docs/rules/characters.md`).

use game_core::characters;
use game_core::data::Catalog;
use game_core::items;
use game_core::model::{Appearance, Character};
use game_storage::{Store, StoreError};

use game_core::action::CommonError;

pub async fn create(
    store: &dyn Store,
    cat: &Catalog,
    username: &str,
    name: &str,
    appearance: Appearance,
) -> Result<Character, String> {
    let character = characters::new_character(cat, username, name, appearance)?;
    match store
        .insert_character(character, items::starter_bag(cat))
        .await
    {
        Ok(c) => Ok(c),
        Err(StoreError::HasCharacter) => Err("Tài khoản đã có nhân vật".into()),
        Err(StoreError::NameTaken) => Err("Tên nhân vật đã có người dùng".into()),
        Err(e) => {
            eprintln!("lỗi database: {e:?}");
            Err(crate::text::tr(&CommonError::ServerError))
        }
    }
}

#[cfg(test)]
mod tests;
