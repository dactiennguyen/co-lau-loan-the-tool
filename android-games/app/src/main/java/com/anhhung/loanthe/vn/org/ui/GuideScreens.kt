package com.anhhung.loanthe.vn.org.ui

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.material3.FilterChip
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.derivedStateOf
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalUriHandler
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.dp
import com.anhhung.loanthe.vn.org.data.Content
import com.anhhung.loanthe.vn.org.data.Icons
import com.anhhung.loanthe.vn.org.data.Line
import com.anhhung.loanthe.vn.org.data.Tip
import com.anhhung.loanthe.vn.org.data.TipGroup
import com.anhhung.loanthe.vn.org.data.Topic
import kotlinx.coroutines.launch
import java.util.Calendar

private const val PRIVACY_PAGE = "https://anhhungloanthe.com/chinh-sach-rieng-tu/cam-nang"

@Composable
fun GuideScreen(content: Content, go: Navigator, tabs: @Composable () -> Unit) =
    Screen("Anh Hùng Loạn Thế", onSearch = go::search, bottomBar = tabs) { padding ->
        Page(Modifier.padding(padding)) {
            item { TipOfTheDay(content.tips) }
            content.guide.forEachIndexed { g, group ->
                item { SectionTitle(group.name, group.icon) }
                itemsIndexed(group.topics) { t, topic ->
                    TopicRow(topic) { go.topic(g, t) }
                }
            }
            item { PrivacyLink() }
        }
    }

/** Google Play đòi app có link tới chính sách. App không có quyền mạng: trình duyệt của máy mở trang này. */
@Composable
private fun PrivacyLink() {
    val browser = LocalUriHandler.current
    // Máy không có trình duyệt thì openUri báo lỗi: bỏ qua, không để app bị tắt.
    Panel(onClick = { runCatching { browser.openUri(PRIVACY_PAGE) } }) {
        Text("Chính sách quyền riêng tư", Modifier.padding(14.dp), style = MaterialTheme.typography.titleSmall)
    }
}

@Composable
fun TopicRow(topic: Topic, onClick: () -> Unit) =
    IconRow(Icons.path(topic.icon), topic.name, onClick = onClick) {
        val summary = topic.intro.ifEmpty { topic.lines.firstOrNull()?.text.orEmpty() }
        Text(
            summary,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
            style = MaterialTheme.typography.bodySmall,
            maxLines = 2,
            overflow = TextOverflow.Ellipsis,
        )
    }

@Composable
private fun TipOfTheDay(groups: List<TipGroup>) {
    val tips = remember(groups) { groups.flatMap { it.tips } }
    val day = remember { Calendar.getInstance().get(Calendar.DAY_OF_YEAR) }
    // Bước nhảy nguyên tố để hai ngày liền nhau không rơi vào cùng một nhóm.
    val tip = tips[day * 37 % tips.size]
    Panel(color = MaterialTheme.colorScheme.secondaryContainer) {
        Column(Modifier.padding(14.dp), Arrangement.spacedBy(6.dp)) {
            Text("Mẹo hôm nay", style = MaterialTheme.typography.bodySmall)
            Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                AssetImage(Icons.path(tip.icon), Modifier.size(40.dp))
                Column(verticalArrangement = Arrangement.spacedBy(3.dp)) {
                    Text(tip.title, style = MaterialTheme.typography.titleMedium)
                    Body(tip.text)
                }
            }
        }
    }
}

@OptIn(ExperimentalLayoutApi::class)
@Composable
fun TopicScreen(topic: Topic, go: Navigator) =
    Screen(topic.name, onBack = go::back, onSearch = go::search) { padding ->
        // Hình trùng tên với một dòng thì đứng ngay trước dòng đó; còn lại xếp thành hàng ở trên.
        val heads = topic.lines.map { it.head }
        val inline = topic.icons.filter { it.label in heads }.associate { it.label to it.icon }
        val loose = topic.icons.filter { it.label !in heads }
        Page(Modifier.padding(padding)) {
            if (topic.intro.isNotEmpty()) item { Body(topic.intro) }
            if (loose.isNotEmpty()) {
                item {
                    Panel {
                        FlowRow(
                            Modifier.fillMaxWidth().padding(12.dp),
                            Arrangement.spacedBy(14.dp),
                            Arrangement.spacedBy(10.dp),
                        ) {
                            loose.forEach { icon ->
                                Row(verticalAlignment = Alignment.CenterVertically) {
                                    AssetImage(Icons.path(icon.icon), Modifier.size(32.dp))
                                    Note(icon.label, Modifier.padding(start = 6.dp))
                                }
                            }
                        }
                    }
                }
            }
            topic.figure?.let { figure ->
                item {
                    Panel {
                        Column(Modifier.fillMaxWidth().padding(12.dp), horizontalAlignment = Alignment.CenterHorizontally) {
                            AssetImage(Icons.path(figure), Modifier.fillMaxWidth().heightIn(max = 240.dp), topic.caption)
                            if (topic.caption.isNotEmpty()) Note(topic.caption, Modifier.padding(top = 6.dp))
                        }
                    }
                }
            }
            items(topic.lines) { line ->
                Panel {
                    Row(Modifier.padding(12.dp), Arrangement.spacedBy(12.dp)) {
                        inline[line.head]?.let { AssetImage(Icons.path(it), Modifier.size(36.dp)) }
                        LineText(line)
                    }
                }
            }
        }
    }

/** Tên dòng và lời giải thích bên dưới. */
@Composable
fun LineText(line: Line) = Column(verticalArrangement = Arrangement.spacedBy(3.dp)) {
    if (line.head.isNotEmpty()) Text(line.head, style = MaterialTheme.typography.titleSmall)
    Body(line.text.replaceFirstChar { it.uppercase() })
}

@Composable
fun TipsScreen(groups: List<TipGroup>, go: Navigator, tabs: @Composable () -> Unit) =
    Screen("Mẹo chơi", onSearch = go::search, bottomBar = tabs) { padding ->
        val list = rememberLazyListState()
        val chips = rememberLazyListState()
        val scope = rememberCoroutineScope()
        // Vị trí tiêu đề từng nhóm trong danh sách: mỗi nhóm là một tiêu đề và các mẹo của nó.
        val starts = remember(groups) { groups.runningFold(0) { at, group -> at + 1 + group.tips.size }.dropLast(1) }
        val current by remember(starts) {
            derivedStateOf {
                // Kéo tới đáy thì nhóm cuối có thể chưa lên tới đỉnh.
                val atEnd = list.canScrollBackward && !list.canScrollForward
                if (atEnd) starts.lastIndex else starts.indexOfLast { it <= list.firstVisibleItemIndex }
            }
        }
        LaunchedEffect(current) { chips.animateScrollToItem(current) }

        Column(Modifier.padding(padding)) {
            LazyRow(
                state = chips,
                contentPadding = PaddingValues(horizontal = 16.dp, vertical = 4.dp),
                horizontalArrangement = Arrangement.spacedBy(8.dp),
            ) {
                itemsIndexed(groups) { i, group ->
                    FilterChip(
                        selected = i == current,
                        onClick = { scope.launch { list.scrollToItem(starts[i]) } },
                        label = { Text(group.name) },
                        leadingIcon = { AssetImage(Icons.path(group.icon), Modifier.size(20.dp)) },
                    )
                }
            }
            Page(state = list) {
                groups.forEach { group ->
                    stickyHeader { SectionTitle(group.name, group.icon) }
                    items(group.tips) { TipRow(it) }
                }
            }
        }
    }

@Composable
fun TipRow(tip: Tip) = Panel {
    Row(Modifier.padding(12.dp), Arrangement.spacedBy(12.dp)) {
        AssetImage(Icons.path(tip.icon), Modifier.size(40.dp))
        Column(verticalArrangement = Arrangement.spacedBy(3.dp)) {
            Text(tip.title, style = MaterialTheme.typography.titleSmall)
            Body(tip.text)
        }
    }
}
