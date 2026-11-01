using System;
using MCPForUnity.Editor.Services;
using UnityEditor;
using UnityEngine;

// Project-specific connection bootstrap. All commands still run through MCP for Unity.
[InitializeOnLoad]
internal static class ForestMcpConnection
{
    private const string ConfiguredKey = "Forest.Mcp.Configured.v1";
    private static double nextAttempt;
    private static bool connecting;

    static ForestMcpConnection()
    {
        if (Application.isBatchMode) return;
        EditorApplication.update += ConnectWhenReady;
    }

    private static async void ConnectWhenReady()
    {
        if (connecting || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.timeSinceStartup < nextAttempt) return;
        nextAttempt = EditorApplication.timeSinceStartup + 10;
        connecting = true;
        try
        {
            if (!EditorPrefs.GetBool(ConfiguredKey, false))
            {
                var config = EditorConfigurationCache.Instance;
                config.SetUseHttpTransport(true);
                config.SetHttpBaseUrl("http://127.0.0.1:8080");
                config.SetUvxPathOverride("C:/work/unity-tools/uv/uvx.exe");
                config.SetGitUrlOverride("C:/work/unity-tools/unity-mcp-main/Server");
                EditorPrefs.SetString("MCPForUnity.HttpTransportScope", "local");
                EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
                EditorPrefs.SetBool(ConfiguredKey, true);
            }
            if (MCPServiceLocator.Bridge.IsRunning)
            {
                EditorApplication.update -= ConnectWhenReady;
                return;
            }
            if (!MCPServiceLocator.Server.IsLocalHttpServerReachable()) return;
            if (await MCPServiceLocator.Bridge.StartAsync())
            {
                Debug.Log("[Forest MCP] Connected to local Unity MCP server.");
                EditorApplication.update -= ConnectWhenReady;
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning("[Forest MCP] Connection pending: " + exception.Message);
        }
        finally { connecting = false; }
    }
}
