package co.awlamy.shell

import android.content.res.Configuration
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.unit.dp
import androidx.compose.ui.viewinterop.AndroidView
import com.unity3d.player.UnityPlayer

/**
 * AwlamyShellActivity — Activity واحدة: UnityPlayer في الـBox، وCompose فوقه.
 *
 * ليه كده: الطبقة العليا للواجهة هي Compose، ومفيش طبقة تالتة فوقها.
 * Unity تحت بيشتغل كـView جوه نفس الـActivity (Unity as a Library) — مفيش Activity تانية
 * ومفيش رسم مزدوج، والقوائم واللوبي والإعدادات كلها Compose.
 */
class AwlamyShellActivity : ComponentActivity() {

    private lateinit var unityPlayer: UnityPlayer

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)

        UnityPlayer.currentActivity = this
        unityPlayer = UnityPlayer(this)

        setContent {
            AwlamyTheme {
                Box(Modifier.fillMaxSize()) {
                    AndroidView(
                        factory = { unityPlayer.view },
                        modifier = Modifier.fillMaxSize()
                    )
                    ShellUi()
                }
            }
        }
    }

    override fun onResume() {
        super.onResume()
        unityPlayer.resume()
    }

    override fun onPause() {
        unityPlayer.pause()
        super.onPause()
    }

    override fun onDestroy() {
        unityPlayer.destroy()
        super.onDestroy()
    }

    override fun onConfigurationChanged(newConfig: Configuration) {
        super.onConfigurationChanged(newConfig)
        unityPlayer.configurationChanged(newConfig)
    }

    override fun onWindowFocusChanged(hasFocus: Boolean) {
        super.onWindowFocusChanged(hasFocus)
        unityPlayer.windowFocusChanged(hasFocus)
    }
}

@Composable
private fun ShellUi() {
    var showMenu by remember { mutableStateOf(false) }

    Box(Modifier.fillMaxSize()) {
        // زر القائمة — الطبقة العليا الوحيدة للواجهة
        Button(
            onClick = { showMenu = !showMenu },
            modifier = Modifier
                .align(Alignment.TopEnd)
                .padding(16.dp)
        ) {
            Text(if (showMenu) "إغلاق" else "القائمة")
        }

        if (showMenu) {
            Column(
                Modifier
                    .align(Alignment.Center)
                    .background(Color(0xCC000000))
                    .padding(24.dp),
                horizontalAlignment = Alignment.CenterHorizontally
            ) {
                Text("أولامي زون", style = MaterialTheme.typography.headlineMedium, color = Color.White)
                Spacer(Modifier.height(16.dp))
                Text("الواجهة بـ Jetpack Compose — المحرك تحت.", color = Color.White)
            }
        }
    }
}

@Composable
private fun AwlamyTheme(content: @Composable () -> Unit) {
    MaterialTheme(colorScheme = darkColorScheme()) { content() }
}
