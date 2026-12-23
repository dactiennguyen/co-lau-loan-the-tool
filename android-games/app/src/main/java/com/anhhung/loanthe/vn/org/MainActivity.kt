package com.anhhung.loanthe.vn.org

import android.graphics.Color
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.getValue
import androidx.compose.runtime.produceState
import com.anhhung.loanthe.vn.org.data.Content
import com.anhhung.loanthe.vn.org.ui.AppNavigation
import com.anhhung.loanthe.vn.org.ui.AppTheme
import com.anhhung.loanthe.vn.org.ui.LocalImages
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        // Thanh trên của app luôn tối nên chữ của thanh trạng thái luôn trắng.
        enableEdgeToEdge(statusBarStyle = SystemBarStyle.dark(Color.TRANSPARENT))
        super.onCreate(savedInstanceState)
        val app = application as CamNangApp
        setContent {
            AppTheme {
                CompositionLocalProvider(LocalImages provides app.images) {
                    val content by produceState<Content?>(null) {
                        value = withContext(Dispatchers.IO) { app.content }
                    }
                    content?.let { AppNavigation(it) }
                }
            }
        }
    }
}
