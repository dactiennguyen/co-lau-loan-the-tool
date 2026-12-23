package com.anhhung.loanthe.vn.org.ui

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.foundation.gestures.detectTransformGestures
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.produceState
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clipToBounds
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Rect
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.FilterQuality
import androidx.compose.ui.graphics.ImageBitmap
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.TextMeasurer
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.drawText
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.rememberTextMeasurer
import androidx.compose.ui.unit.IntOffset
import androidx.compose.ui.unit.IntSize
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.compose.ui.unit.toSize
import com.anhhung.loanthe.vn.org.data.GameMap
import com.anhhung.loanthe.vn.org.data.Icons
import com.anhhung.loanthe.vn.org.data.Mob
import com.anhhung.loanthe.vn.org.data.MobKind
import com.anhhung.loanthe.vn.org.data.Npc
import com.anhhung.loanthe.vn.org.data.Portal
import com.anhhung.loanthe.vn.org.data.Spot
import kotlin.math.roundToInt

/** Thứ người dùng đang chọn trên bản đồ. */
sealed interface Pick {
    data class OfMob(val mob: Mob) : Pick
    data class OfNpc(val npc: Npc) : Pick
    data class OfPortal(val portal: Portal) : Pick
}

private class Mark(val pick: Pick, val spot: Spot, val image: String?, val label: String?) {
    /** Khung hình theo đơn vị game: chân ở giữa đáy. Ảnh trong game vẽ ở nửa cỡ file. */
    fun size(image: ImageBitmap?): Size =
        if (image == null) Size(PORTAL_UNITS, PORTAL_UNITS) else Size(image.width / 2f, image.height / 2f)

    private companion object {
        const val PORTAL_UNITS = 44f
    }
}

private val LabelStyle = TextStyle(Color.White, 11.sp, FontWeight.SemiBold)

/** Cả tấm bản đồ, kéo và chụm được, có quái, NPC, cổng đứng đúng chỗ. Boss và quái Sứ quân chỉ hiện khi được chọn. */
@Composable
fun MapView(map: GameMap, mobs: List<Mob>, pick: Pick?, onPick: (Pick?) -> Unit, modifier: Modifier = Modifier) {
    val camera = remember(map) { MapCamera(Size(map.width.toFloat(), map.height.toFloat())) }
    val marks = remember(map, mobs, pick) { marks(map, mobs, pick) }
    val ground by rememberAsset(Icons.fullMap(map.id))
    val sprites = rememberSprites(map, mobs)
    val text = rememberTextMeasurer()
    val tapped by rememberUpdatedState { at: Offset -> onPick(hit(marks, sprites, camera, at)) }

    // Khung nhìn có cỡ rồi mới kéo tới chỗ đang chọn được.
    LaunchedEffect(pick, camera.viewport) {
        camera.reveal(marks.filter { it.pick == pick }.map { it.spot })
    }

    Canvas(
        modifier
            .background(Color(0xFF0B1020))
            .clipToBounds()
            .onSizeChanged { camera.resize(it.toSize()) }
            .pointerInput(camera) { detectTransformGestures { at, pan, zoom, _ -> camera.move(at, pan, zoom) } }
            .pointerInput(camera) { detectTapGestures(onDoubleTap = camera::toggleZoom, onTap = { tapped(it) }) }
            .semantics { contentDescription = "Bản đồ ${map.name}" },
    ) {
        val image = ground ?: return@Canvas
        if (camera.scale == 0f) return@Canvas
        val corner = camera.toScreen(Spot(0, 0))
        drawImage(
            image,
            dstOffset = IntOffset(corner.x.roundToInt(), corner.y.roundToInt()),
            dstSize = IntSize((map.width * camera.scale).roundToInt(), (map.height * camera.scale).roundToInt()),
            filterQuality = FilterQuality.Medium,
        )
        val (picked, others) = marks.partition { it.pick == pick }
        val fade = if (picked.isEmpty()) 1f else 0.45f
        val labels = camera.scale > camera.cover * 0.75f
        others.forEach { mark(it, sprites, camera, fade) }
        picked.forEach { ring(it, camera) }
        picked.forEach { mark(it, sprites, camera, 1f) }
        // Tên vẽ sau cùng để không bị nhân vật bên cạnh che.
        val placed = mutableListOf<Rect>()
        (picked.ifEmpty { if (labels) others else emptyList() }).forEach { label(text, it, sprites, camera, placed) }
    }
}

private fun marks(map: GameMap, mobs: List<Mob>, pick: Pick?): List<Mark> = buildList {
    map.portals.forEach { add(Mark(Pick.OfPortal(it), it.at, null, it.name)) }
    map.npcs.forEach { npc ->
        add(Mark(Pick.OfNpc(npc), npc.at, if (npc.sheet == 0) null else Icons.path("npc:${npc.sheet}"), npc.name))
    }
    mobs.forEach { mob ->
        val mark = Pick.OfMob(mob)
        if (mob.kind == MobKind.Normal || mark == pick) {
            mob.spots[map.id].orEmpty().forEach { add(Mark(mark, it, Icons.mobOnMap(mob.sprite), null)) }
        }
    }
}

@Composable
private fun rememberSprites(map: GameMap, mobs: List<Mob>): Map<String, ImageBitmap> {
    val images = LocalImages.current
    return produceState(emptyMap<String, ImageBitmap>(), map) {
        val paths = map.npcs.filter { it.sheet != 0 }.map { Icons.path("npc:${it.sheet}") } +
            mobs.map { Icons.mobOnMap(it.sprite) }
        value = paths.distinct().associateWith { images.load(it) }
    }.value
}

private fun frame(mark: Mark, sprites: Map<String, ImageBitmap>, camera: MapCamera): Rect {
    val size = mark.size(mark.image?.let(sprites::get)) * camera.scale
    val foot = camera.toScreen(mark.spot)
    return Rect(Offset(foot.x - size.width / 2, foot.y - size.height), size)
}

private fun DrawScope.mark(
    mark: Mark,
    sprites: Map<String, ImageBitmap>,
    camera: MapCamera,
    alpha: Float,
) {
    val box = frame(mark, sprites, camera)
    if (!box.overlaps(Rect(Offset.Zero, size))) return
    val image = mark.image?.let { sprites[it] ?: return }
    if (image != null) {
        drawImage(
            image,
            dstOffset = IntOffset(box.left.roundToInt(), box.top.roundToInt()),
            dstSize = IntSize(box.width.roundToInt(), box.height.roundToInt()),
            alpha = alpha,
            filterQuality = FilterQuality.Medium,
        )
    } else if (mark.pick is Pick.OfPortal) {
        drawCircle(Gold, 7.dp.toPx(), box.center, alpha)
        drawCircle(Night, 7.dp.toPx(), box.center, alpha, Stroke(2.dp.toPx()))
    }
}

/** Tên nằm trên đầu, kéo vào trong bản đồ khi ở sát mép, và nhích lên khi đụng tên đã vẽ trong [placed]. */
private fun DrawScope.label(
    text: TextMeasurer,
    mark: Mark,
    sprites: Map<String, ImageBitmap>,
    camera: MapCamera,
    placed: MutableList<Rect>,
) {
    val name = mark.label ?: return
    val box = frame(mark, sprites, camera)
    if (!box.overlaps(Rect(Offset.Zero, size))) return
    val portal = mark.pick is Pick.OfPortal
    val drawn = text.measure(if (portal) "→ $name" else name, LabelStyle)
    val pad = 4.dp.toPx()
    val width = drawn.size.width + 2 * pad
    val (left, right) = camera.sides()
    val x = (box.center.x - width / 2).coerceIn(left, (right - width).coerceAtLeast(left))
    val y = (if (portal) box.center.y - 10.dp.toPx() else box.top) - drawn.size.height - 2.dp.toPx()
    var plate = Rect(Offset(x, y), Size(width, drawn.size.height.toFloat()))
    while (true) {
        val blocking = placed.firstOrNull { it.overlaps(plate) } ?: break
        plate = plate.translate(0f, blocking.top - plate.bottom - 1.dp.toPx())
    }
    placed += plate
    drawRoundRect(
        if (portal) Color(0xE6805300) else Color(0xCC1B2459),
        plate.topLeft,
        plate.size,
        CornerRadius(5.dp.toPx()),
    )
    drawText(drawn, topLeft = plate.topLeft + Offset(pad, 0f))
}

private fun DrawScope.ring(mark: Mark, camera: MapCamera) {
    val foot = camera.toScreen(mark.spot)
    val oval = Size(34.dp.toPx(), 14.dp.toPx())
    val corner = Offset(foot.x - oval.width / 2, foot.y - oval.height * 0.7f)
    drawOval(Gold.copy(alpha = 0.45f), corner, oval)
    drawOval(Gold, corner, oval, style = Stroke(2.dp.toPx()))
}

/** Thứ gần chỗ chạm nhất, trong tầm một ngón tay. */
private fun hit(marks: List<Mark>, sprites: Map<String, ImageBitmap>, camera: MapCamera, at: Offset): Pick? {
    val reach = camera.viewport.minDimension * 0.05f
    return marks.map { it to frame(it, sprites, camera) }
        .filter { (_, box) -> box.inflate(reach).contains(at) }
        .minByOrNull { (_, box) -> (box.center - at).getDistanceSquared() }
        ?.first?.pick
}
