//! Hoàn đồ của `MemoryStore` (`crate::restore`).

use game_core::admin::restore::RestoreSource;
use game_core::mail::{Mail, NewMail};

use super::MemoryStore;
use crate::restore::*;
use crate::{BoxFuture, StoreError};

impl RestoreStore for MemoryStore {
    fn restore_send(
        &self,
        mut rec: RestoreRecord,
        mail: NewMail,
    ) -> BoxFuture<'_, Result<Option<(RestoreRecord, Mail)>, StoreError>> {
        let mut list = self.restores.lock().unwrap();
        let r = if list
            .iter()
            .any(|x| x.source == rec.source && x.row_id == rec.row_id)
        {
            None
        } else {
            match self
                .mail
                .lock()
                .unwrap()
                .insert(rec.character_id, mail, rec.at)
            {
                None => None,
                Some(m) => {
                    rec.mail_id = Some(m.id);
                    list.push(rec.clone());
                    Some((rec, m))
                }
            }
        };
        Box::pin(async move { Ok(r) })
    }

    fn restores_of<'a>(
        &'a self,
        source: RestoreSource,
        ids: &'a [u64],
    ) -> BoxFuture<'a, Result<Vec<RestoreRecord>, StoreError>> {
        let r = self
            .restores
            .lock()
            .unwrap()
            .iter()
            .filter(|x| x.source == source && ids.contains(&x.row_id))
            .cloned()
            .collect();
        Box::pin(async move { Ok(r) })
    }
}
