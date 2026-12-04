//! Lời của Chế tạo ở Pháp sư. Câu: `crates/i18n/locales/craft/vi.toml`. Túi đầy khi nhận món: `GroundError::BagFull`
//! (cùng câu đo của game gốc).

use strum::EnumIter;

use crate::action::Msg;

/// Tên công thức, món lấy từ world.toml. `items`, `lost`: danh sách "số tên" đã ghép sẵn (`list_text`), như `amount`
/// của nghiệp vụ khác.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum CraftError {
    NoRecipe,
    /// Game gốc, `s2c/0` khi thiếu nguyên liệu hay Xu ở cửa sổ Chế tạo trang bị [Đo O1, phần sau dấu … chưa đọc được].
    LackGear,
    LevelToCraft {
        level: u16,
        recipe: String,
    },
    Lacking {
        items: String,
        recipe: String,
    },
    /// [Đo CR1] "Cần 20 Băng Tâm (đang có 2)".
    NeedMore {
        need: u16,
        item: String,
        have: u32,
    },
}

impl Msg for CraftError {
    fn key(&self) -> &'static str {
        match self {
            Self::NoRecipe => "craft.no_recipe",
            Self::LackGear => "craft.lack_gear",
            Self::LevelToCraft { .. } => "craft.level_to_craft",
            Self::Lacking { .. } => "craft.lacking",
            Self::NeedMore { .. } => "craft.need_more",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LevelToCraft { level, recipe } => {
                vec![("level", level.to_string()), ("recipe", recipe.clone())]
            }
            Self::Lacking { items, recipe } => {
                vec![("items", items.clone()), ("recipe", recipe.clone())]
            }
            Self::NeedMore { need, item, have } => vec![
                ("need", need.to_string()),
                ("item", item.clone()),
                ("have", have.to_string()),
            ],
            Self::NoRecipe | Self::LackGear => Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum CraftNotice {
    Received { item: String },
    ReceivedMany { qty: u16, item: String },
    Failed { recipe: String, lost: String },
}

impl Msg for CraftNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Received { .. } => "craft.received",
            Self::ReceivedMany { .. } => "craft.received_many",
            Self::Failed { .. } => "craft.failed",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Received { item } => vec![("item", item.clone())],
            Self::ReceivedMany { qty, item } => {
                vec![("qty", qty.to_string()), ("item", item.clone())]
            }
            Self::Failed { recipe, lost } => {
                vec![("recipe", recipe.clone()), ("lost", lost.clone())]
            }
        }
    }
}
