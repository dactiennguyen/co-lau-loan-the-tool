//! In bảng `[smith]` với mọi số mặc định của `SmithRules::default()` (docs/rules/smith.md#dữ-liệu), để
//! `tools/smith-to-toml.py` chép vào `data/world.toml`. Tham số đầu là `npc` của Pháp sư (mặc định trong code là 0).
//!
//!     cargo run -q -p game-core --example smith-defaults -- 161
//!
//! Mảng các bảng (`steps`, `plus_cap`…) in mỗi dòng một bảng inline cho dễ đọc; bảng con (`split`, `spirit`) in thành
//! `[smith.split]`, `[smith.spirit]` sau các khoá thường.

use game_core::smith::SmithRules;
use toml::{Table, Value};

fn is_table_array(v: &Value) -> bool {
    matches!(v, Value::Array(a) if !a.is_empty() && a.iter().all(Value::is_table))
}

fn emit(path: &str, t: &Table, out: &mut String) {
    out.push_str(&format!("[{path}]\n"));
    for (k, v) in t {
        if v.is_table() {
            continue;
        }
        if is_table_array(v) {
            out.push_str(&format!("{k} = [\n"));
            for row in v.as_array().into_iter().flatten() {
                out.push_str(&format!("  {row},\n"));
            }
            out.push_str("]\n");
        } else {
            out.push_str(&format!("{k} = {v}\n"));
        }
    }
    for (k, v) in t {
        if let Value::Table(sub) = v {
            out.push('\n');
            emit(&format!("{path}.{k}"), sub, out);
        }
    }
}

fn main() {
    let npc = std::env::args()
        .nth(1)
        .map(|a| a.parse::<u32>().expect("npc là số"))
        .unwrap_or(0);
    let rules = SmithRules {
        npc,
        ..SmithRules::default()
    };
    let Value::Table(t) = Value::try_from(&rules).expect("SmithRules ra TOML được") else {
        panic!("SmithRules phải là một bảng");
    };
    let mut out = String::new();
    emit("smith", &t, &mut out);
    // Đọc lại đúng bằng `rules` thì mới in.
    let back: Table = toml::from_str(&out).expect("TOML vừa in đọc lại được");
    let back: SmithRules = back["smith"]
        .clone()
        .try_into()
        .expect("đúng dạng SmithRules");
    assert_eq!(back, rules, "TOML vừa in phải đọc lại ra đúng số mặc định");
    print!("{out}");
}
