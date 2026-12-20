package com.jetbrains.rider.plugins.cleanarchtool.templates

import com.intellij.execution.configurations.GeneralCommandLine
import com.intellij.execution.util.ExecUtil
import com.intellij.ide.AppLifecycleListener
import com.intellij.ide.plugins.PluginManagerCore
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.diagnostic.Logger
import com.intellij.openapi.extensions.PluginId
import kotlin.io.path.exists

/** 
* Responsible for installing the CleanArchTool template, available in the "New solution" window of Rider.
*/
class TemplateInstaller : AppLifecycleListener {
    override fun appStarted() {
        ApplicationManager.getApplication().executeOnPooledThread {
            try {
                install()
            } catch (e: Exception) {
                LOG.warn("Could not install Clean Architecture solution template", e)
            }
        }
    }

    private fun install() {
        val plugin = PluginManagerCore.getPlugin(PluginId.getId(PLUGIN_ID))
        val templateFolder = plugin?.pluginPath?.resolve("templates")?.resolve("CleanArchSolution")

        if (templateFolder == null || !templateFolder.exists()) {
            LOG.warn("Clean Architecture solution template was not found in the plugin folder")
            return
        }

        val commandLine = GeneralCommandLine("dotnet", "new", "install", templateFolder.toString(), "--force")
        val output = ExecUtil.execAndGetOutput(commandLine, TIMEOUT_MS)

        if (output.exitCode != 0) {
            LOG.warn("dotnet new install failed (${output.exitCode}): ${output.stdout} ${output.stderr}")
        }
    }

    private companion object {
        val LOG = Logger.getInstance(TemplateInstaller::class.java)
        const val PLUGIN_ID = "com.jetbrains.rider.plugins.cleanarchtool"
        const val TIMEOUT_MS = 120_000
    }
}
