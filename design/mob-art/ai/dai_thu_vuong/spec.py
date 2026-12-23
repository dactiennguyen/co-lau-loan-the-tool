"""Đại Thú Vương: boss Hoàng Kim của Tranh Bá Sứ Quân (docs/remake/clan-war-plan.md mục 9, vẽ con mới, tông vàng kim).
Vòng 1 = chỉ dáng đứng, 4 ý khác nhau để chủ game chọn (bảng board_r1.png). Cách vẽ như boss lang thang 18/12 (ai/roam_strip.py:
dải 3 ô, 2 boss gốc làm mẫu nét + cỡ, ô 3 trống) nhưng vàng kim là màu chính, thêm đúng một màu nhấn rực.

    python3 mob_job.py stand dai_thu_vuong.spec dai_thu_vuong/<ý>      (chỉ lấy bố cục stand_lay.json; stand_prompt.txt của lệnh này không dùng)
    python3 ai/dai_thu_vuong/strip.py <ý>                              (strip_in.png + strip_prompt.txt)
    codex: strip_in.png -> stand_out.png  (thư mục chạy riêng)
    python3 mob_job.py stripcut dai_thu_vuong.spec dai_thu_vuong/<ý> <ảnh Codex>
    python3 mob_job.py standcut dai_thu_vuong.spec dai_thu_vuong/<ý>
    python3 mob_job.py grids / build dai_thu_vuong.spec dai_thu_vuong/kim_nguu   (dáng trận, dáng đi, tấm 102430 / 102438)
Chủ game chọn Kim Ngưu (vàng kim cả thân); các ý khác và bản đổi màu da đã chuyển ra ngoài repo."""

_SHADOW = (' Under the feet a flat, fully opaque, very dark plum-brown ellipse shadow (#23121C), the same size and place as '
           'in the picture, never grey, never see-through.')

# vàng kim: Codex ra S thân 0,93–0,98 (chói); kéo về 0,82 như các boss vàng/cam đã có (Hà Bá 0,86, Cửu Vĩ Hồ 101000 0,84)
_KW = dict(soft_s=0.82, keep_ink=True, shadow_near=10, own_shadow=False, keep_shadow=False, ink_hue=True)

SPECS = {
    'dai_thu_vuong/kim_nghe': dict(
        n=102430, base=101030, name='Đại Thú Vương (Kim Nghê)', prompt_name='Dai Thu Vuong (Golden Nghe King)',
        desc='a golden NGHE king (the Vietnamese guardian lion-dog of temple gates), standing proudly on four legs.' + _SHADOW,
        h=186, hue=[(140, 185, 0, 1.25, 1.1)], **_KW),          # nền magenta: giữ ngọc bích (no_green làm thành xanh rêu xỉn)
    'dai_thu_vuong/kim_nguu': dict(
        n=102430, base=101010, name='Đại Thú Vương (Kim Ngưu)', prompt_name='Dai Thu Vuong (Golden Buffalo King)',
        desc='a golden water-buffalo king standing upright, hunched forward, fists ready.' + _SHADOW,
        h=212, no_green=True, **_KW),
    'dai_thu_vuong/ho_vuong': dict(
        n=102430, base=101030, name='Đại Thú Vương (Hổ Vương)', prompt_name='Dai Thu Vuong (Golden Tiger King)',
        desc='a golden tiger king standing proudly on four legs.' + _SHADOW,
        h=182, no_green=True, key_edges=True, hue=[(62, 120, -30, 0.7, 0.9), (255, 320, 0, 1.35, 1.15)], **_KW),   # tím yên bị soft_s làm xám: trả lại độ tím
    'dai_thu_vuong/voi_chin_nga': dict(
        n=102430, base=100610, name='Đại Thú Vương (Voi Chín Ngà)', prompt_name='Dai Thu Vuong (Golden Nine-Tusk Elephant)',
        desc='a golden nine-tusk elephant king standing on four legs.' + _SHADOW,
        h=200, **_KW),
}

# vòng 2 (chủ game chọn Kim Ngưu, "màu vàng nhiều quá"): cùng hình, đổi màu da (ai/dai_thu_vuong/recolour.py)
for _v in 'abc':
    SPECS[f'dai_thu_vuong/kim_nguu_{_v}'] = dict(SPECS['dai_thu_vuong/kim_nguu'], name=f'Đại Thú Vương (Kim Ngưu {_v})')


# ---- Kim Ngưu được chọn (chủ game 22/12: giữ bản vàng vòng 1, cỡ giữ nguyên) -> đủ động tác, tấm 102430 / 102438 ----
from ai.roam import STYLE as _ROAM_STYLE          # cách vẽ lưới của boss lang thang 18/12 (nét boss gốc, tô 2 tông)
from ai.dai_thu_vuong.strip import JOBS as _JOBS, GOLD as _GOLD

# Khuôn ảo 191010 = Bạch Hổ Thống Lĩnh 101010 × 0,85 (cách mob_sheets.SCALED, ghi ở đây để không sửa công cụ chung): Kim Ngưu
# đứng cao 215, khuôn 252; chủ game giữ cỡ Kim Ngưu, nên thu khuôn cho dáng ô lưới bằng cỡ con mới (không thì Codex vẽ các dáng
# đánh to theo khuôn, lệch cỡ dáng đứng). Lệnh ngoài mob_job (feet_gap, preview) chạy qua ai/dai_thu_vuong/run.py để có khuôn này.
import mob_sheets as _M  # noqa: E402
_M.SCALED.setdefault(191010, (101010, 0.85))

SPECS['dai_thu_vuong/kim_nguu'].update(
    base=191010,
    style=_ROAM_STYLE,
    prompt_name='Dai Thu Vuong (Golden Buffalo King)',
    desc=_JOBS['kim_nguu']['desc'].replace('"Dai Thu Vuong", the', 'the').replace(
        ' and hunched forward like the monster in cell 1,', ' and hunched forward,') + ' ' + _GOLD.replace(
        'named below', 'crimson') + _SHADOW,
    trail='golden yellow and white arc slashes with a few small gold sparks',
    grid_note='The buffalo king has NO claws and NO weapon: wherever the placeholder swings or holds out its claws, the buffalo '
              'swings its big clenched FIST with the studded gold bracer in the same arm position (a heavy punch); the gold '
              'chest plate, crimson sash and horn tassels stay on in every cell.',
    walk16=True,
    # lưới: shadow_near 10 + keep_ink (của dáng đứng, như boss lang thang) để lại bóng Codex quanh móng thành khối vuông mận
    # (MaxFilter vuông) -> về mặc định 4, không keep_ink. stand.png vòng 1 giữ nguyên (cắt với 10 / keep_ink, móng lành).
    shadow_near=4, keep_ink=False)

