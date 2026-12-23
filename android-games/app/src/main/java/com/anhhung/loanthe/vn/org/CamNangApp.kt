package com.anhhung.loanthe.vn.org

import android.app.ActivityManager
import android.app.Application
import com.anhhung.loanthe.vn.org.data.Content
import com.anhhung.loanthe.vn.org.data.ContentReader
import com.anhhung.loanthe.vn.org.ui.AssetImages

/** Giữ nội dung và ảnh khi màn hình bị dựng lại. */
class CamNangApp : Application() {
    /** Lần đọc đầu phải ở luồng nền. */
    val content: Content by lazy {
        ContentReader { name -> assets.open("data/$name.json").bufferedReader().use { it.readText() } }.read()
    }

    val images by lazy {
        val heapBytes = (getSystemService(ACTIVITY_SERVICE) as ActivityManager).memoryClass * 1024 * 1024
        AssetImages(assets, limitBytes = heapBytes / 3)
    }
}
