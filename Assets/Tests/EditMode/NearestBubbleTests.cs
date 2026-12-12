using System.Collections.Generic;
using Bubbling.Simulation.Bubbles;
using Bubbling.Simulation.Planets;
using NUnit.Framework;
using UnityEngine;

namespace Bubbling.Tests.EditMode
{
    public class NearestBubbleTests
    {
        [Test]
        [Category("PrePush")]
        public void NearestBubble_IsTheOneWithTheSmallestArc_FromThePlayer()
        {
            var bubbles = new List<BubbleState>
            {
                At(new Vector3(0f, -1f, 0.1f)),
                At(new Vector3(1f, 0.2f, 0f)),
                At(new Vector3(0f, 0.5f, 1f)),
            };

            Assert.That(NearestBubble.Index(Vector3.up, bubbles), Is.EqualTo(2));
        }

        [Test]
        [Category("PrePush")]
        public void NearestBubble_IgnoresHeight_AndMeasuresAlongTheSurface()
        {
            // The second Bubble is higher but closer along the surface.
            var bubbles = new List<BubbleState>
            {
                At(new Vector3(1f, 1f, 0f), 0f),
                At(new Vector3(0f, 2f, 1f), 8f),
            };

            Assert.That(NearestBubble.Index(Vector3.up, bubbles), Is.EqualTo(1));
        }

        [Test]
        [Category("PrePush")]
        public void NearestBubble_IsTheFirst_OnATie()
        {
            var bubbles = new List<BubbleState> { At(Vector3.right), At(Vector3.left) };

            Assert.That(NearestBubble.Index(Vector3.up, bubbles), Is.EqualTo(0));
        }

        [Test]
        [Category("PrePush")]
        public void NearestBubble_IsNone_WhenNoBubbleIsLeft()
        {
            Assert.That(NearestBubble.Index(Vector3.up, new List<BubbleState>()), Is.EqualTo(-1));
        }

        private static BubbleState At(Vector3 up, float height = 2f)
        {
            return new BubbleState(null, BubbleSize.Small, TangentFrame.Create(up, Vector3.forward), height, 0f, 0f);
        }
    }
}
