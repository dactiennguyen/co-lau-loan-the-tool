//! Client thử: đăng ký, tạo nhân vật, làm nhiệm vụ 1; `cargo run --example try_client` (README.md, mục "Chạy").

use game_core::rules::RegisterForm;
use game_protocol::{c2s, s2c, Frame, Reader};
use game_server::client::{self, read_frame, write_frame};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::TcpStream;

#[tokio::main]
async fn main() {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let addr = args
        .first()
        .cloned()
        .unwrap_or_else(|| "127.0.0.1:7777".into());
    let user = args.get(1).cloned().unwrap_or_else(|| "nguoichoi01".into());
    let pass = args.get(2).cloned().unwrap_or_else(|| "matkhau1".into());
    let hero = args
        .get(3)
        .cloned()
        .unwrap_or_else(|| "Lý Chiêu Hoàng".into());

    let stream = TcpStream::connect(&addr)
        .await
        .unwrap_or_else(|e| panic!("Không kết nối được {addr}: {e}"));
    let (mut r, mut w) = stream.into_split();

    write_frame(&mut w, c2s::HELLO, &client::hello())
        .await
        .unwrap();
    let f = read_frame(&mut r).await.unwrap();
    let mut rd = Reader::new(&f.payload);
    println!("← Welcome: giao thức {:?}, server {:?}", rd.u16(), rd.str());

    let form = RegisterForm {
        username: user.clone(),
        password: pass.clone(),
        confirm: pass.clone(),
        full_name: "Người Chơi Thử".into(),
        birth_date: "2000-01-15".into(),
        email: "nguyenvanan@gmail.com".into(),
    };
    write_frame(&mut w, c2s::REGISTER, &client::register(&form))
        .await
        .unwrap();
    let f = auth_reply(&mut r).await;
    assert_eq!(f.opcode, s2c::REGISTER_RESULT);
    println!(
        "← Đăng ký {user}: {:?}",
        client::result(&f.payload).unwrap()
    );

    write_frame(&mut w, c2s::LOGIN, &client::login(&user, "sai-mat-khau"))
        .await
        .unwrap();
    let f = read_frame(&mut r).await.unwrap();
    println!(
        "← Đăng nhập sai mật khẩu: {:?}",
        client::result(&f.payload).unwrap()
    );

    write_frame(&mut w, c2s::LOGIN, &client::login(&user, &pass))
        .await
        .unwrap();
    let f = auth_reply(&mut r).await;
    println!(
        "← Đăng nhập đúng: {:?}",
        client::result(&f.payload).unwrap()
    );

    write_frame(&mut w, c2s::PING, &42u32.to_be_bytes())
        .await
        .unwrap();
    let f = read_frame(&mut r).await.unwrap();
    println!("← Pong: {:?}", Reader::new(&f.payload).u32());

    write_frame(&mut w, c2s::ENTER_GAME, &[]).await.unwrap();
    let f = read_frame(&mut r).await.unwrap();
    let has_character = client::enter_result(&f.payload).unwrap();
    println!(
        "← Vào game: {}",
        if has_character {
            "đã có nhân vật"
        } else {
            "chưa có nhân vật"
        }
    );

    if !has_character {
        write_frame(&mut w, c2s::CHARACTER_OPTIONS, &[])
            .await
            .unwrap();
        let f = read_frame(&mut r).await.unwrap();
        for (title, choices) in client::options(&f.payload).unwrap() {
            let names: Vec<_> = choices.iter().map(|c| c.0.as_str()).collect();
            println!("← {title}: {}", names.join(", "));
        }

        // Giới tính Nữ, mặt 2, tóc 3, da Ngăm, tóc Vàng, hệ Thủy.
        write_frame(
            &mut w,
            c2s::CREATE_CHARACTER,
            &client::create(&hero, [1, 1, 2, 2, 3, 2]),
        )
        .await
        .unwrap();
        let f = read_frame(&mut r).await.unwrap();
        match client::create_result(&f.payload).unwrap() {
            Ok(c) => println!(
                "← Tạo nhân vật: {} (hệ {}, cấp {})",
                c.name, c.element, c.level
            ),
            Err(e) => {
                println!("← Tạo nhân vật: {e}");
                return;
            }
        }

        write_frame(&mut w, c2s::ENTER_GAME, &[]).await.unwrap();
        let f = read_frame(&mut r).await.unwrap();
        if client::enter_result(&f.payload) != Some(true) {
            return;
        }
    }

    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::CHARACTER_INFO);
    let info = client::character_info(&f.payload).unwrap();
    let c = &info.character;
    println!(
        "← Nhân vật {} (hệ {}, cấp {}): HP {}/{}, tiềm năng {:?}, Tấn công {}, P.Thủ {}, chính xác {}, \
         né tránh {}, chí mạng {}%, EXP {}/{}, Xu {}, bản đồ {} ({}, {})",
        c.name,
        c.element,
        c.level,
        c.hp,
        info.max_hp,
        info.potentials,
        info.attack,
        info.defense,
        info.accuracy,
        info.evasion,
        info.crit,
        c.exp,
        info.exp_to_next,
        c.xu,
        c.map,
        c.x,
        c.y
    );

    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::MAP);
    let map = client::map(&f.payload).unwrap();
    println!(
        "← Bản đồ {} \"{}\" ({} × {}), đang đứng ở ({}, {})",
        map.id, map.name, map.width, map.height, map.x, map.y
    );
    for (id, name, x, y) in &map.npcs {
        println!("    NPC {id} {name} ở ({x}, {y})");
    }
    for (id, name, x, y) in &map.portals {
        println!("    Cổng {id} {name} ở ({x}, {y})");
    }
    let mut pos = (map.x, map.y);
    let npc_at = |id: u32| {
        map.npcs
            .iter()
            .find(|n| n.0 == id)
            .map(|n| (n.2, n.3))
            .unwrap()
    };
    let f = read_frame(&mut r).await.unwrap();
    show(&f); // Mobs
    let f = read_frame(&mut r).await.unwrap();
    show(&f); // Players

    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::BAG);
    let (capacity, rows) = client::bag(&f.payload).unwrap();
    println!("← Túi đồ {}/{capacity} ô:", rows.len());
    for b in rows {
        println!("    ô {}: {} ×{}", b.slot, b.name, b.qty);
    }
    for _ in 0..3 {
        let f = read_frame(&mut r).await.unwrap();
        show(&f);
    }

    println!("→ Nói chuyện với Trưởng Làng ngay tại chỗ (chưa đi tới)");
    for f in talk(&mut r, &mut w, 1).await {
        show(&f);
    }
    for (npc, who) in [(1, "Trưởng Làng"), (2, "Thợ Rèn"), (1, "Trưởng Làng")] {
        let (x, y) = npc_at(npc);
        let to = (x.saturating_sub(40), y);
        println!("→ Đi bộ tới {who} ({}, {})", to.0, to.1);
        pos = walk(&mut r, &mut w, pos, to).await;
        println!("→ Nói chuyện với {who}");
        for f in talk(&mut r, &mut w, npc).await {
            show(&f);
        }
    }
}

/// Bước 60 đơn vị mỗi 0,4 giây, dưới tốc độ server cho phép.
/// Gói trả lời của Register / Login: bỏ qua vé đăng nhập (LoginTicket) server gửi ngay trước kết quả khi mật khẩu đúng
/// (docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game).
async fn auth_reply(r: &mut OwnedReadHalf) -> Frame {
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode != s2c::LOGIN_TICKET {
            return f;
        }
    }
}

async fn walk(
    r: &mut OwnedReadHalf,
    w: &mut OwnedWriteHalf,
    from: (u16, u16),
    to: (u16, u16),
) -> (u16, u16) {
    let mut at = from;
    while at != to {
        let step = |a: u16, b: u16| {
            if a < b {
                a + (b - a).min(60)
            } else {
                a - (a - b).min(60)
            }
        };
        at = (step(at.0, to.0), step(at.1, to.1));
        tokio::time::sleep(std::time::Duration::from_millis(400)).await;
        write_frame(w, c2s::MOVE, &client::move_to(at.0, at.1))
            .await
            .unwrap();
    }
    // Ping để chắc server đã xử lý hết các bước (Move bị từ chối thì có gói Position trước Pong).
    write_frame(w, c2s::PING, &2u32.to_be_bytes())
        .await
        .unwrap();
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode == s2c::PONG {
            return at;
        }
        if f.opcode == s2c::POSITION {
            let p = client::position(&f.payload).unwrap();
            println!(
                "← Server từ chối bước đi, vị trí đúng là ({}, {})",
                p.0, p.1
            );
            at = p;
        }
    }
}

async fn talk(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, npc: u32) -> Vec<Frame> {
    write_frame(w, c2s::TALK_NPC, &client::talk(npc))
        .await
        .unwrap();
    write_frame(w, c2s::PING, &1u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

fn show(f: &Frame) {
    match f.opcode {
        s2c::QUESTS => {
            for q in client::quests(&f.payload).unwrap() {
                let now = q
                    .steps
                    .get(q.step as usize)
                    .map_or("chờ nhận thưởng".into(), |(text, need)| {
                        format!("{text} ({}/{need})", q.progress)
                    });
                println!(
                    "← Nhiệm vụ {} \"{}\": bước {}/{}: {now}",
                    q.id,
                    q.name,
                    q.step as usize + 1,
                    q.steps.len()
                );
            }
        }
        s2c::QUEST_GOALS => {
            for (id, steps) in client::quest_goals(&f.payload).unwrap() {
                let steps: Vec<String> = steps
                    .iter()
                    .map(|g| match g.place {
                        Some(npc) => format!("NPC {npc} (loại {}, đích {})", g.kind, g.target),
                        None => format!("loại {}, đích {}", g.kind, g.target),
                    })
                    .collect();
                println!("← Đích nhiệm vụ {id}: {}", steps.join("; "));
            }
        }
        s2c::NPC_SAY => {
            let (_, name, text, rows) = client::npc_say(&f.payload).unwrap();
            let rows: Vec<String> = rows.iter().map(|(i, l)| format!("{i} {l}")).collect();
            println!("← {name}: {text} [{}]", rows.join(", "));
        }
        s2c::QUEST_DONE => {
            let (_, name, lines) = client::quest_done(&f.payload).unwrap();
            println!("← Xong nhiệm vụ \"{name}\": {}", lines.join(", "));
        }
        s2c::NOTICE => println!("← Thông báo: {}", client::notice(&f.payload).unwrap()),
        s2c::CHARACTER_INFO => {
            let i = client::character_info(&f.payload).unwrap();
            println!(
                "← Nhân vật: cấp {}, EXP {}/{}, Xu {}",
                i.character.level, i.character.exp, i.exp_to_next, i.character.xu
            );
        }
        s2c::BAG => {
            let (_, rows) = client::bag(&f.payload).unwrap();
            let list: Vec<_> = rows
                .iter()
                .map(|b| format!("{} ×{}", b.name, b.qty))
                .collect();
            println!("← Túi: {}", list.join(", "));
        }
        s2c::MOBS => {
            let mobs = client::mobs(&f.payload).unwrap();
            println!("← Quái trên bản đồ: {}", mobs.len());
        }
        s2c::PLAYERS => {
            let list = client::players(&f.payload).unwrap();
            let names: Vec<_> = list
                .iter()
                .map(|p| format!("{} (cấp {}) ở ({}, {})", p.name, p.level, p.x, p.y))
                .collect();
            println!(
                "← Người chơi khác trên bản đồ: {}",
                if names.is_empty() {
                    "không có".into()
                } else {
                    names.join(", ")
                }
            );
        }
        s2c::CHAT => {
            let (channel, _, name, text) = client::chat_message(&f.payload).unwrap();
            let kind = ["bản đồ", "thế giới", "server"]
                .get(channel as usize)
                .unwrap_or(&"?");
            println!("← Chat {kind} {name}: {text}");
        }
        s2c::EQUIPMENT => {
            let list = client::equipment(&f.payload).unwrap();
            let names: Vec<_> = list.iter().map(|e| e.2.as_str()).collect();
            println!(
                "← Đang mặc: {}",
                if names.is_empty() {
                    "không có".into()
                } else {
                    names.join(", ")
                }
            );
        }
        s2c::SKILLS => {
            for k in client::skills(&f.payload).unwrap() {
                println!(
                    "← Kỹ năng {}: cấp {}/{}, tốn {} nội lực. {}",
                    k.name, k.level, k.max_level, k.mp, k.text
                );
            }
        }
        other => println!("← gói {other}"),
    }
}
