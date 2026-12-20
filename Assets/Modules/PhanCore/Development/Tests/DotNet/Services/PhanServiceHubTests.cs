using System.Collections.Generic;
using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanServiceHubTests
    {
        private interface ITestService : IPhanService { }

        private class TestService : ITestService { }

        private class OtherService : IPhanService { }

        private List<string> _logs;

        [SetUp]
        public void SetUp()
        {
            PhanServiceHub.Clear();
            PhanConfigHub.Clear();
            PhanLogHub.BootUp();

            _logs = new();
            PhanLogHub.LogEvent += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            PhanLogHub.LogEvent -= OnLog;
            PhanLogHub.ShutDown();
            PhanServiceHub.Clear();
        }

        private void OnLog(PhanLogLevel level, string line) => _logs.Add(line);

        [Test]
        public void Register_ThenGet_ReturnsService()
        {
            TestService service = new();

            PhanServiceHub.Register<ITestService>(service);

            Assert.That(PhanServiceHub.Get<ITestService>(), Is.SameAs(service));
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void Register_UnderInterface_IsNotFoundByClass()
        {
            PhanServiceHub.Register<ITestService>(new TestService());

            Assert.That(PhanServiceHub.TryGet(out TestService _), Is.False);
        }

        [Test]
        public void Register_Twice_ReplacesAndWarns()
        {
            TestService second = new();

            PhanServiceHub.Register<ITestService>(new TestService());
            PhanServiceHub.Register<ITestService>(second);

            Assert.That(PhanServiceHub.Get<ITestService>(), Is.SameAs(second));
            Assert.That(_logs, Has.Exactly(1).Contains("[WARNING] PhanServiceHub: Service(ITestService) is already registered: Replacing it"));
        }

        [Test]
        public void Register_Null_IsIgnoredAndWarns()
        {
            TestService service = new();

            PhanServiceHub.Register<ITestService>(service);
            PhanServiceHub.Register<ITestService>(null);

            Assert.That(PhanServiceHub.Get<ITestService>(), Is.SameAs(service));
            Assert.That(_logs, Has.Exactly(1).Contains("[WARNING] PhanServiceHub: Service(ITestService) is null: Ignoring Registration"));
        }

        [Test]
        public void Get_Unregistered_ReturnsNullAndLogsError()
        {
            Assert.That(PhanServiceHub.Get<ITestService>(), Is.Null);
            Assert.That(_logs, Has.Exactly(1).Contains("[ERROR] PhanServiceHub: Service(ITestService) is not registered: Returning null"));
        }

        [Test]
        public void TryGet_Registered_ReturnsTrueAndService()
        {
            TestService service = new();

            PhanServiceHub.Register<ITestService>(service);

            Assert.That(PhanServiceHub.TryGet(out ITestService found), Is.True);
            Assert.That(found, Is.SameAs(service));
        }

        [Test]
        public void TryGet_Unregistered_ReturnsFalseWithoutLog()
        {
            Assert.That(PhanServiceHub.TryGet(out ITestService found), Is.False);
            Assert.That(found, Is.Null);
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void Unregister_RemovesService()
        {
            PhanServiceHub.Register<ITestService>(new TestService());
            PhanServiceHub.Unregister<ITestService>();

            Assert.That(PhanServiceHub.TryGet(out ITestService _), Is.False);
        }

        [Test]
        public void Unregister_ThenRegister_SwapsWithoutWarning()
        {
            TestService second = new();

            PhanServiceHub.Register<ITestService>(new TestService());
            PhanServiceHub.Unregister<ITestService>();
            PhanServiceHub.Register<ITestService>(second);

            Assert.That(PhanServiceHub.Get<ITestService>(), Is.SameAs(second));
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void Unregister_NotRegistered_DoesNothing()
        {
            Assert.DoesNotThrow(() => PhanServiceHub.Unregister<ITestService>());
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void ServiceTypes_AreSeparate()
        {
            TestService test_service = new();
            OtherService other_service = new();

            PhanServiceHub.Register<ITestService>(test_service);
            PhanServiceHub.Register(other_service);

            Assert.That(PhanServiceHub.Get<ITestService>(), Is.SameAs(test_service));
            Assert.That(PhanServiceHub.Get<OtherService>(), Is.SameAs(other_service));
        }

        [Test]
        public void ClearOfType_RemovesOnlyThatType()
        {
            PhanServiceHub.Register<ITestService>(new TestService());
            PhanServiceHub.Register(new OtherService());

            PhanServiceHub.Clear<ITestService>();

            Assert.That(PhanServiceHub.TryGet(out ITestService _), Is.False);
            Assert.That(PhanServiceHub.TryGet(out OtherService _), Is.True);
        }

        [Test]
        public void Clear_RemovesEveryType()
        {
            PhanServiceHub.Register<ITestService>(new TestService());
            PhanServiceHub.Register(new OtherService());

            PhanServiceHub.Clear();

            Assert.That(PhanServiceHub.TryGet(out ITestService _), Is.False);
            Assert.That(PhanServiceHub.TryGet(out OtherService _), Is.False);
        }
    }
}
