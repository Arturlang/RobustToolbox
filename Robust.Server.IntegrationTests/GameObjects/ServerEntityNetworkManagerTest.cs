using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;
using Robust.Shared.Network.Messages;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Robust.Server.IntegrationTests.GameObjects
{
    internal sealed class ServerEntityNetworkManagerTest
    {
        [Test]
        public void TestMessageSort()
        {
            var tickA = new GameTick(5);
            var tickB = new GameTick(3);
            var channel = new Mock<INetChannel>().Object;
            var msgA = new MsgEntity() {MsgChannel = channel, Type = EntityMessageType.SystemMessage, SourceTick = tickA, Sequence = 10};
            var msgB = new MsgEntity() {MsgChannel = channel, Type = EntityMessageType.SystemMessage, SourceTick = tickA, Sequence = 13};
            var msgC = new MsgEntity() {MsgChannel = channel, Type = EntityMessageType.SystemMessage, SourceTick = tickA, Sequence = 12};
            var msgD = new MsgEntity() {MsgChannel = channel, Type = EntityMessageType.SystemMessage, SourceTick = tickA, Sequence = 14};
            var msgE = new MsgEntity() {MsgChannel = channel, Type = EntityMessageType.SystemMessage, SourceTick = tickB, Sequence = 7};
            var msgF = new MsgEntity() {MsgChannel = channel, Type = EntityMessageType.SystemMessage, SourceTick = tickB, Sequence = 4};

            var pq = new PriorityQueue<MsgEntity>(new ServerEntityManager.MessageSequenceComparer())
            {
                msgA,
                msgB,
                msgC,
                msgD,
                msgE,
                msgF
            };


            Assert.That(pq.Take(), Is.EqualTo(msgF));
            Assert.That(pq.Take(), Is.EqualTo(msgE));
            Assert.That(pq.Take(), Is.EqualTo(msgA));
            Assert.That(pq.Take(), Is.EqualTo(msgC));
            Assert.That(pq.Take(), Is.EqualTo(msgB));
            Assert.That(pq.Take(), Is.EqualTo(msgD));
        }

        /// <summary>
        ///     Messages of the same tick and sequence (0 for most) come out in the order they arrived.
        /// </summary>
        [Test]
        public void TestSameTickKeepsArrivalOrder()
        {
            var tick = new GameTick(5);
            var channel = new Mock<INetChannel>().Object;
            var pq = new PriorityQueue<(ulong, MsgEntity)>(new ServerEntityManager.ArrivalComparer());
            var sent = new List<MsgEntity>();
            for (ulong i = 1; i <= 20; i++)
            {
                var msg = new MsgEntity {MsgChannel = channel, Type = EntityMessageType.SystemMessage, SourceTick = tick};
                sent.Add(msg);
                pq.Add((i, msg));
            }

            foreach (var msg in sent)
            {
                Assert.That(pq.Take().Item2, Is.SameAs(msg));
            }
        }
    }
}
