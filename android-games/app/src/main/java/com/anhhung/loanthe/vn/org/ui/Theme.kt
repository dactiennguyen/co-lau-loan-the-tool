package com.anhhung.loanthe.vn.org.ui

import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Typography
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.sp
import com.anhhung.loanthe.vn.org.R
import com.anhhung.loanthe.vn.org.data.Element

/** Thanh trên luôn xanh đêm viền vàng, ở cả nền sáng lẫn nền tối. */
val Night = Color(0xFF1B2459)
val Gold = Color(0xFFF2B93B)
val BossRed = Color(0xFFC8372D)

private val Light = lightColorScheme(
    primary = Color(0xFF2B3A8C),
    onPrimary = Color.White,
    secondaryContainer = Color(0xFFFFE5A8),
    onSecondaryContainer = Color(0xFF4A3300),
    background = Color(0xFFEFF2F9),
    onBackground = Color(0xFF1A1F33),
    surface = Color.White,
    onSurface = Color(0xFF1A1F33),
    surfaceVariant = Color(0xFFE3E8F4),
    onSurfaceVariant = Color(0xFF515A75),
    outlineVariant = Color(0xFFD3DAEA),
)

private val Dark = darkColorScheme(
    primary = Color(0xFFB4C1FF),
    onPrimary = Color(0xFF15205C),
    secondaryContainer = Color(0xFF57420F),
    onSecondaryContainer = Color(0xFFFFE5A8),
    background = Color(0xFF0F1524),
    onBackground = Color(0xFFE6E9F4),
    surface = Color(0xFF1A2236),
    onSurface = Color(0xFFE6E9F4),
    surfaceVariant = Color(0xFF27314A),
    onSurfaceVariant = Color(0xFFAEB7CF),
    outlineVariant = Color(0xFF323D59),
)

/** Phông tiêu đề của game, đủ chữ Việt. */
private val GameFont = FontFamily(Font(R.font.barmene_bold, FontWeight.Bold))

private fun title(size: Int) =
    TextStyle(fontFamily = GameFont, fontWeight = FontWeight.Bold, fontSize = size.sp, lineHeight = (size * 1.3).sp)

private val Type = Typography(
    headlineSmall = title(24),
    titleLarge = title(21),
    titleMedium = title(17),
    titleSmall = title(15),
    bodyLarge = TextStyle(fontSize = 16.sp, lineHeight = 24.sp),
    bodyMedium = TextStyle(fontSize = 15.sp, lineHeight = 22.sp),
    bodySmall = TextStyle(fontSize = 13.sp, lineHeight = 18.sp),
)

@Composable
fun AppTheme(content: @Composable () -> Unit) =
    MaterialTheme(if (isSystemInDarkTheme()) Dark else Light, typography = Type, content = content)

fun Element.color(): Color = when (this) {
    Element.Hoa -> Color(0xFFD5413A)
    Element.Loi -> Color(0xFFB87A00)
    Element.Thuy -> Color(0xFF2F74C0)
}
