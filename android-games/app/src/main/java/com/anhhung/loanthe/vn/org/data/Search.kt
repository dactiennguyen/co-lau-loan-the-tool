package com.anhhung.loanthe.vn.org.data

import java.text.Normalizer

sealed interface Hit {
    data class OfTopic(val group: Int, val index: Int, val topic: Topic) : Hit
    data class OfTip(val group: String, val tip: Tip) : Hit
    data class OfMap(val map: GameMap) : Hit
    data class OfMob(val mob: Mob) : Hit
    data class OfSkill(val skill: Skill) : Hit
    data class OfItem(val item: Item) : Hit
    data class OfCraft(val craft: Craft) : Hit
}

data class HitSection(val title: String, val hits: List<Hit>)

/** Tìm trong mọi mục, gõ không dấu hay gõ dở một tiếng cũng ra. Món khớp ở tên đứng trước món chỉ khớp ở nội dung. */
class Search(content: Content) {
    private class Entry(val hit: Hit, name: String, body: String) {
        val name = words(name)
        val all = words("$name $body")
    }

    private val sections: List<Pair<String, List<Entry>>> = listOf(
        "Bài hướng dẫn" to content.guide.flatMapIndexed { g, group ->
            group.topics.mapIndexed { t, topic ->
                Entry(
                    Hit.OfTopic(g, t, topic),
                    topic.name,
                    topic.intro + " " + topic.lines.joinToString(" ") { "${it.head} ${it.text}" },
                )
            }
        },
        "Mẹo" to content.tips.flatMap { group ->
            group.tips.map { Entry(Hit.OfTip(group.name, it), it.title, it.text) }
        },
        "Bản đồ" to content.maps.map { map ->
            val npcs = map.npcs.joinToString(" ") { "${it.name} ${it.menu.joinToString(" ")}" }
            val lines = map.lines.joinToString(" ") { "${it.head} ${it.text}" }
            Entry(Hit.OfMap(map), map.name, "$npcs ${map.quests.joinToString(" ") { it.name }} $lines")
        },
        "Quái" to content.mobs.map { Entry(Hit.OfMob(it), it.name, "") },
        "Kỹ năng" to content.skills.map { Entry(Hit.OfSkill(it), it.name, it.desc) },
        "Vật phẩm" to content.items.map { Entry(Hit.OfItem(it), it.name, it.desc) },
        "Chế tạo" to content.crafts.map { craft ->
            Entry(Hit.OfCraft(craft), craft.name, craft.inputs.joinToString(" ") { it.name })
        },
    )

    fun find(query: String): List<HitSection> {
        val phrase = words(query)
        if (phrase.isBlank()) return emptyList()
        val words = phrase.trim().split(' ').map { " $it" }
        return sections.mapNotNull { (title, entries) ->
            entries.filter { e -> words.all { it in e.all } }
                .sortedBy { e ->
                    when {
                        phrase in e.name -> 0
                        words.all { it in e.name } -> 1
                        phrase in e.all -> 2
                        else -> 3
                    }
                }
                .takeIf { it.isNotEmpty() }
                ?.let { found -> HitSection(title, found.map { it.hit }) }
        }
    }

    companion object {
        private val marks = Regex("\\p{M}+")
        private val gaps = Regex("[^a-z0-9]+")

        /** Bỏ dấu; mỗi tiếng có một dấu cách đứng trước, nên " ho" khớp "hổ" mà không khớp "cho". */
        private fun words(text: String): String =
            Normalizer.normalize(" $text".lowercase(), Normalizer.Form.NFD)
                .replace(marks, "").replace('đ', 'd').replace(gaps, " ").trimEnd()
    }
}
