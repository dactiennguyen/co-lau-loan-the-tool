package com.anhhung.loanthe.vn.org.ui

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import com.anhhung.loanthe.vn.org.data.Spot
import kotlin.math.max
import kotlin.math.min

/**
 * Khung nhìn trên bản đồ. [origin] là toạ độ game ở góc trên trái khung, [scale] là số điểm màn hình cho một
 * đơn vị toạ độ game.
 */
class MapCamera(private val map: Size) {
    var viewport by mutableStateOf(Size.Zero)
        private set
    var scale by mutableStateOf(0f)
        private set
    var origin by mutableStateOf(Offset.Zero)
        private set

    /** Cỡ nhỏ nhất mà bản đồ vẫn phủ kín khung. */
    val cover get() = max(viewport.width / map.width, viewport.height / map.height)
    private val whole get() = min(viewport.width / map.width, viewport.height / map.height)

    /** Đổi cỡ khung (xoay máy) thì giữ nguyên điểm đang ở giữa. */
    fun resize(size: Size) {
        if (size == viewport || size.minDimension <= 0f) return
        val first = scale == 0f
        val centre = centre()
        val zoom = if (first) 1f else scale / cover
        viewport = size
        scale = cover * zoom
        origin = if (first) clamp(Offset.Zero) else around(centre)
    }

    fun toScreen(spot: Spot) = Offset((spot.x - origin.x) * scale, (spot.y - origin.y) * scale)

    /** Kéo [pan] và chụm [zoom] quanh điểm [at] trên màn hình. */
    fun move(at: Offset, pan: Offset, zoom: Float) {
        if (scale == 0f) return
        val held = origin + at / scale
        scale = (scale * zoom).coerceIn(whole, cover * MAX_ZOOM)
        origin = clamp(held - (at + pan) / scale)
    }

    /** Chạm hai lần: phóng to gấp đôi, đang to thì về cỡ phủ kín. */
    fun toggleZoom(at: Offset) = move(at, Offset.Zero, (if (scale > cover * 1.2f) cover else cover * 2) / scale)

    /** Mép trái và mép phải của phần bản đồ nằm trong khung, theo điểm màn hình. */
    fun sides(): Pair<Float, Float> {
        val left = -origin.x * scale
        return max(left, 0f) to min(left + map.width * scale, viewport.width)
    }

    fun isVisible(spot: Spot) = toScreen(spot).let { it.x in 0f..viewport.width && it.y in 0f..viewport.height }

    /** Đưa điểm gần giữa khung nhất vào giữa, khi chưa thấy điểm nào. */
    fun reveal(spots: List<Spot>) {
        if (scale == 0f || spots.isEmpty() || spots.any(::isVisible)) return
        val centre = centre()
        val nearest = spots.minBy { (Offset(it.x.toFloat(), it.y.toFloat()) - centre).getDistanceSquared() }
        origin = around(Offset(nearest.x.toFloat(), nearest.y.toFloat()))
    }

    private fun centre() =
        if (scale == 0f) Offset.Zero else origin + Offset(viewport.width, viewport.height) / (2 * scale)

    private fun around(centre: Offset) = clamp(centre - Offset(viewport.width, viewport.height) / (2 * scale))

    private fun clamp(at: Offset) =
        Offset(clamp(at.x, map.width, viewport.width / scale), clamp(at.y, map.height, viewport.height / scale))

    /** Bản đồ hẹp hơn khung thì nằm giữa khung. */
    private fun clamp(at: Float, length: Float, seen: Float) =
        if (seen >= length) (length - seen) / 2 else at.coerceIn(0f, length - seen)

    private companion object {
        const val MAX_ZOOM = 4f
    }
}
