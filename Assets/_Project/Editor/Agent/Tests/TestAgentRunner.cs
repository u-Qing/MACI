using System.Collections.Generic;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace CyberInvasion.AgentTools
{
    /// <summary>背景執行全部 EditMode 測試，把結果寫到 Console。</summary>
    public static class TestAgentRunner
    {
        private static TestRunnerApi _api;

        public static void Run()
        {
            if (_api == null)
            {
                _api = ScriptableObject.CreateInstance<TestRunnerApi>();
                _api.RegisterCallbacks(new Callbacks());
            }

            _api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode }));
        }

        private sealed class Callbacks : ICallbacks
        {
            private readonly List<string> _failed = new List<string>();

            public void RunStarted(ITestAdaptor testsToRun)
            {
                _failed.Clear();
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
                if (!result.HasChildren && result.TestStatus == TestStatus.Failed)
                {
                    _failed.Add(result.FullName + "：" + result.Message);
                }
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                Debug.Log("[Tests] 完成：通過 " + result.PassCount + "，失敗 " + result.FailCount + "，略過 " + result.SkipCount +
                          (_failed.Count > 0 ? "\n" + string.Join("\n", _failed) : string.Empty));
            }
        }
    }
}
