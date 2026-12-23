package com.anhhung.loanthe.vn.org

import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import com.anhhung.loanthe.vn.org.data.Spot
import com.anhhung.loanthe.vn.org.ui.MapCamera
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class MapCameraTest {
    private val camera = MapCamera(Size(5000f, 1000f)).apply { resize(Size(1000f, 500f)) }

    @Test
    fun startsCoveringTheViewport() {
        assertEquals(0.5f, camera.scale, 1e-4f)
        assertEquals(Offset.Zero, camera.origin)
    }

    @Test
    fun dragStopsAtTheEdges() {
        camera.move(Offset.Zero, Offset(300f, 300f), 1f)
        assertEquals(Offset.Zero, camera.origin)
        camera.move(Offset.Zero, Offset(-99999f, 0f), 1f)
        assertEquals(3000f, camera.origin.x, 1e-2f)
    }

    @Test
    fun zoomKeepsThePointUnderTheFingers() {
        camera.move(Offset.Zero, Offset(-500f, 0f), 1f)
        val at = Offset(400f, 200f)
        val held = camera.origin + at / camera.scale
        camera.move(at, Offset.Zero, 2f)
        val now = camera.origin + at / camera.scale
        assertEquals(held.x, now.x, 0.1f)
        assertEquals(held.y, now.y, 0.1f)
    }

    @Test
    fun zoomedOutMapSitsInTheMiddle() {
        camera.move(Offset.Zero, Offset.Zero, 0.01f)
        assertEquals(0.2f, camera.scale, 1e-4f)
        assertEquals(150f, camera.toScreen(Spot(0, 0)).y, 0.1f)
    }

    @Test
    fun revealMovesOnlyWhenNothingIsVisible() {
        camera.reveal(listOf(Spot(100, 100), Spot(4000, 500)))
        assertEquals(Offset.Zero, camera.origin)
        assertFalse(camera.isVisible(Spot(4000, 500)))
        camera.reveal(listOf(Spot(4000, 500)))
        assertTrue(camera.isVisible(Spot(4000, 500)))
    }

    @Test
    fun rotationKeepsTheCentre() {
        camera.reveal(listOf(Spot(2500, 500)))
        camera.resize(Size(500f, 1000f))
        assertEquals(250f, camera.toScreen(Spot(2500, 500)).x, 1f)
    }
}
