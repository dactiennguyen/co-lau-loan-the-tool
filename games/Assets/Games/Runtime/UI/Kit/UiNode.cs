using UnityEngine;

namespace Games.UI
{
    /// <summary>Thao tác trên cây node giao diện.</summary>
    public static class UiNode
    {
        /// <summary>
        /// Huỷ mọi con của <paramref name="t"/> (từ con cuối lên). <paramref name="detach"/>: tách khỏi cha ngay, để <c>Find</c>,
        /// <c>childCount</c> ngay sau đó chỉ thấy phần dựng mới (<c>Destroy</c> chỉ huỷ ở cuối khung hình).
        /// <paramref name="immediateOutsidePlay"/>: ngoài Play Mode (test EditMode, UiMock) huỷ ngay bằng <c>DestroyImmediate</c>.
        /// </summary>
        public static void ClearChildren(this Transform t, bool detach = false, bool immediateOutsidePlay = false)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject child = t.GetChild(i).gameObject;
                if (detach) child.transform.SetParent(null, false);
                if (immediateOutsidePlay && !Application.isPlaying) Object.DestroyImmediate(child);
                else Object.Destroy(child);
            }
        }
    }
}
