using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace CyberInvasion.Tests
{
    public class StateMachineTests
    {
        private sealed class RecordingState : IState
        {
            private readonly string _name;
            private readonly List<string> _log;

            public RecordingState(string name, List<string> log)
            {
                _name = name;
                _log = log;
            }

            public Action OnEnter;
            public float TotalTime;

            public void Enter()
            {
                _log.Add(_name + ".Enter");
                if (OnEnter != null)
                {
                    OnEnter();
                }
            }

            public void Tick(float deltaTime)
            {
                TotalTime += deltaTime;
            }

            public void Exit()
            {
                _log.Add(_name + ".Exit");
            }
        }

        [Test]
        public void ChangeState_ExitsOldBeforeEnteringNew()
        {
            var log = new List<string>();
            var machine = new StateMachine();
            var a = new RecordingState("A", log);
            var b = new RecordingState("B", log);

            machine.ChangeState(a);
            machine.ChangeState(b);

            CollectionAssert.AreEqual(new[] { "A.Enter", "A.Exit", "B.Enter" }, log);
            Assert.AreSame(b, machine.Current);
            Assert.AreSame(a, machine.Previous);
        }

        [Test]
        public void Tick_OnlyTicksCurrentState()
        {
            var log = new List<string>();
            var machine = new StateMachine();
            var a = new RecordingState("A", log);
            var b = new RecordingState("B", log);

            machine.ChangeState(a);
            machine.Tick(0.5f);
            machine.ChangeState(b);
            machine.Tick(0.25f);

            Assert.AreEqual(0.5f, a.TotalTime, 1e-5f);
            Assert.AreEqual(0.25f, b.TotalTime, 1e-5f);
        }

        [Test]
        public void ChangeStateInsideEnter_IsQueuedNotNested()
        {
            var log = new List<string>();
            var machine = new StateMachine();
            var a = new RecordingState("A", log);
            var b = new RecordingState("B", log);
            a.OnEnter = () => machine.ChangeState(b);

            machine.ChangeState(a);

            CollectionAssert.AreEqual(new[] { "A.Enter", "A.Exit", "B.Enter" }, log);
            Assert.AreSame(b, machine.Current);
        }

        [Test]
        public void ChangeState_Null_Throws()
        {
            var machine = new StateMachine();
            Assert.Throws<ArgumentNullException>(() => machine.ChangeState(null));
        }
    }
}
