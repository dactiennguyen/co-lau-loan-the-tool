package com.anhhung.loanthe.vn.org

import com.anhhung.loanthe.vn.org.data.ContentReader
import com.anhhung.loanthe.vn.org.data.Hit
import com.anhhung.loanthe.vn.org.data.Icons
import com.anhhung.loanthe.vn.org.data.Search
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import java.io.File

/** Đọc đúng dữ liệu sẽ đóng vào app: hỏng chỗ nào thì lộ ở đây, trước khi người chơi bấm phải. */
class ContentTest {
    private val assets = File("src/main/assets")
    private val content = ContentReader { File(assets, "data/$it.json").readText() }.read()
    private val search = Search(content)

    @Test
    fun everyPictureExists() {
        val keys = content.guide.flatMap { g -> g.topics.flatMap { t -> t.icons.map { it.icon } + t.icon + listOfNotNull(t.figure) } + g.icon } +
            content.tips.flatMap { g -> g.tips.map { it.icon } + g.icon } +
            content.maps.flatMap { m -> m.npcs.filter { it.sheet != 0 }.map { "npc:${it.sheet}" } + "map:${m.id}" } +
            content.mobs.map { "mob:${it.sprite}" } +
            content.items.map { "item:${it.icon}" } +
            content.skills.map { "skill:${it.id}" } +
            content.crafts.flatMap { c -> c.inputs.map { "item:${it.icon}" } }
        val paths = keys.map(Icons::path) +
            content.maps.map { Icons.fullMap(it.id) } +
            content.mobs.map { Icons.mobOnMap(it.sprite) }
        assertEquals(emptyList<String>(), paths.distinct().filterNot { File(assets, it).exists() })
    }

    @Test
    fun portalsAndMobsPointToRealMaps() {
        val known = content.maps.map { it.id }.toSet()
        assertEquals(emptyList<Int>(), content.maps.flatMap { it.portals }.map { it.to }.filter { it != 0 && it !in known })
        assertEquals(emptyList<Int>(), content.mobs.flatMap { it.spots.keys }.filter { it !in known })
    }

    @Test
    fun everythingStandsInsideItsMap() {
        content.maps.forEach { map ->
            val spots = map.npcs.map { it.at } + map.portals.map { it.at } +
                content.mobsOn(map).flatMap { it.spots.getValue(map.id) }
            assertTrue(map.name, spots.all { it.x in 0..map.width && it.y in 0..map.height })
        }
    }

    @Test
    fun everyMapHasAGuide() {
        assertEquals(emptyList<String>(), content.maps.filter { it.note.isEmpty() || it.lines.size < 2 }.map { it.name })
        val unlocking = content.maps.map { it.quest }.filter { it.isNotEmpty() }
        assertEquals(emptyList<String>(), unlocking - content.maps.flatMap { it.quests }.map { it.name }.toSet())
    }

    @Test
    fun searchFindsTheMapOfAQuest() {
        val maps = search.find("lua ky lan").single { it.title == "Bản đồ" }.hits.map { (it as Hit.OfMap).map.name }
        assertEquals(listOf("Thiên Môn"), maps)
    }

    @Test
    fun searchIgnoresAccentsAndPutsNameMatchesFirst() {
        val hits = search.find("bach ho").flatMap { it.hits }
        assertTrue(hits.any { it is Hit.OfMap && it.map.name == "Hang Bạch Hổ" })
        val mob = search.find("ga dien").single { it.title == "Quái" }.hits.first() as Hit.OfMob
        assertEquals("Gà Điên", mob.mob.name)
        val tips = search.find("Bạch Hổ").single { it.title == "Mẹo" }.hits.map { (it as Hit.OfTip).tip }
        assertTrue(tips.first().title.contains("Bạch Hổ"))
    }

    @Test
    fun searchMatchesFromTheStartOfAWord() {
        val items = { q: String -> search.find(q).flatMap { it.hits }.filterIsInstance<Hit.OfItem>().map { it.item.name } }
        assertTrue("Thú cưng Hồ Ly" in items("ho l"))
        assertTrue("Thú cưng Hồ Ly" !in items("o ly"))
    }

    @Test
    fun blankOrUnknownSearchFindsNothing() {
        assertTrue(search.find("  ").isEmpty())
        assertTrue(search.find("zzzz").isEmpty())
    }
}
