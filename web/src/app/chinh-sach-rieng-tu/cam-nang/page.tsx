import type { Metadata } from "next";
import Link from "next/link";
import { LegalContact, LegalPage } from "@/components/LegalPage";
import { GAME, GUIDE_APP, PRIVACY_PATH } from "@/lib/game";

/**
 * Chính sách quyền riêng tư của app Android Cẩm nang (android-games/). Google Play và nút trong app đều trỏ tới đây, nên đừng đổi
 * đường dẫn. App không xin quyền mạng và không thu gì; app đổi điều đó thì sửa trang này và ngày cập nhật trước khi phát hành.
 */
const UPDATED = "20/12/2026";

export const metadata: Metadata = {
  title: `Chính sách quyền riêng tư của app ${GUIDE_APP.name}`,
  description: `App ${GUIDE_APP.name} không thu dữ liệu, không cần tài khoản, không quảng cáo và không dùng mạng.`,
};

export default function GuideAppPrivacyPage() {
  return (
    <LegalPage title="Chính sách quyền riêng tư" updated={UPDATED}>
      <p>
        Chính sách này áp dụng cho app Android <strong>{GUIDE_APP.name}</strong> (<span translate="no">{GUIDE_APP.id}</span>), do ban
        quản trị {GAME.name} phát hành. Đây là app để đọc hướng dẫn và tra cứu, tách riêng với game. Game và trang web này có{" "}
        <Link href={PRIVACY_PATH}>chính sách quyền riêng tư riêng</Link>.
      </p>

      <section aria-labelledby="thu-gi">
        <h2 id="thu-gi">1. Dữ liệu chúng tôi thu</h2>
        <p>
          <strong>Không thu dữ liệu nào.</strong> App không có tài khoản, không có quảng cáo, không có công cụ thống kê hay báo lỗi. App
          không xin quyền truy cập mạng, vị trí, ảnh, danh bạ, máy ảnh hay micro.
        </p>
      </section>

      <section aria-labelledby="tren-may">
        <h2 id="tren-may">2. Dữ liệu trên máy của bạn</h2>
        <p>
          Bài hướng dẫn, bản đồ và hình ảnh nằm sẵn trong app. Chữ bạn gõ vào ô tìm kiếm chỉ được xử lý trên máy và không gửi đi đâu.
        </p>
      </section>

      <section aria-labelledby="chia-se">
        <h2 id="chia-se">3. Chia sẻ dữ liệu</h2>
        <p>
          Vì không thu dữ liệu nên chúng tôi không có gì để chia sẻ hay bán cho bên thứ ba. Nếu bạn cài app từ Google Play, Google có thể
          cung cấp cho chúng tôi số liệu chung về lượt cài đặt và lỗi theo{" "}
          <a href="https://policies.google.com/privacy" target="_blank" rel="noopener noreferrer">
            chính sách của Google
          </a>
          .
        </p>
      </section>

      <section aria-labelledby="luu-giu">
        <h2 id="luu-giu">4. Bảo mật, lưu giữ và xoá dữ liệu</h2>
        <p>Chúng tôi không giữ dữ liệu nào của bạn nên không có dữ liệu để xoá. Gỡ app là xoá mọi thứ app để lại trên máy.</p>
      </section>

      <section aria-labelledby="tre-em">
        <h2 id="tre-em">5. Trẻ em</h2>
        <p>App không hướng tới trẻ em và không thu dữ liệu của bất kỳ ai, kể cả trẻ em.</p>
      </section>

      <section aria-labelledby="thay-doi">
        <h2 id="thay-doi">6. Thay đổi chính sách</h2>
        <p>
          Nếu một bản sau của app bắt đầu thu dữ liệu, chúng tôi sẽ cập nhật trang này và ngày ở đầu trang trước khi phát hành bản đó.
        </p>
      </section>

      <section aria-labelledby="lien-he">
        <h2 id="lien-he">7. Liên hệ</h2>
        <p>Câu hỏi về quyền riêng tư, gửi cho ban quản trị {GAME.name}:</p>
        <LegalContact />
      </section>
    </LegalPage>
  );
}
