//! Client thử: kết nối server đang chạy, gửi Hello, đăng ký một tài khoản thử, đăng nhập, Ping,
//! rồi xem danh sách máy chủ, bảng lựa chọn và tạo một nhân vật ở Máy chủ 2.
//!
//! `cargo run --example try_client` (server ở 127.0.0.1:7777), hoặc
//! `cargo run --example try_client -- 127.0.0.1:7777 tenthu01 matkhau1`.

use game_server::protocol::{c2s, s2c, Reader};
use game_server::rules::RegisterForm;
use game_server::server::client::{self, read_frame, write_frame};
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
        phone: "0385123456".into(),
    };
    write_frame(&mut w, c2s::REGISTER, &client::register(&form))
        .await
        .unwrap();
    let f = read_frame(&mut r).await.unwrap();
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
    let f = read_frame(&mut r).await.unwrap();
    println!(
        "← Đăng nhập đúng: {:?}",
        client::result(&f.payload).unwrap()
    );

    write_frame(&mut w, c2s::PING, &42u32.to_be_bytes())
        .await
        .unwrap();
    let f = read_frame(&mut r).await.unwrap();
    println!("← Pong: {:?}", Reader::new(&f.payload).u32());

    write_frame(&mut w, c2s::SERVER_LIST, &[]).await.unwrap();
    let f = read_frame(&mut r).await.unwrap();
    for s in client::server_list(&f.payload).unwrap() {
        let who = s
            .character
            .map(|c| format!("{} (cấp {})", c.name, c.level))
            .unwrap_or_else(|| "chưa có nhân vật".into());
        println!(
            "← Máy chủ {} \"{}\" tải {}{}: {who}",
            s.id,
            s.name,
            s.load,
            if s.is_new { " MỚI" } else { "" }
        );
    }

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
        &client::create("s2", "Lý Chiêu Hoàng", [1, 1, 2, 2, 3, 2]),
    )
    .await
    .unwrap();
    let f = read_frame(&mut r).await.unwrap();
    println!(
        "← Tạo nhân vật: {:?}",
        client::create_result(&f.payload).unwrap()
    );
}
