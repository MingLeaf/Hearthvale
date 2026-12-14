using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Hearthvale.Editor.Automation
{
    internal static class AiEnvironmentBootstrap
    {
        private const string AutoStartPreference = "MCPForUnity.AutoStartOnLoad";
        private const string HttpTransportPreference = "MCPForUnity.UseHttpTransport";

        [InitializeOnLoadMethod]
        private static void OnEditorLoaded()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            EditorApplication.delayCall += ConfigureAndConnect;
        }

        [MenuItem("Tools/Hearthvale/Automation/Connect Unity MCP")]
        private static void ConfigureAndConnect()
        {
            EditorPrefs.SetBool(AutoStartPreference, true);
            EditorPrefs.SetBool(HttpTransportPreference, true);
            StartBridgeAsync();
        }

        private static async void StartBridgeAsync()
        {
            Type bridgeType = AppDomain.CurrentDomain
                .GetAssemblies()
                .SelectMany(assembly => assembly.GetTypes())
                .FirstOrDefault(type => type.FullName == "MCPForUnity.Editor.Services.BridgeControlService");

            if (bridgeType == null)
            {
                Debug.LogWarning("MCP for Unity is not loaded; Unity Editor automation is unavailable.");
                return;
            }

            try
            {
                object bridge = Activator.CreateInstance(bridgeType);
                MethodInfo startMethod = bridgeType.GetMethod("StartAsync", BindingFlags.Instance | BindingFlags.Public);
                if (startMethod == null || startMethod.Invoke(bridge, null) is not Task<bool> startTask)
                {
                    Debug.LogWarning("MCP for Unity bridge API changed; unable to start the HTTP bridge.");
                    return;
                }

                bool connected = await startTask;
                if (connected)
                {
                    Debug.Log("Hearthvale AI environment: Unity MCP HTTP bridge connected.");
                }
                else
                {
                    Debug.LogWarning("Hearthvale AI environment: Unity MCP HTTP bridge failed to connect.");
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Hearthvale AI environment: unable to start Unity MCP bridge: " + exception.Message);
            }
        }
    }
}
