using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanEventHubTests
    {
        private struct TestEvent : IPhanEvent
        {
            public int Value;
        }

        private struct OtherEvent : IPhanEvent { }

        private class ClassEvent : IPhanEvent
        {
            public string Text;
        }

        private List<int> _values;
        private List<string> _logs;

        [SetUp]
        public void SetUp()
        {
            PhanEventHub.Clear();
            _values = new();
            _logs = new();
        }

        [TearDown]
        public void TearDown()
        {
            PhanLogHub.LogEvent -= OnLog;
            PhanLogHub.ShutDown();
            PhanEventHub.Clear();
        }

        private void OnLog(PhanLogLevel level, string line) => _logs.Add(line);

        private void Record(TestEvent phan_event) => _values.Add(phan_event.Value);

        private void RecordTimesTen(TestEvent phan_event) => _values.Add(phan_event.Value * 10);

        [Test]
        public void Broadcast_ReachesSubscriber()
        {
            PhanEventHub.Subscribe<TestEvent>(Record);

            PhanEventHub.Broadcast(new TestEvent { Value = 3 });

            Assert.That(_values, Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void Broadcast_ReachesEverySubscriber()
        {
            PhanEventHub.Subscribe<TestEvent>(Record);
            PhanEventHub.Subscribe<TestEvent>(RecordTimesTen);

            PhanEventHub.Broadcast(new TestEvent { Value = 2 });

            Assert.That(_values, Is.EquivalentTo(new[] { 2, 20 }));
        }

        [Test]
        public void Broadcast_WithoutSubscribers_DoesNothing()
        {
            Assert.DoesNotThrow(() => PhanEventHub.Broadcast(new TestEvent { Value = 1 }));
        }

        [Test]
        public void Broadcast_ClassEvent_IsDelivered()
        {
            string text = null;

            PhanEventHub.Subscribe<ClassEvent>(phan_event => text = phan_event.Text);
            PhanEventHub.Broadcast(new ClassEvent { Text = "hello" });

            Assert.That(text, Is.EqualTo("hello"));
        }

        [Test]
        public void Subscribe_Twice_IsCalledOnce()
        {
            PhanEventHub.Subscribe<TestEvent>(Record);
            PhanEventHub.Subscribe<TestEvent>(Record);

            PhanEventHub.Broadcast(new TestEvent { Value = 5 });

            Assert.That(_values, Is.EqualTo(new[] { 5 }));
        }

        [Test]
        public void Unsubscribe_StopsCalls()
        {
            PhanEventHub.Subscribe<TestEvent>(Record);
            PhanEventHub.Unsubscribe<TestEvent>(Record);

            PhanEventHub.Broadcast(new TestEvent { Value = 5 });

            Assert.That(_values, Is.Empty);
        }

        [Test]
        public void Unsubscribe_NotSubscribed_DoesNothing()
        {
            Assert.DoesNotThrow(() => PhanEventHub.Unsubscribe<TestEvent>(Record));
        }

        [Test]
        public void EventTypes_AreSeparate()
        {
            bool other_called = false;

            PhanEventHub.Subscribe<TestEvent>(Record);
            PhanEventHub.Subscribe<OtherEvent>(_ => other_called = true);

            PhanEventHub.Broadcast(new TestEvent { Value = 1 });

            Assert.That(_values, Is.EqualTo(new[] { 1 }));
            Assert.That(other_called, Is.False);
        }

        [Test]
        public void ClearOfType_RemovesOnlyThatType()
        {
            bool other_called = false;

            PhanEventHub.Subscribe<TestEvent>(Record);
            PhanEventHub.Subscribe<OtherEvent>(_ => other_called = true);

            PhanEventHub.Clear<TestEvent>();
            PhanEventHub.Broadcast(new TestEvent { Value = 1 });
            PhanEventHub.Broadcast(new OtherEvent());

            Assert.That(_values, Is.Empty);
            Assert.That(other_called, Is.True);
        }

        [Test]
        public void Clear_RemovesEveryType()
        {
            bool other_called = false;

            PhanEventHub.Subscribe<TestEvent>(Record);
            PhanEventHub.Subscribe<OtherEvent>(_ => other_called = true);

            PhanEventHub.Clear();
            PhanEventHub.Broadcast(new TestEvent { Value = 1 });
            PhanEventHub.Broadcast(new OtherEvent());

            Assert.That(_values, Is.Empty);
            Assert.That(other_called, Is.False);
        }

        [Test]
        public void Subscribe_AfterClear_Works()
        {
            PhanEventHub.Subscribe<TestEvent>(Record);
            PhanEventHub.Clear();
            PhanEventHub.Subscribe<TestEvent>(Record);

            PhanEventHub.Broadcast(new TestEvent { Value = 4 });

            Assert.That(_values, Is.EqualTo(new[] { 4 }));
        }

        [Test]
        public void ThrowingHandler_IsLoggedAndOthersStillRun()
        {
            PhanConfigHub.Clear();
            PhanLogHub.BootUp();
            PhanLogHub.LogEvent += OnLog;

            PhanEventHub.Subscribe<TestEvent>(_ => throw new InvalidOperationException("boom"));
            PhanEventHub.Subscribe<TestEvent>(Record);

            PhanEventHub.Broadcast(new TestEvent { Value = 7 });

            Assert.That(_values, Is.EqualTo(new[] { 7 }));
            Assert.That(_logs, Has.Exactly(1).Contains("[ERROR] PhanEventHub: Handler of Event(TestEvent) threw an exception"));
            Assert.That(_logs[0], Does.Contain("System.InvalidOperationException: boom"));
        }

        [Test]
        public void UnsubscribeDuringBroadcast_FinishesCurrentBroadcast()
        {
            Action<TestEvent> remover = _ => PhanEventHub.Unsubscribe<TestEvent>(Record);

            PhanEventHub.Subscribe(remover);
            PhanEventHub.Subscribe<TestEvent>(Record);

            PhanEventHub.Broadcast(new TestEvent { Value = 1 });
            PhanEventHub.Broadcast(new TestEvent { Value = 2 });

            Assert.That(_values, Is.EqualTo(new[] { 1 }));
        }
    }
}
