using NUnit.Framework;
using System;

namespace StandGuard.Tests.EditMode
{
    /// <summary>
    /// Tests for the EventBus publish/subscribe system.
    /// </summary>
    public class EventBusTests
    {
        [SetUp]
        public void SetUp()
        {
            // Clear EventBus before each test
            EventBus.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
        }

        [Test]
        public void Subscribe_AndPublish_CallsHandler()
        {
            // Arrange
            bool handlerCalled = false;
            EventBus.Subscribe<TestEvent>(e => handlerCalled = true);

            // Act
            EventBus.Publish(new TestEvent());

            // Assert
            Assert.IsTrue(handlerCalled, "Event handler should have been called");
        }

        [Test]
        public void Publish_WithData_PassesDataToHandler()
        {
            // Arrange
            string receivedData = null;
            EventBus.Subscribe<TestEventWithData>(e => receivedData = e.Data);

            // Act
            EventBus.Publish(new TestEventWithData { Data = "TestValue" });

            // Assert
            Assert.AreEqual("TestValue", receivedData);
        }

        [Test]
        public void Unsubscribe_StopsReceivingEvents()
        {
            // Arrange
            int callCount = 0;
            Action<TestEvent> handler = e => callCount++;

            EventBus.Subscribe(handler);
            EventBus.Publish(new TestEvent()); // Should increment

            // Act
            EventBus.Unsubscribe(handler);
            EventBus.Publish(new TestEvent()); // Should NOT increment

            // Assert
            Assert.AreEqual(1, callCount, "Handler should only have been called once before unsubscribe");
        }

        [Test]
        public void MultipleSubscribers_AllReceiveEvent()
        {
            // Arrange
            int subscriber1Calls = 0;
            int subscriber2Calls = 0;

            EventBus.Subscribe<TestEvent>(e => subscriber1Calls++);
            EventBus.Subscribe<TestEvent>(e => subscriber2Calls++);

            // Act
            EventBus.Publish(new TestEvent());

            // Assert
            Assert.AreEqual(1, subscriber1Calls);
            Assert.AreEqual(1, subscriber2Calls);
        }

        [Test]
        public void Clear_RemovesAllSubscribers()
        {
            // Arrange
            int callCount = 0;
            EventBus.Subscribe<TestEvent>(e => callCount++);

            // Act
            EventBus.Clear();
            EventBus.Publish(new TestEvent());

            // Assert
            Assert.AreEqual(0, callCount, "No handlers should remain after Clear()");
        }

        [Test]
        public void DifferentEventTypes_AreIndependent()
        {
            // Arrange
            bool testEventCalled = false;
            bool otherEventCalled = false;

            EventBus.Subscribe<TestEvent>(e => testEventCalled = true);
            EventBus.Subscribe<TestEventWithData>(e => otherEventCalled = true);

            // Act
            EventBus.Publish(new TestEvent());

            // Assert
            Assert.IsTrue(testEventCalled, "TestEvent handler should be called");
            Assert.IsFalse(otherEventCalled, "TestEventWithData handler should NOT be called");
        }

        [Test]
        public void CooperStateChangedEvent_ContainsCorrectData()
        {
            // Arrange
            CooperState receivedOld = CooperState.White;
            CooperState receivedNew = CooperState.White;

            EventBus.Subscribe<CooperStateChangedEvent>(e =>
            {
                receivedOld = e.PreviousState;
                receivedNew = e.NewState;
            });

            // Act
            EventBus.Publish(new CooperStateChangedEvent
            {
                PreviousState = CooperState.Yellow,
                NewState = CooperState.Orange
            });

            // Assert
            Assert.AreEqual(CooperState.Yellow, receivedOld);
            Assert.AreEqual(CooperState.Orange, receivedNew);
        }

        [Test]
        public void VerbalCommandEvent_ContainsPhaseAndPhrase()
        {
            // Arrange
            VerbalPhase receivedPhase = VerbalPhase.None;
            string receivedPhrase = null;

            EventBus.Subscribe<VerbalCommandIssuedEvent>(e =>
            {
                receivedPhase = e.Phase;
                receivedPhrase = e.PhraseId;
            });

            // Act
            EventBus.Publish(new VerbalCommandIssuedEvent
            {
                Phase = VerbalPhase.Tell,
                PhraseId = "back_off",
                Source = InputSource.Voice
            });

            // Assert
            Assert.AreEqual(VerbalPhase.Tell, receivedPhase);
            Assert.AreEqual("back_off", receivedPhrase);
        }

        // Test event types
        private struct TestEvent { }

        private struct TestEventWithData
        {
            public string Data;
        }
    }
}
