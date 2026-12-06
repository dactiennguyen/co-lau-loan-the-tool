using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    // Vẽ lại Hòm thư / Chợ trời khi gói server về (chế độ Online, bước 6). Cần gốc đang mở của host nên ở lại đây; dựng lại qua
    // MailWindow / MarketWindow.
    sealed partial class HudWindows
    {
        bool _mailMarketStale;

        bool MailMarketOpen => Current == "Mail" || Current == "Market";

        /// <summary>Dữ liệu thư, chợ, túi hay tiền vừa đổi: vẽ lại Hòm thư / Chợ trời đang mở ở đúng tab.</summary>
        public void RefreshMailMarket()
        {
            _mailMarketStale |= MailMarketOpen;
            RetryMailMarket();
        }

        /// <summary>Mỗi khung hình: vẽ lại phần đã hoãn khi không còn hộp hỏi, bảng chi tiết, hộp số lượng và không ô nào đang gõ.</summary>
        public void RetryMailMarket()
        {
            if (!_mailMarketStale) return;
            if (!MailMarketOpen)
            {
                _mailMarketStale = false;
                return;
            }
            Transform t = _current.transform;
            if (PopupOpen(ItemInfoWindow.PopupName) || PopupOpen(MarketWindow.InfoPopupName) || _market.SellOpen || _mailSend.QuantityOpen || UiKit.ModalOpen(t)) return;
            foreach (InputField input in t.GetComponentsInChildren<InputField>())
                if (input.isFocused) return;
            _mailMarketStale = false;
            if (Current == "Mail") KeepScroll(_mail.View);
            else KeepScroll(() => _market.View(_hud.State.Market.Tab));
        }

        /// <summary>Dựng lại cửa sổ đang mở mà giữ chỗ cuộn của các danh sách (theo đường dẫn tên trong cửa sổ).</summary>
        internal void KeepScroll(Action build)
        {
            var saved = new Dictionary<string, Vector2>();
            if (_current != null)
                foreach (ScrollRect sr in _current.GetComponentsInChildren<ScrollRect>(true))
                    if (sr.content != null) saved[PathIn(_current.transform, sr.transform)] = sr.content.anchoredPosition;
            build();
            if (_current == null || saved.Count == 0) return;
            foreach (ScrollRect sr in _current.GetComponentsInChildren<ScrollRect>(true))
                if (sr.content != null && saved.TryGetValue(PathIn(_current.transform, sr.transform), out Vector2 at))
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(sr.content); // không ép vẽ cả canvas (WorldScreen.Place)
                    RectTransform view = sr.viewport != null ? sr.viewport : (RectTransform)sr.transform;
                    float maxY = Mathf.Max(0, sr.content.rect.height - view.rect.height);
                    float maxX = Mathf.Max(0, sr.content.rect.width - view.rect.width);
                    sr.content.anchoredPosition = new Vector2(Mathf.Clamp(at.x, -maxX, 0), Mathf.Clamp(at.y, 0, maxY));
                }
        }

        static string PathIn(Transform root, Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null && p != root; p = p.parent) path = p.name + "/" + path;
            return path;
        }
    }
}
