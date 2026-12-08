import type { Metadata } from "next";
import Link from "next/link";
import { GameIcon } from "@/components/GameIcon";
import { AGE_RATING, CONTACT_EMAIL, GAME, REGISTER_PATH, SOCIALS } from "@/lib/game";

/**
 * Chính sách quyền riêng tư (link cho App Store Connect, TestFlight, Google Play). Nội dung theo đúng những gì game và
 * server đang làm: bảng accounts (game-server/crates/storage/migrations), lịch sử trận/đồ GAME_LOG_DAYS (60 ngày), số
 * người online 90 ngày, chat không lưu, Crashlytics chỉ bản thường Android/iOS (games/README.md mục "Báo crash"), đăng
 * ký trên web (/dang-ky, game-server/docs/rules/public-api.md) thu như trong game. Đổi cách thu dữ liệu thì sửa trang
 * này và ngày cập nhật.
 */
const UPDATED = "04/12/2026";

export const metadata: Metadata = {
  title: `Chính sách quyền riêng tư | ${GAME.name}`,
  description: `Dữ liệu ${GAME.name} thu khi bạn đăng ký và chơi, dùng để làm gì, giữ bao lâu, và cách yêu cầu xoá tài khoản.`,
};

function Contact() {
  const socials = SOCIALS.filter((s) => s.url);
  if (!CONTACT_EMAIL && socials.length === 0) {
    return <p>Kênh liên hệ đang được cập nhật trên trang chủ.</p>;
  }
  return (
    <ul>
      {CONTACT_EMAIL && (
        <li>
          Email: <a href={`mailto:${CONTACT_EMAIL}`}>{CONTACT_EMAIL}</a>
        </li>
      )}
      {socials.map((s) => (
        <li key={s.key}>
          {s.name}:{" "}
          <a href={s.url} target="_blank" rel="noopener noreferrer">
            {s.url}
          </a>
        </li>
      ))}
    </ul>
  );
}

export default function PrivacyPage() {
  return (
    <>
      <header className="legal-header">
        <div className="wrap legal-header-row">
          <Link href="/" className="brand" aria-label={`${GAME.name}, về trang chủ`}>
            <GameIcon size={40} className="brand-icon" />
            <span className="brand-name">{GAME.name}</span>
          </Link>
          <Link href="/" className="btn-ghost legal-home">
            Về trang chủ
          </Link>
        </div>
      </header>

      <main id="main" className="wrap legal">
        <p className="kicker">Pháp lý</p>
        <h1 className="title-gold">Chính sách quyền riêng tư</h1>
        <p className="legal-updated">Cập nhật lần cuối: {UPDATED}</p>

        <p>
          Chính sách này áp dụng cho game <strong>{GAME.name}</strong> trên Android, iOS, Windows, macOS và trang web này. {GAME.name}{" "}
          là dự án phi thương mại: không bán vật phẩm, không quảng cáo, và không dùng dữ liệu của bạn để kiếm tiền.
        </p>

        <section aria-labelledby="thu-gi">
          <h2 id="thu-gi">1. Dữ liệu chúng tôi thu</h2>
          <h3>Khi bạn đăng ký</h3>
          <p>
            Đăng ký trong game hay trên trang <Link href={REGISTER_PATH}>Đăng ký</Link> của trang web này thu đúng cùng những thông tin
            dưới đây và tạo cùng một loại tài khoản; trang web gửi thẳng tới máy chủ game, không lưu lại gì trên trình duyệt.
          </p>
          <ul>
            <li>Tên đăng nhập.</li>
            <li>
              Mật khẩu: máy chủ chỉ lưu dạng đã băm (PBKDF2-SHA256 có salt), không lưu và không ai đọc được mật khẩu gốc.
            </li>
            <li>Họ và tên, ngày sinh, địa chỉ email.</li>
          </ul>
          <h3>Khi bạn chơi</h3>
          <ul>
            <li>
              Dữ liệu nhân vật: tên, hệ, ngoại hình, cấp, chỉ số, kỹ năng, trang bị, túi đồ, tiền trong game, nhiệm vụ, bạn bè, thư
              trong hòm thư và món đăng bán ở Chợ trời.
            </li>
            <li>Lịch sử trận đánh và lịch sử nhận, mất vật phẩm (để tra cứu khi bạn báo mất đồ hay lỗi).</li>
            <li>Ngày đăng ký và những ngày bạn vào game (để đếm số người chơi), số người online theo thời gian.</li>
            <li>
              Tin nhắn chat chỉ được chuyển tới người chơi khác lúc đó; máy chủ <strong>không lưu</strong> nội dung chat.
            </li>
            <li>
              Địa chỉ IP dùng để kết nối và giới hạn số kết nối, số lần đăng ký (trong game và trên web) từ một nơi. IP không ghi vào cơ
              sở dữ liệu, chỉ được giữ trong bộ nhớ máy chủ để đếm và có thể xuất hiện trong nhật ký kỹ thuật của máy chủ (khi kết nối
              bị đóng, khi đăng ký trên web), nhật ký này tự ghi đè sau một thời gian ngắn.
            </li>
          </ul>
          <h3>Khi bạn donate</h3>
          <p>
            Donate là chuyển khoản ngân hàng tự nguyện ở trang Donate (cần đăng nhập). Ngân hàng báo giao dịch về qua một dịch vụ báo
            giao dịch; máy chủ lưu mã giao dịch, số tiền, nội dung chuyển khoản ngân hàng gửi về (có ngân hàng tự thêm tên người
            chuyển vào đây) và thời gian, rồi gắn với tài khoản có tên trong nội dung chuyển khoản. Ảnh mã QR được tạo bởi{" "}
            <a href="https://vietqr.io" target="_blank" rel="noopener noreferrer">
              VietQR (img.vietqr.io)
            </a>{" "}
            từ số tài khoản nhận, số tiền và nội dung chuyển khoản (có tên đăng nhập của bạn).
          </p>
          <h3>Báo lỗi (chỉ bản Android và iOS)</h3>
          <p>
            Khi game gặp lỗi hay bị thoát đột ngột, báo cáo lỗi được gửi qua{" "}
            <a href="https://firebase.google.com/support/privacy" target="_blank" rel="noopener noreferrer">
              Firebase Crashlytics
            </a>{" "}
            (Google): mẫu máy, phiên bản hệ điều hành, tình trạng bộ nhớ, dấu vết lỗi, một mã cài đặt ngẫu nhiên, phiên bản game, tên
            và cấp nhân vật đang chơi. Bản Windows và macOS không gửi báo cáo lỗi.
          </p>
          <h3>Trên thiết bị của bạn</h3>
          <p>
            Nếu bạn chọn &quot;Ghi nhớ tài khoản&quot;, tên đăng nhập và mật khẩu được lưu ngay trên máy (mật khẩu đã mã hoá), không
            gửi đi đâu khác. Game cũng lưu cài đặt và dữ liệu hình ảnh tải về trên máy.
          </p>
          <h3>Trang web</h3>
          <p>
            Trang web không dùng cookie theo dõi, không có công cụ phân tích hay quảng cáo. Form duy nhất là form đăng ký tài khoản
            game: thông tin bạn điền chỉ dùng để tạo tài khoản như khi đăng ký trong game (mục &quot;Khi bạn đăng ký&quot;).
          </p>
        </section>

        <section aria-labelledby="dung-de">
          <h2 id="dung-de">2. Chúng tôi dùng dữ liệu để làm gì</h2>
          <ul>
            <li>Tạo và giữ tài khoản, cho bạn đăng nhập và chơi tiếp trên mọi thiết bị.</li>
            <li>Hỗ trợ người chơi: tra lịch sử khi bạn báo mất đồ, khôi phục quyền vào tài khoản.</li>
            <li>Giữ game công bằng: phát hiện gian lận, lỗi lợi dụng, tài khoản phá game.</li>
            <li>Sửa lỗi và cải thiện game (báo cáo lỗi, số liệu tổng hợp như số người online).</li>
          </ul>
          <p>Chúng tôi không dùng dữ liệu của bạn để quảng cáo, tiếp thị hay lập hồ sơ người dùng.</p>
        </section>

        <section aria-labelledby="chia-se">
          <h2 id="chia-se">3. Chia sẻ dữ liệu</h2>
          <p>
            Chúng tôi <strong>không bán, không cho thuê</strong> dữ liệu của bạn. Dữ liệu chỉ đi ra ngoài trong các trường hợp:
          </p>
          <ul>
            <li>Google Firebase Crashlytics nhận báo cáo lỗi như ở mục 1.</li>
            <li>
              Khi donate: VietQR (img.vietqr.io) nhận số tài khoản nhận, số tiền và nội dung chuyển khoản để vẽ mã QR; dịch vụ báo giao
              dịch ngân hàng chuyển cho máy chủ giao dịch vào tài khoản nhận (mục 1).
            </li>
            <li>Nhà cung cấp máy chủ nơi game chạy (chỉ lưu trữ, không dùng dữ liệu).</li>
            <li>Khi pháp luật hay cơ quan có thẩm quyền yêu cầu.</li>
          </ul>
          <p>Người chơi khác chỉ thấy những gì hiện trong game: tên, cấp, ngoại hình nhân vật, xếp hạng, tin chat bạn gửi.</p>
        </section>

        <section aria-labelledby="luu-bao-lau">
          <h2 id="luu-bao-lau">4. Giữ dữ liệu bao lâu, bảo vệ thế nào</h2>
          <ul>
            <li>Tài khoản và nhân vật: giữ tới khi bạn yêu cầu xoá.</li>
            <li>Lịch sử trận và vật phẩm: tự xoá sau 60 ngày.</li>
            <li>Số người online theo thời gian: tự xoá sau 90 ngày.</li>
            <li>Báo cáo lỗi: Crashlytics tự xoá sau 90 ngày.</li>
            <li>Nhật ký kỹ thuật của máy chủ: xoay vòng theo dung lượng, bản cũ tự bị ghi đè.</li>
          </ul>
          <p>
            Mật khẩu chỉ lưu dạng băm, cơ sở dữ liệu không mở ra Internet, chỉ ban quản trị được vào trang quản trị. Không có hệ thống
            nào an toàn tuyệt đối, nhưng chúng tôi luôn giữ ở mức thu ít nhất có thể.
          </p>
        </section>

        <section aria-labelledby="quyen">
          <h2 id="quyen">5. Quyền của bạn và xoá tài khoản</h2>
          <p>Bạn có thể yêu cầu xem dữ liệu tài khoản của mình, sửa thông tin sai, hoặc xoá hẳn tài khoản.</p>
          <p>
            Để xoá tài khoản, gửi yêu cầu qua kênh liên hệ ở mục 8, ghi tên đăng nhập; gửi từ email đã đăng ký giúp chúng tôi xác minh
            nhanh hơn. Trong vòng 30 ngày, tài khoản, nhân vật, túi đồ, thư, bạn bè và các ngày vào game sẽ bị xoá. Lịch sử trận và báo
            cáo lỗi còn lại tự xoá theo thời hạn ở mục 4. Tài khoản đã xoá không khôi phục được.
          </p>
        </section>

        <section aria-labelledby="tre-em">
          <h2 id="tre-em">6. Độ tuổi</h2>
          <p>
            Game dành cho người từ {AGE_RATING} tuổi trở lên. Chúng tôi không cố ý thu dữ liệu của trẻ em; nếu bạn biết một tài khoản do
            trẻ em tạo, hãy báo để chúng tôi xoá.
          </p>
        </section>

        <section aria-labelledby="thay-doi">
          <h2 id="thay-doi">7. Thay đổi chính sách</h2>
          <p>
            Khi cách thu hay dùng dữ liệu thay đổi, chúng tôi cập nhật trang này và ngày &quot;Cập nhật lần cuối&quot; ở trên; thay đổi
            lớn sẽ được báo trong game hoặc trên các kênh cộng đồng.
          </p>
        </section>

        <section aria-labelledby="lien-he">
          <h2 id="lien-he">8. Liên hệ</h2>
          <p>Câu hỏi về quyền riêng tư hay yêu cầu về dữ liệu, gửi cho ban quản trị {GAME.name}:</p>
          <Contact />
        </section>
      </main>

      <footer className="footer">
        <p className="wrap footer-legal">
          © {GAME.name}. Dự án phi thương mại.
        </p>
      </footer>
    </>
  );
}
