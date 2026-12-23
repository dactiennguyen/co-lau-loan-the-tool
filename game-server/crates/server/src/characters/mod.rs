//! Tạo nhân vật; luật ở `game_core::characters` (`docs/rules/characters.md`).

use game_core::action::{CommonError, GameError};
use game_core::characters::{self, CharactersError};
use game_core::data::Catalog;
use game_core::items;
use game_core::model::{Appearance, Character};
use game_storage::{Store, StoreError};

pub async fn create(
    store: &dyn Store,
    cat: &Catalog,
    username: &str,
    name: &str,
    appearance: Appearance,
) -> Result<Character, GameError> {
    let character = characters::new_character(cat, username, name, appearance)?;
    match store
        .insert_character(character, items::starter_bag(cat))
        .await
    {
        Ok(c) => Ok(c),
        Err(StoreError::HasCharacter) => Err(CharactersError::HasCharacter.into()),
        Err(StoreError::NameTaken) => Err(CharactersError::NameTaken.into()),
        Err(e) => {
            tracing::error!("lỗi database: {e:?}");
            Err(CommonError::ServerError.into())
        }
    }
}

#[cfg(test)]
mod tests;
