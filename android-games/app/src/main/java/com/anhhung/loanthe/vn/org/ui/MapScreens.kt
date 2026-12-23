package com.anhhung.loanthe.vn.org.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.aspectRatio
import androidx.compose.foundation.layout.fillMaxHeight
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.grid.GridCells
import androidx.compose.foundation.lazy.grid.GridItemSpan
import androidx.compose.foundation.lazy.grid.LazyVerticalGrid
import androidx.compose.foundation.lazy.grid.items
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.anhhung.loanthe.vn.org.R
import com.anhhung.loanthe.vn.org.data.Content
import com.anhhung.loanthe.vn.org.data.GameMap
import com.anhhung.loanthe.vn.org.data.Icons
import com.anhhung.loanthe.vn.org.data.MapGroup
import com.anhhung.loanthe.vn.org.data.MapQuest
import com.anhhung.loanthe.vn.org.data.Mob
import com.anhhung.loanthe.vn.org.data.MobKind
import com.anhhung.loanthe.vn.org.data.Npc
import com.anhhung.loanthe.vn.org.data.Portal

@Composable
fun MapsScreen(content: Content, go: Navigator, tabs: @Composable () -> Unit) =
    Screen("Bản đồ", onSearch = go::search, bottomBar = tabs) { padding ->
        LazyVerticalGrid(
            GridCells.Adaptive(160.dp),
            Modifier.padding(padding).fillMaxSize(),
            contentPadding = PaddingValues(16.dp),
            verticalArrangement = Arrangement.spacedBy(12.dp),
            horizontalArrangement = Arrangement.spacedBy(12.dp),
        ) {
            MapGroup.entries.forEach { group ->
                item(span = { GridItemSpan(maxLineSpan) }) { SectionTitle(group.title) }
                items(content.maps.filter { it.group == group }) { map -> MapCard(content, map) { go.map(map.id) } }
            }
        }
    }

@Composable
private fun MapCard(content: Content, map: GameMap, onClick: () -> Unit) = Panel(onClick = onClick) {
    AssetImage(Icons.path("map:${map.id}"), Modifier.fillMaxWidth().aspectRatio(16f / 9), scale = ContentScale.Crop)
    Column(Modifier.padding(10.dp), Arrangement.spacedBy(4.dp)) {
        Text(map.name, style = MaterialTheme.typography.titleSmall, maxLines = 1, overflow = TextOverflow.Ellipsis)
        Note(summary(map, content.mobsOn(map)))
    }
}

/** Cấp quái nói rõ hơn cấp vào bản đồ; nơi không có quái thì nói số NPC. */
fun summary(map: GameMap, mobs: List<Mob>): String {
    val levels = mobs.filter { it.kind == MobKind.Normal }
        .ifEmpty { mobs.filter { it.kind == MobKind.Boss } }
        .map { it.level }
    return when {
        levels.isEmpty() -> "${map.npcs.size} NPC"
        levels.min() == levels.max() -> "Quái cấp ${levels.min()}"
        else -> "Quái cấp ${levels.min()}–${levels.max()}"
    }
}

@Composable
fun MapScreen(content: Content, map: GameMap, startMob: Mob?, go: Navigator) =
    Screen(map.name, onBack = go::back, onSearch = go::search) { padding ->
        val mobs = content.mobsOn(map)
        var pick by remember(map) { mutableStateOf(startMob?.let(Pick::OfMob) as Pick?) }
        // Chọn lại đúng thứ đang chọn thì bỏ chọn.
        val choose = { chosen: Pick? -> pick = if (chosen == pick) null else chosen }

        BoxWithConstraints(Modifier.padding(padding).fillMaxSize()) {
            if (maxWidth > maxHeight) {
                Row {
                    MapView(map, mobs, pick, choose, Modifier.weight(1.4f).fillMaxHeight())
                    MapDetails(content, map, mobs, pick, choose, go, Modifier.weight(1f))
                }
            } else {
                val mapHeight = maxHeight * 0.48f
                Column {
                    MapView(map, mobs, pick, choose, Modifier.fillMaxWidth().height(mapHeight))
                    MapDetails(content, map, mobs, pick, choose, go, Modifier.weight(1f))
                }
            }
        }
    }

@Composable
private fun MapDetails(
    content: Content,
    map: GameMap,
    mobs: List<Mob>,
    pick: Pick?,
    onPick: (Pick?) -> Unit,
    go: Navigator,
    modifier: Modifier,
) = Column(modifier) {
    pick?.let { PickBar(content, it, { onPick(null) }, go) }
    val chosen = MaterialTheme.colorScheme.surfaceVariant
    val plain = MaterialTheme.colorScheme.surface
    Page(gap = 8.dp) {
        item {
            Column(verticalArrangement = Arrangement.spacedBy(4.dp)) {
                if (map.level > 0) Body("Vào được từ cấp ${map.level}.")
                if (map.quest.isNotEmpty()) Body("Mở bằng nhiệm vụ “${map.quest}”.")
                if (map.note.isNotEmpty()) Body(map.note)
                Note("Kéo và chụm hai ngón trên bản đồ. Chạm vào quái, NPC hay cổng để xem.")
            }
        }
        item { SectionTitle("Hướng dẫn") }
        item {
            Panel { Column(Modifier.padding(12.dp), Arrangement.spacedBy(10.dp)) { map.lines.forEach { LineText(it) } } }
        }
        if (mobs.isNotEmpty()) {
            item { SectionTitle("Quái") }
            items(mobs) { mob ->
                val own = Pick.OfMob(mob)
                MobRow(mob, if (own == pick) chosen else plain) { onPick(own) }
            }
        }
        if (map.quests.isNotEmpty()) {
            item { SectionTitle("Nhiệm vụ chính ở đây") }
            items(map.quests) { QuestRow(it) }
        }
        if (map.npcs.isNotEmpty()) {
            item { SectionTitle("NPC") }
            items(map.npcs) { npc ->
                val own = Pick.OfNpc(npc)
                NpcRow(npc, if (own == pick) chosen else plain) { onPick(own) }
            }
        }
        if (map.portals.isNotEmpty()) {
            item { SectionTitle("Cổng") }
            items(map.portals) { portal ->
                val own = Pick.OfPortal(portal)
                IconRow(
                    portal.picture(),
                    portal.title(),
                    imageSize = 40.dp,
                    onClick = { onPick(own) },
                    color = if (own == pick) chosen else plain,
                )
            }
        }
    }
}

/** Các bước theo đúng thứ tự phải làm. */
@Composable
private fun QuestRow(quest: MapQuest) = Panel {
    Column(Modifier.padding(12.dp), Arrangement.spacedBy(4.dp)) {
        Text(quest.name, style = MaterialTheme.typography.titleSmall)
        if (quest.level > 0) TagRow { LevelTag(quest.level) }
        quest.steps.forEachIndexed { i, step -> Body("${i + 1}. $step") }
    }
}

private fun Portal.picture() = Icons.path(if (to == 0) "art:i-map" else "map:$to")

private fun Portal.title() = if (to == 0) "Bản đồ thế giới" else name

@Composable
private fun NpcRow(npc: Npc, color: Color, onClick: () -> Unit) = IconRow(
    Icons.path(if (npc.sheet == 0) "art:i-char" else "npc:${npc.sheet}"),
    npc.name,
    onClick = onClick,
    color = color,
) {
    if (npc.menu.isNotEmpty()) Note(npc.menu.joinToString(" · "))
}

/** Thanh dưới bản đồ: đang chọn gì, và đi tiếp tới đâu. */
@Composable
private fun PickBar(content: Content, pick: Pick, onClose: () -> Unit, go: Navigator) =
    Surface(color = Night, contentColor = Color.White) {
        Row(
            Modifier.fillMaxWidth().padding(start = 16.dp),
            Arrangement.spacedBy(10.dp),
            Alignment.CenterVertically,
        ) {
            val name = when (pick) {
                is Pick.OfMob -> pick.mob.name
                is Pick.OfNpc -> pick.npc.name
                is Pick.OfPortal -> pick.portal.title()
            }
            Column(Modifier.weight(1f)) {
                Text(name, style = MaterialTheme.typography.titleSmall, maxLines = 1, overflow = TextOverflow.Ellipsis)
                if (pick is Pick.OfMob && pick.mob.kind == MobKind.Boss) {
                    Text("Có thể ra ở các chỗ khoanh vàng", style = MaterialTheme.typography.bodySmall)
                }
            }
            when (pick) {
                is Pick.OfMob -> GoldButton("Chi tiết") { go.mob(pick.mob.id) }
                is Pick.OfPortal -> content.map(pick.portal.to)?.let { GoldButton("Tới đó") { go.map(it.id) } }
                is Pick.OfNpc -> Unit
            }
            BarButton(R.drawable.ic_close, "Bỏ chọn", onClose)
        }
    }

@Composable
private fun GoldButton(text: String, onClick: () -> Unit) =
    TextButton(onClick) { Text(text, color = Gold, style = MaterialTheme.typography.titleSmall) }

@Composable
fun MobScreen(content: Content, mob: Mob, go: Navigator) =
    Screen(mob.name, onBack = go::back, onSearch = go::search) { padding ->
        Page(Modifier.padding(padding)) {
            item {
                Panel {
                    Column(
                        Modifier.fillMaxWidth().padding(16.dp),
                        Arrangement.spacedBy(12.dp),
                        Alignment.CenterHorizontally,
                    ) {
                        AssetImage(Icons.path("mob:${mob.sprite}"), Modifier.size(150.dp), mob.name)
                        MobTags(mob)
                        mob.hp?.let { Body("Sinh lực ${money(it)}") }
                        when (mob.kind) {
                            MobKind.Normal -> Unit
                            MobKind.Boss -> Note("Chạm một bản đồ bên dưới để xem các chỗ boss có thể ra.")
                            MobKind.Clan -> Note("Chỉ ra trong hoạt động Sứ quân, không có cấp cố định.")
                        }
                    }
                }
            }
            item { SectionTitle("Gặp ở đâu") }
            items(content.maps.filter { it.id in mob.spots }) { map ->
                IconRow(Icons.path("map:${map.id}"), map.name, imageSize = 56.dp, onClick = { go.map(map.id, mob.id) }) {
                    if (mob.kind == MobKind.Normal) Note("${mob.spots.getValue(map.id).size} chỗ đứng")
                }
            }
        }
    }
