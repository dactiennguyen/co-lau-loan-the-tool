package com.anhhung.loanthe.vn.org.ui

import android.content.res.AssetManager
import android.graphics.BitmapFactory
import android.util.LruCache
import androidx.compose.foundation.Image
import androidx.compose.foundation.layout.Box
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.State
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.FilterQuality
import androidx.compose.ui.graphics.ImageBitmap
import androidx.compose.ui.graphics.asAndroidBitmap
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.layout.ContentScale
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext

/** Ảnh trong assets, giữ lại trong bộ nhớ tới khi đầy [limitBytes]. */
class AssetImages(private val assets: AssetManager, limitBytes: Int) {
    private val cache = object : LruCache<String, ImageBitmap>(limitBytes) {
        override fun sizeOf(key: String, value: ImageBitmap) = value.asAndroidBitmap().allocationByteCount
    }

    fun cached(path: String): ImageBitmap? = cache[path]

    suspend fun load(path: String): ImageBitmap = cached(path) ?: withContext(Dispatchers.IO) {
        val bitmap = assets.open(path).use(BitmapFactory::decodeStream) ?: error("Không đọc được ảnh $path")
        bitmap.asImageBitmap().also { cache.put(path, it) }
    }
}

val LocalImages = staticCompositionLocalOf<AssetImages> { error("Chưa có AssetImages") }

@Composable
fun rememberAsset(path: String): State<ImageBitmap?> {
    val images = LocalImages.current
    // Nhớ theo path: ô trong danh sách đổi sang món khác thì không hiện hình của món cũ trong lúc chờ.
    val image = remember(images, path) { mutableStateOf(images.cached(path)) }
    LaunchedEffect(image) { image.value = images.load(path) }
    return image
}

/** [label] để trống khi chữ bên cạnh đã nói tên hình. */
@Composable
fun AssetImage(
    path: String,
    modifier: Modifier = Modifier,
    label: String? = null,
    scale: ContentScale = ContentScale.Fit,
) {
    val image = rememberAsset(path).value
    if (image == null) {
        Box(modifier)
    } else {
        Image(image, label, modifier, contentScale = scale, filterQuality = FilterQuality.Medium)
    }
}
