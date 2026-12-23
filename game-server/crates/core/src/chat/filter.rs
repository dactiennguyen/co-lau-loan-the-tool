//! Lọc từ cấm (docs/rules/clan.md#lọc-từ-cấm): danh sách từ do quản trị sửa (khoá cấu hình `clan_rules`), so không phân
//! biệt hoa thường trên chữ đã đưa về NFC. Game gốc che từ cấm bằng `*` (docs/rules/chat.md); ở đây chat thay mỗi ký tự
//! của đoạn bằng [`MASK`] (lời không dài thêm), tên và cáo thị bị từ chối. Thuần: không biết kênh nào dùng, kênh Thế giới
//! hay tên nhân vật dùng lại được.
//!
//! Cách so [project đặt]:
//! - chữ và từ cấm cùng qua [`fold`]: chữ thường; `fold_tones` thì bỏ dấu tiếng Việt (cả đ → d);
//! - mặc định so **cả từ**: chữ tách thành các từ (chuỗi chữ cái, chữ số liền nhau), từ cấm nhiều từ phải khớp liền nhau
//!   ("con chó" khớp "Con  CHÓ" nhưng không khớp "concho");
//! - `joined` thì so thêm trên chuỗi chữ cái, chữ số đã bỏ mọi dấu cách, dấu chấm (bắt "đ.m", "v c l"): đoạn khớp phải bắt
//!   đầu ở đầu một từ, hết ở cuối một từ và qua ít nhất hai từ (không bắt "lồn" trong "lồng", "dm" trong "admin", "cc"
//!   trong "chiếc cốc"); vẫn dễ bắt nhầm hai từ lành ngắn liền nhau, nên mặc định tắt.

use std::sync::OnceLock;

use serde::{Deserialize, Serialize};
use unicode_normalization::char::is_combining_mark;
use unicode_normalization::UnicodeNormalization;

/// Ký tự thay cho mỗi ký tự của đoạn chat có từ cấm.
pub const MASK: char = '*';
/// Số từ cấm tối đa, độ dài tối đa một từ (ký tự).
pub const WORDS_MAX: usize = 500;
pub const WORD_CHARS_MAX: usize = 30;

/// Danh sách từ cấm và cách so.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct WordFilter {
    /// Từ cấm (một từ hay nhiều từ cách nhau bằng dấu cách).
    pub words: Vec<String>,
    /// Bỏ dấu tiếng Việt ở cả chữ và từ cấm trước khi so ("dit" bắt cả "địt"; nhưng "đĩ" cũng bắt "đi").
    pub fold_tones: bool,
    /// So thêm sau khi bỏ mọi dấu cách, dấu chấm giữa các chữ.
    pub joined: bool,
    /// Các từ cấm theo dạng so, tính lần so đầu tiên. Bản sao (`clone`) tính lại: sửa `words` trên một bản sao mới.
    #[serde(skip)]
    compiled: Compiled,
}

#[derive(Default)]
struct Compiled(OnceLock<Vec<Vec<String>>>);

impl Clone for Compiled {
    fn clone(&self) -> Self {
        Compiled::default()
    }
}

impl PartialEq for Compiled {
    fn eq(&self, _: &Self) -> bool {
        true
    }
}

impl Eq for Compiled {}

impl std::fmt::Debug for Compiled {
    fn fmt(&self, f: &mut std::fmt::Formatter<'_>) -> std::fmt::Result {
        f.write_str("Compiled")
    }
}

/// Một chữ (đã làm sạch) sau khi đưa về dạng so: chữ thường; `tones` = bỏ dấu (tách NFD, bỏ dấu kết hợp, đ → d).
pub fn fold(c: char, tones: bool, out: &mut String) {
    for l in c.to_lowercase() {
        if !tones {
            out.push(l);
        } else if l == 'đ' {
            out.push('d');
        } else {
            out.extend(std::iter::once(l).nfd().filter(|d| !is_combining_mark(*d)));
        }
    }
}

/// Chữ thuộc một từ: chữ cái, chữ số, dấu kết hợp còn rời (chữ đã NFC nên hiếm).
fn wordy(c: char) -> bool {
    c.is_alphanumeric() || is_combining_mark(c)
}

/// Một từ của chữ đem so: vị trí byte trong chữ gốc và dạng so.
struct Token {
    start: usize,
    end: usize,
    norm: String,
}

/// Một chữ của chuỗi `joined`: vị trí byte trong chữ gốc, đoạn của nó trong chuỗi dạng so, từ chứa nó.
struct Flat {
    start: usize,
    end: usize,
    from: usize,
    to: usize,
    token: usize,
}

/// Dạng so của một từ cấm (các từ của nó).
fn norm_of(word: &str, tones: bool) -> Vec<String> {
    let w: String = word.nfc().collect();
    tokens(&w, tones).into_iter().map(|t| t.norm).collect()
}

fn tokens(text: &str, tones: bool) -> Vec<Token> {
    let mut out: Vec<Token> = Vec::new();
    let mut open = false;
    for (i, c) in text.char_indices() {
        if !wordy(c) {
            open = false;
            continue;
        }
        if !open {
            out.push(Token {
                start: i,
                end: i,
                norm: String::new(),
            });
            open = true;
        }
        if let Some(t) = out.last_mut() {
            t.end = i + c.len_utf8();
            fold(c, tones, &mut t.norm);
        }
    }
    out
}

impl WordFilter {
    /// Danh sách và cách so (tạo mới, chưa tính dạng so).
    pub fn new(words: Vec<String>, fold_tones: bool, joined: bool) -> WordFilter {
        WordFilter {
            words,
            fold_tones,
            joined,
            compiled: Compiled::default(),
        }
    }

    /// Các từ cấm theo dạng so (bỏ từ không có chữ nào), tính một lần.
    fn entries(&self) -> &[Vec<String>] {
        self.compiled.0.get_or_init(|| {
            self.words
                .iter()
                .map(|w| norm_of(w, self.fold_tones))
                .filter(|e| !e.is_empty())
                .collect()
        })
    }

    /// Các đoạn (byte, trong `text`; `text` phải là NFC) có từ cấm, xếp tăng, đã gộp đoạn chồng nhau.
    pub fn find(&self, text: &str) -> Vec<(usize, usize)> {
        let entries = self.entries();
        if entries.is_empty() {
            return Vec::new();
        }
        let toks = tokens(text, self.fold_tones);
        let mut hits = Vec::new();
        for e in entries {
            if e.len() > toks.len() {
                continue;
            }
            for i in 0..=toks.len() - e.len() {
                if toks[i..i + e.len()]
                    .iter()
                    .zip(e)
                    .all(|(t, w)| t.norm == *w)
                {
                    hits.push((toks[i].start, toks[i + e.len() - 1].end));
                }
            }
        }
        if self.joined {
            self.find_joined(text, entries, &mut hits);
        }
        merge(hits)
    }

    /// Như [`WordFilter::find`] trên chuỗi các chữ đã bỏ dấu cách, dấu chấm: đoạn khớp phải từ đầu một từ tới cuối một từ
    /// khác (qua ít nhất hai từ; khớp trong một từ đã có cách so cả từ).
    fn find_joined(&self, text: &str, entries: &[Vec<String>], hits: &mut Vec<(usize, usize)>) {
        let mut chars: Vec<Flat> = Vec::new();
        let mut flat = String::new();
        let mut token = 0;
        let mut open = false;
        for (i, c) in text.char_indices() {
            if !wordy(c) {
                if open {
                    token += 1;
                }
                open = false;
                continue;
            }
            open = true;
            let from = flat.len();
            fold(c, self.fold_tones, &mut flat);
            chars.push(Flat {
                start: i,
                end: i + c.len_utf8(),
                from,
                to: flat.len(),
                token,
            });
        }
        let starts_token = |k: usize| k == 0 || chars[k - 1].token != chars[k].token;
        let ends_token = |k: usize| k + 1 == chars.len() || chars[k + 1].token != chars[k].token;
        for e in entries {
            let word = e.concat();
            if word.is_empty() {
                continue;
            }
            for (off, _) in flat.match_indices(word.as_str()) {
                let end = off + word.len();
                let (Ok(a), Ok(b)) = (
                    chars.binary_search_by_key(&off, |f| f.from),
                    chars.binary_search_by_key(&end, |f| f.to),
                ) else {
                    continue;
                };
                if chars[a].token != chars[b].token && starts_token(a) && ends_token(b) {
                    hits.push((chars[a].start, chars[b].end));
                }
            }
        }
    }

    /// Đoạn đầu tiên có từ cấm (như trong chữ đã đưa về NFC), để báo người chơi.
    pub fn first(&self, text: &str) -> Option<String> {
        let text: String = text.nfc().collect();
        self.find(&text)
            .first()
            .map(|&(a, b)| text[a..b].to_string())
    }

    /// `text` (đưa về NFC) với mỗi ký tự của đoạn có từ cấm thay bằng [`MASK`]: số ký tự không đổi.
    pub fn mask(&self, text: &str) -> String {
        let text: String = text.nfc().collect();
        let hits = self.find(&text);
        if hits.is_empty() {
            return text;
        }
        let mut out = String::with_capacity(text.len());
        let mut at = 0;
        for (a, b) in hits {
            out.push_str(&text[at..a]);
            out.extend(std::iter::repeat_n(MASK, text[a..b].chars().count()));
            at = b;
        }
        out.push_str(&text[at..]);
        out
    }

    /// Lỗi dữ liệu: số từ, độ dài, từ không có chữ, từ trùng (theo dạng so không bỏ dấu: "đm" và "dm" là hai từ, kể cả
    /// khi bật `fold_tones`).
    pub fn problems(&self, at: &str, out: &mut Vec<String>) {
        if self.words.len() > WORDS_MAX {
            out.push(format!("{at}: tối đa {WORDS_MAX} từ cấm"));
        }
        let mut seen = std::collections::BTreeSet::new();
        for w in &self.words {
            let norm = norm_of(w, false);
            if norm.is_empty() || w.chars().count() > WORD_CHARS_MAX {
                out.push(format!(
                    "{at}: từ cấm \"{w}\" phải có chữ cái hay chữ số, tối đa {WORD_CHARS_MAX} ký tự"
                ));
            } else if !seen.insert(norm.join(" ")) {
                out.push(format!("{at}: từ cấm \"{w}\" bị trùng"));
            }
        }
    }
}

/// Gộp các đoạn chồng hay chạm nhau.
fn merge(mut v: Vec<(usize, usize)>) -> Vec<(usize, usize)> {
    v.sort_unstable();
    let mut out: Vec<(usize, usize)> = Vec::new();
    for (a, b) in v {
        match out.last_mut() {
            Some(last) if a <= last.1 => last.1 = last.1.max(b),
            _ => out.push((a, b)),
        }
    }
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    fn filter(words: &[&str], fold_tones: bool, joined: bool) -> WordFilter {
        WordFilter::new(
            words.iter().map(|w| w.to_string()).collect(),
            fold_tones,
            joined,
        )
    }

    #[test]
    fn whole_words_match_case_insensitively() {
        let f = filter(&["xấu xa", "đm"], false, false);
        assert_eq!(f.mask("Đồ XẤU  XA quá"), "Đồ ******* quá");
        assert_eq!(f.mask("ĐM nó"), "** nó");
        // Không khớp giữa một từ khác, không khớp khi thiếu dấu (chưa bật bỏ dấu).
        assert_eq!(f.mask("đmx xau xa"), "đmx xau xa");
        assert_eq!(f.first("ai đó nói Đm"), Some("Đm".to_string()));
        assert_eq!(f.first("sạch sẽ"), None);
    }

    #[test]
    fn decomposed_input_is_matched_after_nfc_cleaning() {
        let f = filter(&["xấu"], false, false);
        let text = crate::chat::squash("xa\u{0302}\u{0301}u");
        assert_eq!(f.mask(&text), "***");
        // Chữ chưa NFC (tên sứ quân gõ dạng tách dấu) cũng bắt.
        let f = filter(&["địt"], false, false);
        assert_eq!(f.first("Hoi đi\u{0323}t"), Some("địt".to_string()));
        assert_eq!(f.mask("đi\u{0323}t"), "***");
    }

    #[test]
    fn folding_tones_matches_without_marks() {
        let f = filter(&["dit"], true, false);
        assert_eq!(f.mask("Địt cha"), "*** cha");
        // Bật bỏ dấu: "đm" và "dm" cùng trong danh sách không bị coi là trùng.
        let mut out = Vec::new();
        filter(&["đm", "dm"], true, false).problems("x", &mut out);
        assert!(out.is_empty(), "{out:?}");
        assert_eq!(f.mask("dít"), "***");
        let strict = filter(&["dit"], false, false);
        assert_eq!(strict.mask("Địt cha"), "Địt cha");
    }

    #[test]
    fn joined_catches_split_letters_and_maps_back_to_the_original() {
        let f = filter(&["vcl"], false, true);
        assert_eq!(f.mask("ôi v.c.l thật"), "ôi ***** thật");
        assert_eq!(f.mask("v c l"), "*****");
        assert_eq!(f.mask("ôi vcl"), "ôi ***");
        assert_eq!(filter(&["vcl"], false, false).mask("v c l"), "v c l");
        // Đoạn khớp có chữ nhiều byte và đi qua dấu cách.
        let f = filter(&["đm"], false, true);
        assert_eq!(f.mask("Đ  M!"), "****!");
    }

    #[test]
    fn joined_does_not_match_inside_words() {
        let f = filter(&["lồn", "dm", "cc"], true, true);
        assert_eq!(f.mask("lồng đèn"), "lồng đèn");
        assert_eq!(f.mask("admin"), "admin");
        assert_eq!(f.mask("chiếc cốc"), "chiếc cốc");
        assert_eq!(f.mask("ad min"), "ad min");
        // Qua hai từ, từ đầu tới cuối từ: vẫn bắt.
        assert_eq!(f.mask("l ồn nhé"), "**** nhé");
        assert_eq!(f.mask("d.m"), "***");
    }

    #[test]
    fn overlapping_hits_become_one_mask() {
        let f = filter(&["con chó", "chó điên"], false, false);
        assert_eq!(f.mask("con chó điên kìa"), "************ kìa");
        assert_eq!(f.find("con chó điên").len(), 1);
    }

    #[test]
    fn empty_list_and_bad_entries() {
        let f = WordFilter::default();
        assert_eq!(f.mask("gì cũng được"), "gì cũng được");
        let mut out = Vec::new();
        filter(&["ok", "...", "OK", &"a".repeat(31)], false, false).problems("x", &mut out);
        assert_eq!(out.len(), 3, "{out:?}");
    }
}
