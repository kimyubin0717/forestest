#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

// Virtual keyboards must also reach the player in headless editor checks.
[SetUpFixture]
public sealed class ForestQaInputEnvironment
{
    private InputSettings original,settings;
    [OneTimeSetUp] public void Setup()
    {
        original=InputSystem.settings;settings=Object.Instantiate(original);
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=settings;
    }
    [OneTimeTearDown] public void Cleanup(){InputSystem.settings=original;Object.Destroy(settings);}
}
#endif
