package com.anhhung.loanthe.vn.org.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyListScope
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.text.KeyboardActions
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.FilterChip
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.SecondaryTabRow
import androidx.compose.material3.Tab
import androidx.compose.material3.Text
import androidx.compose.material3.TextField
import androidx.compose.material3.TextFieldDefaults
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.focus.FocusRequester
import androidx.compose.ui.focus.focusRequester
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalFocusManager
import androidx.compose.ui.text.input.ImeAction
import androidx.compose.ui.unit.dp
import com.anhhung.loanthe.vn.org.R
import com.anhhung.loanthe.vn.org.data.Content
import com.anhhung.loanthe.vn.org.data.Craft
import com.anhhung.loanthe.vn.org.data.Element
import com.anhhung.loanthe.vn.org.data.Gender
import com.anhhung.loanthe.vn.org.data.Hit
import com.anhhung.loanthe.vn.org.data.Icons
import com.anhhung.loanthe.vn.org.data.Item
import com.anhhung.loanthe.vn.org.data.Mob
import com.anhhung.loanthe.vn.org.data.MobKind
import com.anhhung.loanthe.vn.org.data.Search
import com.anhhung.loanthe.vn.org.data.Skill

private enum class Book(val title: String) { Mobs("Quái"), Items("Vật phẩm"), Skills("Kỹ năng"), Crafts("Chế tạo") }

private const val ALL = "Tất cả"
private const val BOSS = "Boss"

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun LookupScreen(content: Content, go: Navigator, tabs: @Composable () -> Unit) =
    Screen("Tra cứu", onSearch = go::search, bottomBar = tabs) { padding ->
        var book by rememberSaveable { mutableStateOf(Book.Mobs) }
        Column(Modifier.padding(padding)) {
            SecondaryTabRow(book.ordinal, containerColor = MaterialTheme.colorScheme.surface) {
                Book.entries.forEach { Tab(it == book, { book = it }, text = { Text(it.title, maxLines = 1) }) }
            }
            when (book) {
                Book.Mobs -> Filtered(listOf(ALL, BOSS) + Element.entries.map { it.title }) { filter ->
                    items(content.mobs.filter { it.matches(filter) }.sortedWith(compareBy({ it.kind == MobKind.Clan }, { it.level })), { it.id }) { mob ->
                        MobRow(mob) { go.mob(mob.id) }
                    }
                }
                Book.Items -> Filtered(listOf(ALL) + content.items.map { it.kind }.distinct().sorted()) { filter ->
                    items(content.items.filter { filter == ALL || it.kind == filter }.sortedBy { it.level }) { ItemRow(it) }
                }
                Book.Skills -> Filtered(listOf(ALL) + Element.entries.map { it.title }) { filter ->
                    items(content.skills.filter { filter == ALL || it.element?.title == filter }, { it.id }) { SkillRow(it) }
                }
                Book.Crafts -> Page { items(content.crafts) { CraftRow(it) } }
            }
        }
    }

private fun Mob.matches(filter: String) = when (filter) {
    ALL -> true
    BOSS -> kind == MobKind.Boss
    else -> element?.title == filter
}

/** Hàng nút lọc và danh sách bên dưới; đổi bộ lọc thì về đầu danh sách. */
@Composable
private fun Filtered(filters: List<String>, rows: LazyListScope.(filter: String) -> Unit) {
    var filter by rememberSaveable { mutableStateOf(filters.first()) }
    val list = rememberLazyListState()
    Column {
        LazyRow(
            contentPadding = PaddingValues(horizontal = 16.dp, vertical = 4.dp),
            horizontalArrangement = Arrangement.spacedBy(8.dp),
        ) {
            items(filters) { name ->
                FilterChip(
                    name == filter,
                    {
                        filter = name
                        list.requestScrollToItem(0)
                    },
                    { Text(name) },
                )
            }
        }
        Page(state = list) { rows(filter) }
    }
}

@Composable
fun MobRow(mob: Mob, color: Color = MaterialTheme.colorScheme.surface, onClick: () -> Unit) =
    IconRow(Icons.path("mob:${mob.sprite}"), mob.name, imageSize = 56.dp, onClick = onClick, color = color) {
        MobTags(mob)
    }

@Composable
fun MobTags(mob: Mob) = TagRow {
    if (mob.kind != MobKind.Clan) LevelTag(mob.level)
    mob.element?.let { ElementTag(it) }
    when (mob.kind) {
        MobKind.Normal -> Unit
        MobKind.Boss -> Tag("Boss", BossRed, Color.White)
        MobKind.Clan -> Tag("Sứ quân")
    }
}

@Composable
fun ItemRow(item: Item) = IconRow(Icons.path("item:${item.icon}"), item.name, imageSize = 52.dp) {
    TagRow {
        Tag(item.kind)
        if (item.level > 1) LevelTag(item.level)
        if (item.gender != Gender.Both) Tag(item.gender.label)
    }
    if (item.desc.isNotEmpty()) Note(item.desc)
}

@Composable
fun SkillRow(skill: Skill) = IconRow(Icons.path("skill:${skill.id}"), skill.name, imageSize = 48.dp) {
    TagRow {
        skill.element?.let { ElementTag(it) }
        LevelTag(skill.level)
        Tag("${skill.mana} nội lực")
    }
    Body(skill.desc)
    if (skill.after.isNotEmpty()) Note("Học sau ${skill.after}")
}

@OptIn(ExperimentalLayoutApi::class)
@Composable
fun CraftRow(craft: Craft) = Panel {
    Column(Modifier.padding(12.dp), Arrangement.spacedBy(8.dp)) {
        Text(craft.name, style = MaterialTheme.typography.titleSmall)
        TagRow {
            if (craft.level > 1) LevelTag(craft.level)
            if (craft.xu > 0) Tag("${money(craft.xu)} ${if (craft.lockedXu) "Xu khóa" else "Xu"}")
        }
        FlowRow(
            Modifier.fillMaxWidth(),
            Arrangement.spacedBy(14.dp),
            Arrangement.spacedBy(6.dp),
        ) {
            craft.inputs.forEach { input ->
                Row(verticalAlignment = Alignment.CenterVertically) {
                    AssetImage(Icons.path("item:${input.icon}"), Modifier.size(34.dp))
                    Note("${money(input.quantity)} ${input.name}", Modifier.padding(start = 6.dp))
                }
            }
        }
    }
}

@Composable
fun SearchScreen(search: Search, go: Navigator) {
    var query by rememberSaveable { mutableStateOf("") }
    val found = remember(query) { search.find(query) }
    val focus = remember { FocusRequester() }
    // Quay lại từ một kết quả thì không bật bàn phím che danh sách nữa.
    var opened by rememberSaveable { mutableStateOf(false) }
    LaunchedEffect(Unit) {
        if (!opened) focus.requestFocus()
        opened = true
    }
    Screen({ SearchField(query, { query = it }, focus) }, onBack = go::back) { padding ->
        Page(Modifier.padding(padding)) {
            if (found.isEmpty()) {
                item {
                    Note(
                        if (query.isBlank()) "Tìm bài hướng dẫn, mẹo, bản đồ, quái, kỹ năng, vật phẩm. Gõ không dấu cũng được."
                        else "Không có gì khớp với “${query.trim()}”. Thử gõ ngắn hơn.",
                    )
                }
            }
            found.forEach { section ->
                stickyHeader { SectionTitle("${section.title} (${section.hits.size})") }
                items(section.hits) { HitRow(it, go) }
            }
        }
    }
}

@Composable
private fun HitRow(hit: Hit, go: Navigator) = when (hit) {
    is Hit.OfTopic -> TopicRow(hit.topic) { go.topic(hit.group, hit.index) }
    is Hit.OfTip -> TipRow(hit.tip)
    is Hit.OfMap -> IconRow(Icons.path("map:${hit.map.id}"), hit.map.name, imageSize = 56.dp, onClick = { go.map(hit.map.id) })
    is Hit.OfMob -> MobRow(hit.mob) { go.mob(hit.mob.id) }
    is Hit.OfSkill -> SkillRow(hit.skill)
    is Hit.OfItem -> ItemRow(hit.item)
    is Hit.OfCraft -> CraftRow(hit.craft)
}

@Composable
private fun SearchField(query: String, onChange: (String) -> Unit, focus: FocusRequester) {
    val focusManager = LocalFocusManager.current
    TextField(
        query,
        onChange,
        Modifier.focusRequester(focus).fillMaxWidth(),
        placeholder = { Text("Tìm kiếm") },
        trailingIcon = {
            if (query.isNotEmpty()) {
                BarButton(R.drawable.ic_close, "Xoá chữ") {
                    onChange("")
                    focus.requestFocus()
                }
            }
        },
        singleLine = true,
        keyboardOptions = KeyboardOptions(imeAction = ImeAction.Search),
        keyboardActions = KeyboardActions(onSearch = { focusManager.clearFocus() }),
        colors = TextFieldDefaults.colors(
            focusedTextColor = Color.White,
            unfocusedTextColor = Color.White,
            cursorColor = Gold,
            focusedContainerColor = Night,
            unfocusedContainerColor = Night,
            focusedIndicatorColor = Color.Transparent,
            unfocusedIndicatorColor = Color.Transparent,
            focusedPlaceholderColor = Color(0xFFB8C0E6),
            unfocusedPlaceholderColor = Color(0xFFB8C0E6),
            focusedTrailingIconColor = Color.White,
            unfocusedTrailingIconColor = Color.White,
        ),
    )
}
