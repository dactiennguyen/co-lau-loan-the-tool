using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.LoadingBoxSpec;

namespace Games.UI
{
    /// <summary>
    /// Khung tải giữa màn như màn tải của game gốc (<c>com.d.sqa</c>): nền <c>dim_overlay</c> 9 mảnh, chữ trạng thái azuki
    /// viền đen rộng 560, pad 18, khung ôm chữ và nằm giữa màn. Dùng cho màn tải lúc mở game và về sau cho các chỗ cần chờ
    /// tải (tải dữ liệu mới). Thanh tiến trình chưa có (<see cref="LoadingBoxSpec.BarWidth"/>).
    /// </summary>
    public sealed class UiLoadingBox : MonoBehaviour
    {
        Text _status;
        RectTransform _box;

        public string Status
        {
            get => _status.text;
            set
            {
                _status.text = value ?? "";
                Layout();
            }
        }

        public static UiLoadingBox Build(Transform parent, string status = "")
        {
            Image box = Hu.Nine(parent, "LoadingBox", Spec.Box, Spec.BoxBorder, Spec.BoxBorder, Spec.BoxBorder, Spec.BoxBorder, 0, 0, 0, 0, Edge.C);
            UiLoadingBox b = box.gameObject.AddComponent<UiLoadingBox>();
            b._box = box.rectTransform;
            b._status = Hu.Para(box.transform, "Status", "", Spec.LabelSize, Color.white, false, TextAnchor.MiddleCenter,
                Spec.Pad, Spec.Pad, Spec.LabelWidth, Spec.LabelLine);
            if (Hu.Art != null && Hu.Art.title != null) b._status.font = Hu.Art.title;
            Outline o = b._status.gameObject.AddComponent<Outline>();
            o.effectColor = Color.black;
            o.effectDistance = new Vector2(Spec.LabelOutline, -Spec.LabelOutline) * HudStageSpec.Scale;
            b.Status = status;
            return b;
        }

        /// <summary>Ô chữ rộng 560, khung ôm ô chữ cộng pad 18 mỗi bên, nằm giữa màn (bảng ngoài <c>setFillParent</c>, <c>center()</c>).</summary>
        void Layout()
        {
            float h = Mathf.Max(Spec.LabelLine, _status.preferredHeight / HudStageSpec.Scale);
            float w = Spec.LabelWidth + Spec.Pad * 2, boxH = h + Spec.Pad * 2;
            Hu.Put(_status.rectTransform, Edge.TL, Spec.Pad, Spec.Pad, Spec.LabelWidth, h);
            Hu.Put(_box, Edge.C, (HudStageSpec.Width - w) / 2, (HudStageSpec.Height - boxH) / 2, w, boxH);
        }
    }
}
