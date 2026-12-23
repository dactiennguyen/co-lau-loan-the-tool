package com.anhhung.loanthe.vn.org.data

import org.json.JSONArray
import org.json.JSONObject

/** Đọc các file `assets/data/<tên>.json` do `tools/export_content.py` sinh ra. */
class ContentReader(private val open: (name: String) -> String) {

    fun read() = Content(
        guide = list("guide", ::guideGroup),
        tips = list("tips", ::tipGroup),
        maps = list("maps", ::map),
        mobs = list("mobs", ::mob),
        items = list("items", ::item),
        skills = list("skills", ::skill),
        crafts = list("crafts", ::craft),
    )

    private fun <T> list(name: String, read: (JSONObject) -> T): List<T> = JSONArray(open(name)).objects(read)

    private fun guideGroup(o: JSONObject) =
        GuideGroup(o.getString("name"), o.getString("icon"), o.getJSONArray("topics").objects(::topic))

    private fun topic(o: JSONObject) = Topic(
        name = o.getString("name"),
        icon = o.getString("icon"),
        intro = o.optString("intro"),
        icons = o.optJSONArray("icons").objects { Labelled(it.getString("icon"), it.getString("label")) },
        figure = o.optString("figure").ifEmpty { null },
        caption = o.optString("caption"),
        lines = o.optJSONArray("lines").objects(::line),
    )

    private fun line(o: JSONObject) = Line(o.optString("head"), o.getString("text"))

    private fun tipGroup(o: JSONObject) = TipGroup(
        o.getString("name"),
        o.getString("icon"),
        o.getJSONArray("tips").objects { Tip(it.getString("icon"), it.getString("title"), it.getString("text")) },
    )

    private fun map(o: JSONObject) = GameMap(
        id = o.getInt("id"),
        name = o.getString("name"),
        width = o.getInt("w"),
        height = o.getInt("h"),
        level = o.getInt("level"),
        quest = o.optString("quest"),
        group = o.getString("group").let { key -> MapGroup.entries.first { it.key == key } },
        note = o.getString("note"),
        lines = o.getJSONArray("lines").objects(::line),
        quests = o.getJSONArray("quests").objects {
            MapQuest(it.getString("name"), it.getInt("level"), it.getJSONArray("steps").strings())
        },
        npcs = o.getJSONArray("npcs").objects {
            Npc(it.getString("name"), spot(it), it.getInt("sheet"), it.getJSONArray("menu").strings())
        },
        portals = o.getJSONArray("portals").objects { Portal(it.getInt("to"), it.getString("name"), spot(it)) },
    )

    private fun spot(o: JSONObject) = Spot(o.getInt("x"), o.getInt("y"))

    private fun mob(o: JSONObject) = Mob(
        id = o.getInt("id"),
        name = o.getString("name"),
        level = o.getInt("level"),
        element = Element.of(o.optString("element")),
        hp = if (o.has("hp")) o.getInt("hp") else null,
        sprite = o.getInt("sprite"),
        kind = o.getString("kind").let { key -> MobKind.entries.first { it.name.equals(key, ignoreCase = true) } },
        spots = o.getJSONObject("maps").let { maps ->
            maps.keys().asSequence().associate { id ->
                val spots = maps.getJSONArray(id)
                id.toInt() to List(spots.length()) { i ->
                    spots.getJSONArray(i).let { Spot(it.getInt(0), it.getInt(1)) }
                }
            }
        },
    )

    private fun item(o: JSONObject) = Item(
        name = o.getString("name"),
        desc = o.getString("desc"),
        icon = o.getInt("icon"),
        level = o.getInt("level"),
        gender = Gender.entries[o.getInt("gender")],
        kind = o.getString("kind"),
    )

    private fun skill(o: JSONObject) = Skill(
        id = o.getInt("id"),
        name = o.getString("name"),
        element = Element.of(o.getString("element")),
        mana = o.getInt("mana"),
        level = o.getInt("level"),
        after = o.optString("after"),
        desc = o.getString("desc"),
    )

    private fun craft(o: JSONObject) = Craft(
        name = o.getString("name"),
        level = o.getInt("level"),
        xu = o.getInt("xu"),
        lockedXu = o.getBoolean("xuKhoa"),
        inputs = o.getJSONArray("inputs").objects { Ingredient(it.getString("name"), it.getInt("icon"), it.getInt("qty")) },
    )
}

private fun <T> JSONArray?.objects(read: (JSONObject) -> T): List<T> =
    if (this == null) emptyList() else List(length()) { read(getJSONObject(it)) }

private fun JSONArray.strings(): List<String> = List(length()) { getString(it) }
