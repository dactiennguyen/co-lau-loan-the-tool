package com.anhhung.loanthe.vn.org.data

data class Topic(
    val name: String,
    val icon: String,
    val intro: String,
    val icons: List<Labelled>,
    val figure: String?,
    val caption: String,
    val lines: List<Line>,
)

data class Labelled(val icon: String, val label: String)

data class Line(val head: String, val text: String)

data class GuideGroup(val name: String, val icon: String, val topics: List<Topic>)

data class Tip(val icon: String, val title: String, val text: String)

data class TipGroup(val name: String, val icon: String, val tips: List<Tip>)

enum class MapGroup(val key: String, val title: String) {
    World("world", "Theo cấp"),
    LuyenNguc("ln", "Luyện Ngục"),
    Event("event", "Hoạt động"),
}

data class Spot(val x: Int, val y: Int)

data class Npc(val name: String, val at: Spot, val sheet: Int, val menu: List<String>)

/** [to] bằng 0 là lối ra Bản đồ thế giới. */
data class Portal(val to: Int, val name: String, val at: Spot)

/** Nhiệm vụ chính làm ở bản đồ này. [level] bằng 0 là không đòi cấp. */
data class MapQuest(val name: String, val level: Int, val steps: List<String>)

/** [width], [height] tính theo toạ độ trong game; ảnh có thể đã thu nhỏ. */
data class GameMap(
    val id: Int,
    val name: String,
    val width: Int,
    val height: Int,
    val level: Int,
    val quest: String,
    val group: MapGroup,
    val note: String,
    val lines: List<Line>,
    val quests: List<MapQuest>,
    val npcs: List<Npc>,
    val portals: List<Portal>,
)

enum class Element(val title: String, val icon: String) {
    Hoa("Hỏa", "element:0"),
    Loi("Lôi", "element:1"),
    Thuy("Thủy", "element:2"),
    ;

    companion object {
        fun of(name: String): Element? = entries.firstOrNull { it.title == name }
    }
}

enum class MobKind {
    Normal,

    /** Một con chung cho mọi người, ra ở một trong các chỗ đã ghi. */
    Boss,

    /** Chỉ ra trong Tiễu phỉ và Công thành, không có cấp cố định. */
    Clan,
}

/** [hp] chỉ có ở quái thường: máu boss chỉnh trong admin, máu quái Sứ quân tính theo từng trận. */
data class Mob(
    val id: Int,
    val name: String,
    val level: Int,
    val element: Element?,
    val hp: Int?,
    val sprite: Int,
    val kind: MobKind,
    val spots: Map<Int, List<Spot>>,
)

enum class Gender(val label: String) { Male("Nam"), Female("Nữ"), Both("") }

data class Item(
    val name: String,
    val desc: String,
    val icon: Int,
    val level: Int,
    val gender: Gender,
    val kind: String,
)

data class Skill(
    val id: Int,
    val name: String,
    val element: Element?,
    val mana: Int,
    val level: Int,
    val after: String,
    val desc: String,
)

data class Ingredient(val name: String, val icon: Int, val quantity: Int)

data class Craft(val name: String, val level: Int, val xu: Int, val lockedXu: Boolean, val inputs: List<Ingredient>)

data class Content(
    val guide: List<GuideGroup>,
    val tips: List<TipGroup>,
    val maps: List<GameMap>,
    val mobs: List<Mob>,
    val items: List<Item>,
    val skills: List<Skill>,
    val crafts: List<Craft>,
) {
    private val mapsById = maps.associateBy { it.id }
    private val mobsById = mobs.associateBy { it.id }
    private val mobsByMap = maps.associate { map ->
        map.id to mobs.filter { map.id in it.spots }.sortedWith(compareBy({ it.kind }, { it.level }))
    }

    fun map(id: Int): GameMap? = mapsById[id]

    fun mob(id: Int): Mob? = mobsById[id]

    fun mobsOn(map: GameMap): List<Mob> = mobsByMap[map.id].orEmpty()
}
