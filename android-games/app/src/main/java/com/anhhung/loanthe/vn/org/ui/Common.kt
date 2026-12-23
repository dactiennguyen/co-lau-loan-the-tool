package com.anhhung.loanthe.vn.org.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.RowScope
import androidx.compose.foundation.layout.WindowInsets
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawing
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.LazyListScope
import androidx.compose.foundation.lazy.LazyListState
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Card
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Surface
import androidx.compose.material3.Text
import androidx.compose.material3.TopAppBar
import androidx.compose.material3.TopAppBarDefaults
import androidx.compose.runtime.Composable
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.coerceAtLeast
import androidx.compose.ui.unit.dp
import com.anhhung.loanthe.vn.org.R
import com.anhhung.loanthe.vn.org.data.Element
import com.anhhung.loanthe.vn.org.data.Icons

private val CardShape = RoundedCornerShape(14.dp)
private val MaxContentWidth = 720.dp

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun Screen(
    title: @Composable () -> Unit,
    onBack: (() -> Unit)? = null,
    onSearch: (() -> Unit)? = null,
    bottomBar: @Composable () -> Unit = {},
    content: @Composable (PaddingValues) -> Unit,
) {
    Scaffold(
        topBar = {
            Column {
                TopAppBar(
                    title = title,
                    navigationIcon = { onBack?.let { BarButton(R.drawable.ic_back, "Quay lại", it) } },
                    actions = { onSearch?.let { BarButton(R.drawable.ic_search, "Tìm kiếm", it) } },
                    colors = TopAppBarDefaults.topAppBarColors(
                        containerColor = Night,
                        titleContentColor = Color.White,
                        navigationIconContentColor = Color.White,
                        actionIconContentColor = Color.White,
                    ),
                )
                Box(Modifier.fillMaxWidth().height(2.dp).background(Gold))
            }
        },
        bottomBar = bottomBar,
        containerColor = MaterialTheme.colorScheme.background,
        contentWindowInsets = WindowInsets.safeDrawing,
        content = content,
    )
}

@Composable
fun Screen(
    title: String,
    onBack: (() -> Unit)? = null,
    onSearch: (() -> Unit)? = null,
    bottomBar: @Composable () -> Unit = {},
    content: @Composable (PaddingValues) -> Unit,
) = Screen(
    { Text(title, style = MaterialTheme.typography.titleLarge, maxLines = 1, overflow = TextOverflow.Ellipsis) },
    onBack, onSearch, bottomBar, content,
)

@Composable
fun BarButton(icon: Int, label: String, onClick: () -> Unit) =
    IconButton(onClick) { Icon(painterResource(icon), label) }

/** Danh sách cuộn của một màn; trên máy tính bảng thì gom vào giữa. */
@Composable
fun Page(
    modifier: Modifier = Modifier,
    state: LazyListState = rememberLazyListState(),
    gap: Dp = 10.dp,
    content: LazyListScope.() -> Unit,
) = BoxWithConstraints(modifier.fillMaxSize()) {
    val side = ((maxWidth - MaxContentWidth) / 2).coerceAtLeast(16.dp)
    LazyColumn(
        Modifier.fillMaxSize(),
        state,
        PaddingValues(horizontal = side, vertical = 14.dp),
        verticalArrangement = Arrangement.spacedBy(gap),
        content = content,
    )
}

@Composable
fun Panel(
    modifier: Modifier = Modifier,
    onClick: (() -> Unit)? = null,
    color: Color = MaterialTheme.colorScheme.surface,
    content: @Composable ColumnScope.() -> Unit,
) {
    val colors = CardDefaults.cardColors(containerColor = color, contentColor = MaterialTheme.colorScheme.onSurface)
    if (onClick == null) {
        Card(modifier.fillMaxWidth(), CardShape, colors, content = content)
    } else {
        Card(onClick, modifier.fillMaxWidth(), shape = CardShape, colors = colors, content = content)
    }
}

/** Hình bên trái, tên và các dòng chữ bên phải. */
@Composable
fun IconRow(
    image: String,
    title: String,
    modifier: Modifier = Modifier,
    imageSize: Dp = 44.dp,
    onClick: (() -> Unit)? = null,
    color: Color = MaterialTheme.colorScheme.surface,
    body: @Composable ColumnScope.() -> Unit = {},
) = Panel(modifier, onClick, color) {
    Row(Modifier.padding(12.dp), Arrangement.spacedBy(12.dp), Alignment.CenterVertically) {
        AssetImage(image, Modifier.size(imageSize))
        Column(Modifier.weight(1f), Arrangement.spacedBy(3.dp)) {
            Text(title, style = MaterialTheme.typography.titleSmall)
            body()
        }
    }
}

@Composable
fun SectionTitle(text: String, icon: String? = null, modifier: Modifier = Modifier) =
    Row(
        modifier.fillMaxWidth().background(MaterialTheme.colorScheme.background).padding(vertical = 6.dp),
        Arrangement.spacedBy(8.dp),
        Alignment.CenterVertically,
    ) {
        icon?.let { AssetImage(Icons.path(it), Modifier.size(24.dp)) }
        Text(
            text,
            Modifier.semantics { heading() },
            MaterialTheme.colorScheme.primary,
            style = MaterialTheme.typography.titleMedium,
        )
    }

@Composable
fun Body(text: String, modifier: Modifier = Modifier) = Text(text, modifier, style = MaterialTheme.typography.bodyMedium)

@Composable
fun Note(text: String, modifier: Modifier = Modifier) =
    Text(text, modifier, MaterialTheme.colorScheme.onSurfaceVariant, style = MaterialTheme.typography.bodySmall)

@Composable
fun Tag(
    text: String,
    container: Color = MaterialTheme.colorScheme.surfaceVariant,
    content: Color = MaterialTheme.colorScheme.onSurfaceVariant,
) = Surface(color = container, contentColor = content, shape = RoundedCornerShape(6.dp)) {
    Text(text, Modifier.padding(horizontal = 7.dp, vertical = 2.dp), style = MaterialTheme.typography.bodySmall, maxLines = 1)
}

@Composable
fun LevelTag(level: Int) =
    Tag("Cấp $level", MaterialTheme.colorScheme.secondaryContainer, MaterialTheme.colorScheme.onSecondaryContainer)

@Composable
fun ElementTag(element: Element) =
    Row(
        Modifier.clip(RoundedCornerShape(6.dp)).background(element.color()).padding(horizontal = 7.dp, vertical = 2.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Text("Hệ ${element.title}", color = Color.White, style = MaterialTheme.typography.bodySmall)
    }

@Composable
fun TagRow(content: @Composable RowScope.() -> Unit) =
    Row(horizontalArrangement = Arrangement.spacedBy(6.dp), verticalAlignment = Alignment.CenterVertically, content = content)

fun money(amount: Int): String = "%,d".format(java.util.Locale.ROOT, amount).replace(',', '.')
