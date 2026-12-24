import java.util.Properties

plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
    id("org.jetbrains.kotlin.plugin.compose")
}

// CI đặt số này bằng số lần chạy: bản sau luôn cài đè được bản trước.
val buildNumber = providers.gradleProperty("buildNumber").map(String::toInt).getOrElse(1)
// Khoá ký của bản phát hành: mặc định keys/camnang-release.jks trong repo, mật khẩu ở keys/camnang-release.txt (chủ game
// chọn để key trong repo, 24/12/2026). Biến CAMNANG_KEYSTORE (+ CAMNANG_KEYSTORE_PASSWORD, CAMNANG_KEY_ALIAS,
// CAMNANG_KEY_PASSWORD) ghi đè khi muốn ký bằng khoá khác.
val keyInfo = rootProject.file("keys/camnang-release.txt").takeIf { it.isFile }?.let { f ->
    Properties().apply { f.inputStream().use { load(it) } }
}
val keystore: String? = providers.environmentVariable("CAMNANG_KEYSTORE").orNull
    ?: keyInfo?.let { rootProject.file("keys/" + it.getProperty("storeFile")).path }
fun keyValue(env: String, prop: String): String? =
    if (System.getenv("CAMNANG_KEYSTORE") != null) System.getenv(env) else keyInfo?.getProperty(prop)

android {
    namespace = "com.thapnhi.suquan.vn.org"
    compileSdk = 36

    defaultConfig {
        applicationId = "com.thapnhi.suquan.vn.org"
        minSdk = 24
        targetSdk = 36
        versionCode = buildNumber
        versionName = "1.0.$buildNumber"
    }
    signingConfigs {
        if (keystore != null) {
            create("release") {
                storeFile = file(keystore)
                storePassword = keyValue("CAMNANG_KEYSTORE_PASSWORD", "storePassword")
                keyAlias = keyValue("CAMNANG_KEY_ALIAS", "keyAlias")
                keyPassword = keyValue("CAMNANG_KEY_PASSWORD", "keyPassword")
            }
        }
    }
    buildTypes {
        release {
            signingConfig = signingConfigs.getByName(if (keystore != null) "release" else "debug")
            isMinifyEnabled = true
            isShrinkResources = true
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"))
        }
    }
    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    buildFeatures { compose = true }
    androidResources { noCompress += "webp" }
}

kotlin { jvmToolchain(17) }

// Dữ liệu và hình không nằm trong git: thiếu thì nhắc chạy script, thay vì ra một app trống.
val contentReady = tasks.register("checkContent") {
    val file = layout.projectDirectory.file("src/main/assets/data/maps.json").asFile
    doLast { check(file.exists()) { "Chưa có dữ liệu. Chạy: python3.13 android-games/tools/export_content.py" } }
}
tasks.named("preBuild") { dependsOn(contentReady) }

dependencies {
    val bom = platform("androidx.compose:compose-bom:2025.08.00")
    implementation(bom)
    implementation("androidx.compose.material3:material3")
    implementation("androidx.compose.ui:ui")
    implementation("androidx.activity:activity-compose:1.10.1")
    implementation("androidx.navigation:navigation-compose:2.9.3")
    testImplementation("junit:junit:4.13.2")
    testImplementation("org.json:json:20250517")
}
