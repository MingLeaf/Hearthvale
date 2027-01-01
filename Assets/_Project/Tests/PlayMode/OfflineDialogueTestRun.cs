using System;
using Hearthvale.LLM;
using NUnit.Framework.Interfaces;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(Hearthvale.Tests.PlayMode.OfflineDialogueTestRun))]

namespace Hearthvale.Tests.PlayMode
{
    // Install before the first fixture loads Village, including unrelated scene tests.
    public sealed class OfflineDialogueTestRun : ITestRunCallback
    {
        private Func<DialogueProviderSettings> _previous;

        public void RunStarted(ITest testsToRun)
        {
            _previous = DialogueProviderSettings.TestFactory;
            DialogueProviderSettings.TestFactory = Offline;
        }

        internal static DialogueProviderSettings Offline() =>
            new DialogueProviderSettings(_ => null, () => throw new InvalidOperationException("Unexpected HTTP."));

        public void RunFinished(ITestResult testResults) => DialogueProviderSettings.TestFactory = _previous;
        public void TestStarted(ITest test) { }
        public void TestFinished(ITestResult result) { }
    }
}
