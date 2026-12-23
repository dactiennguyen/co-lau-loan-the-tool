using System;
using Games.Core.Common;
using Games.Core.Profile;
using Games.Core.Shop;
using Games.Core.Text;
using Games.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>Server giả của Đổi tên, Ngoại hình: trả giá ngay khi được hỏi, không gửi gì.</summary>
        sealed class ProfileMock : IProfileService
        {
            public ProfileInfo Answer;
            public ProfileInfo Info { get; private set; }
            public bool Waiting => false;
            public bool Asking => Info == null;
            public void Cancel() { }
            public event Action InfoChanged;
            public event Action<ProfileDone> Done { add { } remove { } }

            public bool Ask()
            {
                Info = Answer;
                InfoChanged?.Invoke();
                return true;
            }

            public bool Rename(string name) => true;
            public bool Look(Appearance look) => true;
        }

        /// <summary>Áo Hỏa Phượng nữ và Đại Đao Yển Nguyệt cho cảnh profile-look.</summary>
        const int LookClothing = 78700, LookWeapon = 88900;

        /// <summary>
        /// Đổi tên, Ngoại hình (games/README.md#đổi-tên-ngoại-hình): profile-menu (hai mục trong menu), profile-rename (đã gõ tên, giá Kim),
        /// -rename-xu (giá Xu, thiếu Xu), -rename-confirm (hộp xác nhận), -rename-wait (chưa có giá), -rename-off (tính năng tắt), profile-look
        /// (nhân vật đủ đồ, đã chọn một ô màu tóc khác, giá Xu khóa). Trả null: cửa sổ đã mở ở đây.
        /// </summary>
        static string MockProfile(WorldHud hud, string part)
        {
            HudState s = hud.State;
            var mock = new ProfileMock();
            bool xu = part == "profile-rename-xu";
            mock.Answer = part == "profile-rename-wait" ? null : new ProfileInfo
            {
                RenameOn = part != "profile-rename-off", RenameCurrency = xu ? ShopCurrency.Xu : ShopCurrency.Kim, RenamePrice = xu ? 500_000u : 100,
                LookOn = true, LookCurrency = ShopCurrency.XuLock, LookPrice = 50_000,
            };
            (long kim, long xuHave, long xuLock) = (s.Money.Kim, s.Money.Xu, s.Money.XuLock);
            s.Money.Kim = 1_250;
            s.Money.Xu = 320_000;
            s.Money.XuLock = 86_400;
            hud.Profile = mock;
            AfterShot.Add(() =>
            {
                hud.Profile = null;
                (s.Money.Kim, s.Money.Xu, s.Money.XuLock) = (kim, xuHave, xuLock);
            });
            if (part == "profile-menu")
            {
                hud.Open("menu");
                return null;
            }
            if (part == "profile-look")
            {
                // Nhân vật mặc đủ đồ (áo, vũ khí, cánh) để thấy hình xem trước lấy đồ đang mặc.
                CharacterRecord c = hud.Character;
                (int clothing, int weapon, int wing) = (c.clothing, c.weapon, c.wing);
                (c.clothing, c.weapon, c.wing) = (LookClothing, LookWeapon, BattleWing);
                AfterShot.Add(() => (c.clothing, c.weapon, c.wing) = (clothing, weapon, wing));
                hud.Open("look");
                ClickDeep(FindDeep(hud.Windows.CurrentRoot, "Row " + Games.Core.Auth.CharacterOptionSet.HairColor), "Swatch 3");
                return null;
            }
            hud.Open("rename");
            Transform window = hud.Windows.CurrentRoot;
            if (part != "profile-rename-wait" && part != "profile-rename-off") FindDeep(window, "NewName").GetComponent<InputField>().text = "TieuLong99";
            if (part == "profile-rename-xu") ClickDeep(window, L.T("profile.rename.button"));
            if (part == "profile-rename-confirm")
            {
                ClickDeep(window, L.T("profile.rename.button"));
                Transform ask = FindDeep(hud.Windows.CurrentRoot, "Ask");
                AfterShot.Add(() => { if (ask != null) UnityEngine.Object.DestroyImmediate(ask.gameObject); });
            }
            return null;
        }
    }
}
