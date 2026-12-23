plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
    id("org.jetbrains.kotlin.plugin.compose")
}

// CI đặt số này bằng số lần chạy: bản sau luôn cài đè được bản trước.
val buildNumber = providers.gradleProperty("buildNumber").map(String::toInt).getOrElse(1)
// Khoá ký của bản phát hành. Không có thì ký bằng khoá debug: cài thử được, không dùng để phát cho người chơi.
val keystore = providers.environmentVariable("CAMNANG_KEYSTORE").orNull

android {
    namespace = "com.anhhung.loanthe.vn.org"
    compileSdk = 36

    defaultConfig {
        applicationId = "com.anhhung.loanthe.vn.org"
        minSdk = 24
        targetSdk = 36
        versionCode = buildNumber
        versionName = "1.0.$buildNumber"
    }
    signingConfigs {
        if (keystore != null) {
            create("release") {
                storeFile = file(keystore)
                storePassword = System.getenv("CAMNANG_KEYSTORE_PASSWORD")
                keyAlias = System.getenv("CAMNANG_KEY_ALIAS")
                keyPassword = System.getenv("CAMNANG_KEY_PASSWORD")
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
