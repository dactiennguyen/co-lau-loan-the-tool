//! Bạn bè của `MemoryStore`: cùng luật với PostgreSQL (migration 0020).

use game_core::friends::{Added, Friend};

use super::MemoryStore;
use crate::{BoxFuture, FriendStore, StoreError};

impl FriendStore for MemoryStore {
    fn friends(&self, owner: i64) -> BoxFuture<'_, Result<Vec<Friend>, StoreError>> {
        let m = self.inner.lock().unwrap();
        let list = m
            .friends
            .get(&owner)
            .into_iter()
            .flatten()
            .filter_map(|id| m.characters.iter().find(|c| c.id == *id))
            .map(|c| Friend {
                id: c.id,
                name: c.name.clone(),
                level: c.level,
            })
            .collect();
        Box::pin(async move { Ok(list) })
    }

    fn add_friend(
        &self,
        owner: i64,
        friend: i64,
        max: usize,
    ) -> BoxFuture<'_, Result<Added, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let r = match m.characters.iter().find(|c| c.id == friend) {
            None => Added::NoSuchCharacter,
            Some(c) => {
                let name = c.name.clone();
                let list = m.friends.entry(owner).or_default();
                if list.contains(&friend) {
                    Added::Already(name)
                } else if list.len() >= max {
                    Added::Full
                } else {
                    list.push(friend);
                    Added::Added(name)
                }
            }
        };
        Box::pin(async move { Ok(r) })
    }

    fn remove_friend(
        &self,
        owner: i64,
        friend: i64,
    ) -> BoxFuture<'_, Result<Option<String>, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let had = m.friends.get_mut(&owner).is_some_and(|list| {
            let n = list.len();
            list.retain(|id| *id != friend);
            list.len() != n
        });
        let name = had
            .then(|| {
                m.characters
                    .iter()
                    .find(|c| c.id == friend)
                    .map(|c| c.name.clone())
            })
            .flatten();
        Box::pin(async move { Ok(name) })
    }

    fn character_name(&self, id: i64) -> BoxFuture<'_, Result<Option<String>, StoreError>> {
        let name = self
            .inner
            .lock()
            .unwrap()
            .characters
            .iter()
            .find(|c| c.id == id)
            .map(|c| c.name.clone());
        Box::pin(async move { Ok(name) })
    }
}
