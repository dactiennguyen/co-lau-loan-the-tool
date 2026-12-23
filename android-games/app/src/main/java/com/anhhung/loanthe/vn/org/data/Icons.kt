package com.anhhung.loanthe.vn.org.data

/**
 * Đường dẫn ảnh trong assets từ khoá của nội dung (`chess:0`, `item:12`...).
 * Cùng quy tắc với `image_of` trong `tools/export_content.py`.
 */
object Icons {
    fun path(key: String): String {
        val kind = key.substringBefore(':')
        val name = key.substringAfter(':')
        return when (kind) {
            "chess" -> "img/ui/chess_$name.webp"
            "element" -> "img/ui/element_$name.webp"
            "art" -> "img/ui/$name.webp"
            "map" -> "img/map/${name}t.webp"
            "skill", "item", "mob", "npc" -> "img/$kind/$name.webp"
            else -> error("Khoá ảnh lạ: $key")
        }
    }

    fun fullMap(id: Int) = "img/map/$id.webp"

    /** Dáng đứng trên bản đồ, khác dáng trong trận của `mob:`. */
    fun mobOnMap(sprite: Int) = "img/mob/${sprite}w.webp"
}
