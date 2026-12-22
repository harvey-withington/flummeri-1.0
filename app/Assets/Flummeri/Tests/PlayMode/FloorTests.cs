using Flummeri.UI.Widgets;
using NUnit.Framework;
using UnityEngine;

namespace Flummeri.PlayMode.Tests
{
    public sealed class FloorTests
    {
        private const float Clearance = 0.05f;

        private GameObject _panel = null!;
        private RectTransform _rect = null!;

        [SetUp]
        public void SetUp()
        {
            _panel = new GameObject("Panel", typeof(RectTransform));
            _rect = (RectTransform)_panel.transform;
            _rect.sizeDelta = new Vector2(2f, 1f); // 2 m by 1 m, centred on its position
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_panel);

        [Test]
        public void A_panel_pushed_through_the_floor_comes_back_up_to_the_clearance()
        {
            _rect.position = new Vector3(0f, -1.2f, 2f);
            Floor.KeepAbove(_rect, -1f, Clearance);
            Assert.That(_rect.position.y, Is.EqualTo(-0.45f).Within(0.0001f));
        }

        [Test]
        public void A_tilted_panel_is_lifted_by_its_lowest_corner()
        {
            _rect.SetPositionAndRotation(new Vector3(0f, 0.3f, 2f), Quaternion.Euler(0f, 0f, 90f)); // on its side: 2 m tall
            Floor.KeepAbove(_rect, 0f, Clearance);
            Assert.That(_rect.position.y, Is.EqualTo(1.05f).Within(0.0001f));
        }

        [Test]
        public void A_panel_below_the_real_floor_but_above_the_room_floor_stays_where_it_is()
        {
            _rect.position = new Vector3(0f, -0.2f, 2f);
            Floor.KeepAbove(_rect, -1f, Clearance);
            Assert.That(_rect.position.y, Is.EqualTo(-0.2f));
        }
    }
}
