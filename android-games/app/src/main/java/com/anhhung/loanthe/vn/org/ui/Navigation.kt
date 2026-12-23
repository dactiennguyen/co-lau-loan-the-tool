package com.anhhung.loanthe.vn.org.ui

import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.material3.NavigationBar
import androidx.compose.material3.NavigationBarItem
import androidx.compose.material3.NavigationBarItemDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.remember
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.navigation.NavBackStackEntry
import androidx.navigation.NavGraph.Companion.findStartDestination
import androidx.navigation.NavHostController
import androidx.navigation.NavType
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.rememberNavController
import androidx.navigation.navArgument
import com.anhhung.loanthe.vn.org.data.Content
import com.anhhung.loanthe.vn.org.data.Icons
import com.anhhung.loanthe.vn.org.data.Search

private enum class Tab(val route: String, val title: String, val icon: String) {
    Guide("guide", "Hướng dẫn", "art:i-tutorial"),
    Tips("tips", "Mẹo", "art:i-event"),
    Maps("maps", "Bản đồ", "art:i-map"),
    Lookup("lookup", "Tra cứu", "art:i-market"),
}

/** Các lối đi giữa những màn. */
class Navigator(private val nav: NavHostController) {
    /** Bấm hai lần liền thì dừng ở màn đầu, không bỏ luôn màn đó. */
    fun back() {
        if (nav.previousBackStackEntry != null) nav.popBackStack()
    }

    fun search() = nav.navigate("search")
    fun topic(group: Int, index: Int) = nav.navigate("topic/$group/$index")
    fun map(id: Int, mob: Int = NO_MOB) = nav.navigate("map/$id?mob=$mob")
    fun mob(id: Int) = nav.navigate("mob/$id")

    fun tab(route: String) = nav.navigate(route) {
        popUpTo(nav.graph.findStartDestination().id) { saveState = true }
        launchSingleTop = true
        restoreState = true
    }

    companion object {
        const val NO_MOB = -1
    }
}

@Composable
fun AppNavigation(content: Content) {
    val nav = rememberNavController()
    val go = remember(nav) { Navigator(nav) }
    val search = remember(content) { Search(content) }

    NavHost(nav, startDestination = Tab.Guide.route) {
        composable(Tab.Guide.route) { GuideScreen(content, go) { Tabs(Tab.Guide, go) } }
        composable(Tab.Tips.route) { TipsScreen(content.tips, go) { Tabs(Tab.Tips, go) } }
        composable(Tab.Maps.route) { MapsScreen(content, go) { Tabs(Tab.Maps, go) } }
        composable(Tab.Lookup.route) { LookupScreen(content, go) { Tabs(Tab.Lookup, go) } }
        composable("search") { SearchScreen(search, go) }
        composable("topic/{group}/{index}", listOf(number("group"), number("index"))) {
            TopicScreen(content.guide[it.number("group")].topics[it.number("index")], go)
        }
        composable(
            "map/{id}?mob={mob}",
            listOf(number("id"), navArgument("mob") { type = NavType.IntType; defaultValue = Navigator.NO_MOB }),
        ) { entry ->
            content.map(entry.number("id"))?.let { MapScreen(content, it, content.mob(entry.number("mob")), go) }
        }
        composable("mob/{id}", listOf(number("id"))) { entry ->
            content.mob(entry.number("id"))?.let { MobScreen(content, it, go) }
        }
    }
}

private fun number(name: String) = navArgument(name) { type = NavType.IntType }

private fun NavBackStackEntry.number(name: String): Int = requireNotNull(arguments).getInt(name)

@Composable
private fun Tabs(current: Tab, go: Navigator) {
    NavigationBar(containerColor = MaterialTheme.colorScheme.surface) {
        Tab.entries.forEach { tab ->
            NavigationBarItem(
                selected = tab == current,
                onClick = { if (tab != current) go.tab(tab.route) },
                icon = { AssetImage(Icons.path(tab.icon), Modifier.padding(2.dp).size(28.dp)) },
                label = { Text(tab.title) },
                colors = NavigationBarItemDefaults.colors(indicatorColor = MaterialTheme.colorScheme.secondaryContainer),
            )
        }
    }
}
