using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Unity.TinyCharacterController.Brain;
using Unity.TinyCharacterController.Check;
using Unity.TinyCharacterController.Control;
using Unity.TinyCharacterController.Effect;
using Unity.TinyCharacterController.Modifier;
using UnityEngine;
using UnityEngine.TestTools;

namespace Unity.TinyCharacterController.Test
{
    /// <summary>
    /// Tests for CharacterBrain2D, GroundCheck2D and HeadContactCheck2D on a stage built with BoxCollider2D,
    /// and for one-way platforms (OneWayPlatform2D) and moving platforms (MoveWithPlatform) with them.
    /// The stage is built in code: the ground's top surface is at y = 0.
    /// </summary>
    public class Physics2DSupportTest
    {
        private const float Tolerance = 0.05f;

        private static readonly FieldInfo EnvironmentLayerField =
            typeof(CharacterSettings).GetField("_environmentLayer", BindingFlags.NonPublic | BindingFlags.Instance);

        private readonly List<GameObject> _objects = new();

        [SetUp]
        public void SetUp()
        {
            var camera = new GameObject("Main Camera") { tag = "MainCamera" };
            camera.AddComponent<Camera>();
            camera.transform.position = new Vector3(0, 0, -10);
            _objects.Add(camera);

            CreateBox("Ground", new Vector2(0, -0.5f), new Vector2(40, 1));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _objects)
                Object.Destroy(obj);
            _objects.Clear();
        }

        [Test]
        public void 環境レイヤーのフィールドを参照できる()
        {
            Assert.That(EnvironmentLayerField, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator 落下してBoxCollider2Dの地面に着地する()
        {
            var player = CreatePlayer(new Vector3(0, 2, 0));
            var groundCheck = player.GetComponent<GroundCheck2D>();

            yield return new WaitForSeconds(1.5f);

            Assert.That(player.transform.position.y, Is.InRange(0f, Tolerance));
            Assert.That(groundCheck.IsOnGround, Is.True);
            Assert.That(groundCheck.IsFirmlyOnGround, Is.True);
            Assert.That(groundCheck.GroundObject.name, Is.EqualTo("Ground"));
        }

        [UnityTest]
        public IEnumerator 着地した後は地面に留まる()
        {
            var player = CreatePlayer(new Vector3(0, 0.5f, 0));

            yield return new WaitForSeconds(1.0f);
            var landed = player.transform.position.y;
            yield return new WaitForSeconds(1.0f);

            Assert.That(landed, Is.InRange(0f, Tolerance));
            Assert.That(player.transform.position.y, Is.EqualTo(landed).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator 壁で止まる()
        {
            // The wall's left surface is at x = 2.
            CreateBox("Wall", new Vector2(2.5f, 2.5f), new Vector2(1, 5));
            var player = CreatePlayer(new Vector3(0, 0.05f, 0));
            var move = player.GetComponent<MoveControl>();
            var radius = player.GetComponent<CharacterSettings>().Radius;

            yield return new WaitForSeconds(0.3f);
            move.Move(Vector2.right);
            yield return new WaitForSeconds(2.0f);

            var x = player.transform.position.x;
            Assert.That(x, Is.LessThanOrEqualTo(2 - radius + 0.001f));
            Assert.That(x, Is.GreaterThan(2 - radius - Tolerance));
            Assert.That(player.GetComponent<GroundCheck2D>().IsOnGround, Is.True);
        }

        [UnityTest]
        public IEnumerator 壁にめり込んだ位置から押し出され壁を抜けない()
        {
            // The wall's left surface is at x = 2. Start 0.1 inside the wall.
            CreateBox("Wall", new Vector2(2.5f, 2.5f), new Vector2(1, 5));
            var radius = 0.5f;
            var player = CreatePlayer(new Vector3(2 - radius + 0.1f, 0.05f, 0));
            var move = player.GetComponent<MoveControl>();
            radius = player.GetComponent<CharacterSettings>().Radius;

            yield return new WaitForSeconds(0.3f);
            move.Move(Vector2.right);
            yield return new WaitForSeconds(1.0f);

            var x = player.transform.position.x;
            Assert.That(x, Is.LessThanOrEqualTo(2 - radius + 0.001f));
            Assert.That(x, Is.GreaterThan(2 - radius - Tolerance));
        }

        [UnityTest]
        public IEnumerator 動くKinematicのコライダーにめり込まれると押し出される()
        {
            var player = CreatePlayer(new Vector3(0, 0.05f, 0));
            var radius = player.GetComponent<CharacterSettings>().Radius;

            // A Kinematic box (1 x 1) moved by its Transform from the left into the character.
            var pusher = new GameObject("Pusher");
            pusher.transform.position = new Vector2(-3f, 0.6f);
            var body = pusher.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            pusher.AddComponent<BoxCollider2D>().size = Vector2.one;
            _objects.Add(pusher);

            yield return new WaitForSeconds(0.3f);
            for (var time = 0f; time < 1.0f; time += Time.deltaTime)
            {
                // The box's right surface reaches x = 0.5, past the character's center.
                var x = Mathf.Lerp(-3f, 0f, time / 0.8f);
                pusher.transform.position = new Vector2(x, 0.6f);
                body.position = pusher.transform.position;
                yield return null;
            }

            // The character is pushed to the right of the box.
            Assert.That(player.transform.position.x, Is.GreaterThanOrEqualTo(0.5f + radius - 0.001f));
            Assert.That(player.transform.position.y, Is.InRange(0f, Tolerance));
        }

        [UnityTest]
        public IEnumerator ジャンプして天井で止まる()
        {
            // The ceiling's bottom surface is at y = 2.5.
            CreateBox("Ceiling", new Vector2(0, 3f), new Vector2(4, 1));
            var player = CreatePlayer(new Vector3(0, 0.05f, 0));
            var jump = player.GetComponent<JumpControl>();
            var height = player.GetComponent<CharacterSettings>().Height;
            jump.JumpHeight = 4;

            yield return new WaitForSeconds(0.3f);
            jump.ForceJump();

            var maxY = player.transform.position.y;
            var touchedCeiling = false;
            for (var time = 0f; time < 1.5f; time += Time.deltaTime)
            {
                yield return null;
                maxY = Mathf.Max(maxY, player.transform.position.y);
                touchedCeiling |= player.GetComponent<HeadContactCheck2D>().IsHeadContact;
            }

            Assert.That(maxY, Is.LessThanOrEqualTo(2.5f - height + 0.001f));
            Assert.That(maxY, Is.GreaterThan(2.5f - height - 0.2f));
            Assert.That(touchedCeiling, Is.True);
            Assert.That(player.transform.position.y, Is.InRange(0f, Tolerance));
        }

        [UnityTest]
        public IEnumerator 向きが左右に切り替わる()
        {
            var player = CreatePlayer(new Vector3(0, 0.05f, 0));
            var brain = player.GetComponent<CharacterBrain2D>();
            var move = player.GetComponent<MoveControl>();

            yield return new WaitForSeconds(0.2f);
            // MoveControl requests the direction after the speed exceeds the stop threshold.
            move.Move(Vector2.left);
            yield return new WaitForSeconds(0.2f);

            Assert.That(brain.IsFacingRight, Is.False);
            Assert.That(Quaternion.Angle(player.transform.rotation, Quaternion.Euler(0, 180, 0)), Is.LessThan(0.01f));

            move.Move(Vector2.right);
            yield return new WaitForSeconds(0.2f);

            Assert.That(brain.IsFacingRight, Is.True);
            Assert.That(Quaternion.Angle(player.transform.rotation, Quaternion.identity), Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator Z座標は変わらない()
        {
            var player = CreatePlayer(new Vector3(0, 1, 0.5f));
            var move = player.GetComponent<MoveControl>();

            yield return new WaitForSeconds(0.5f);
            move.Move(new Vector2(1, 1));
            yield return new WaitForSeconds(0.5f);

            Assert.That(player.transform.position.z, Is.EqualTo(0.5f));
        }

        [UnityTest]
        public IEnumerator 一方通行の足場は横からすり抜ける()
        {
            // A one-way platform on the ground. Its top surface (y = 1) is above the character's feet.
            CreateOneWayPlatform("OneWay", new Vector2(2, 0.5f), new Vector2(1, 1));
            var player = CreatePlayer(new Vector3(0, 0.05f, 0));
            var move = player.GetComponent<MoveControl>();

            yield return new WaitForSeconds(0.3f);
            move.Move(Vector2.right);
            yield return new WaitForSeconds(2.0f);

            Assert.That(player.transform.position.x, Is.GreaterThan(3f));
            Assert.That(player.transform.position.y, Is.InRange(0f, Tolerance));
        }

        [UnityTest]
        public IEnumerator 一方通行の足場に上から着地する()
        {
            // The top surface is at y = 2.
            CreateOneWayPlatform("OneWay", new Vector2(0, 1.5f), new Vector2(4, 1));
            var player = CreatePlayer(new Vector3(0, 4, 0));
            var groundCheck = player.GetComponent<GroundCheck2D>();

            yield return new WaitForSeconds(1.5f);

            Assert.That(player.transform.position.y, Is.InRange(2f, 2f + Tolerance));
            Assert.That(groundCheck.IsFirmlyOnGround, Is.True);
            Assert.That(groundCheck.GroundObject.name, Is.EqualTo("OneWay"));
        }

        [UnityTest]
        public IEnumerator 一方通行の足場を下から抜けて上に乗る()
        {
            // The bottom surface is at y = 1 and the top surface is at y = 2.
            CreateOneWayPlatform("OneWay", new Vector2(0, 1.5f), new Vector2(4, 1));
            var player = CreatePlayer(new Vector3(0, 0.05f, 0));
            var jump = player.GetComponent<JumpControl>();
            var head = player.GetComponent<HeadContactCheck2D>();
            jump.JumpHeight = 4;

            yield return new WaitForSeconds(0.3f);
            jump.ForceJump();

            var touchedHead = false;
            for (var time = 0f; time < 2.0f; time += Time.deltaTime)
            {
                yield return null;
                touchedHead |= head.IsHeadContact;
            }

            Assert.That(touchedHead, Is.False);
            Assert.That(player.transform.position.y, Is.InRange(2f, 2f + Tolerance));
            Assert.That(player.GetComponent<GroundCheck2D>().GroundObject.name, Is.EqualTo("OneWay"));
        }

        [UnityTest]
        public IEnumerator 動く一方通行の足場に横から重なられても押されない()
        {
            var player = CreatePlayer(new Vector3(0, 0.05f, 0));
            var platform = CreateOneWayPlatform("OneWay", new Vector2(-3, 0.6f), Vector2.one);

            yield return new WaitForSeconds(0.3f);
            var startX = player.transform.position.x;
            yield return MoveTo(platform, new Vector2(3, 0.6f), 1.0f);

            Assert.That(player.transform.position.x, Is.EqualTo(startX).Within(0.001f));
            Assert.That(player.transform.position.y, Is.InRange(0f, Tolerance));
        }

        [UnityTest]
        public IEnumerator 動く一方通行の足場に乗って横に運ばれる()
        {
            var platform = CreateOneWayPlatform("OneWay", new Vector2(0, 1.5f), new Vector2(2, 1));
            var player = CreatePlayer(new Vector3(0, 2.05f, 0), true);

            yield return new WaitForSeconds(0.5f);
            yield return MoveTo(platform, new Vector2(3, 1.5f), 1.0f);
            yield return new WaitForSeconds(0.3f);

            Assert.That(player.transform.position.x, Is.EqualTo(3f).Within(Tolerance));
            Assert.That(player.transform.position.y, Is.InRange(2f, 2f + Tolerance));
        }

        [UnityTest]
        public IEnumerator 動く一方通行の足場に乗って上下に運ばれる()
        {
            var platform = CreateOneWayPlatform("OneWay", new Vector2(0, 1.5f), new Vector2(2, 1));
            var player = CreatePlayer(new Vector3(0, 2.05f, 0), true);
            var lowest = float.MaxValue;

            yield return new WaitForSeconds(0.5f);
            yield return MoveTo(platform, new Vector2(0, 3.5f), 1.0f,
                () => lowest = Mathf.Min(lowest, player.transform.position.y - (platform.transform.position.y + 0.5f)));
            yield return new WaitForSeconds(0.3f);

            // The top surface is at y = 4. The character does not fall through while the platform moves up.
            Assert.That(player.transform.position.y, Is.InRange(4f, 4f + Tolerance));
            Assert.That(lowest, Is.GreaterThan(-0.2f));

            yield return MoveTo(platform, new Vector2(0, 1.5f), 1.0f);
            yield return new WaitForSeconds(0.3f);

            Assert.That(player.transform.position.y, Is.InRange(2f, 2f + Tolerance));
        }

        [UnityTest]
        public IEnumerator 速度を引き継がない設定では動く足場から跳んでも流されない()
        {
            var platform = CreateOneWayPlatform("OneWay", new Vector2(0, 1.5f), new Vector2(20, 1));
            var player = CreatePlayer(new Vector3(0, 2.05f, 0), true);
            player.GetComponent<MoveWithPlatform>().InheritVelocityOnLeave = false;
            var jump = player.GetComponent<JumpControl>();

            yield return new WaitForSeconds(0.5f);

            // Move the platform to the right at 3 units per second, and jump while it moves.
            var start = platform.transform.position;
            var body = platform.GetComponent<Rigidbody2D>();
            var leftX = 0f;
            var jumpTime = -1f;
            for (var time = 0f; time < 0.8f; time += Time.deltaTime)
            {
                var position = start + new Vector3(3 * time, 0, 0);
                platform.transform.position = position;
                body.position = position;

                if (time >= 0.3f && jumpTime < 0)
                {
                    jump.ForceJump();
                    jumpTime = time;
                }

                // Measure from a few frames after the jump, when the character has left the platform.
                if (jumpTime >= 0 && time - jumpTime < 0.1f)
                    leftX = player.transform.position.x;

                yield return null;
            }

            Assert.That(player.GetComponent<GroundCheck2D>().IsOnGround, Is.False);
            Assert.That(player.transform.position.x - leftX, Is.EqualTo(0f).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator 無効の間に動く足場が動いても有効に戻したときに加わらない()
        {
            var platform = CreateOneWayPlatform("OneWay", new Vector2(0, 1.5f), new Vector2(2, 1));
            var player = CreatePlayer(new Vector3(0, 2.05f, 0), true);

            yield return new WaitForSeconds(0.5f);
            Assert.That(player.GetComponent<MoveWithPlatform>().OnPlatform, Is.True);

            player.SetActive(false);
            platform.transform.position = new Vector2(10, 1.5f);
            platform.GetComponent<Rigidbody2D>().position = new Vector2(10, 1.5f);
            player.transform.position = new Vector3(-5, 0.05f, 0);
            yield return null;
            player.SetActive(true);
            yield return new WaitForSeconds(0.5f);

            Assert.That(player.transform.position.x, Is.EqualTo(-5f).Within(0.001f));
            Assert.That(player.transform.position.y, Is.InRange(0f, Tolerance));
        }

        private GameObject CreateOneWayPlatform(string name, Vector2 center, Vector2 size)
        {
            // A Kinematic body so that the platform can be moved with Rigidbody2D.position.
            var platform = new GameObject(name);
            platform.transform.position = center;
            var body = platform.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            platform.AddComponent<BoxCollider2D>().size = size;
            platform.AddComponent<OneWayPlatform2D>();
            platform.AddComponent<MovePlatform>();
            _objects.Add(platform);
            return platform;
        }

        /// <summary>
        /// Moves the platform linearly from its position to the target in the given time.
        /// </summary>
        private static IEnumerator MoveTo(GameObject platform, Vector2 target, float seconds,
            System.Action onFrame = null)
        {
            var body = platform.GetComponent<Rigidbody2D>();
            var start = (Vector2)platform.transform.position;
            for (var time = 0f; time < seconds; time += Time.deltaTime)
            {
                var position = Vector2.Lerp(start, target, time / seconds);
                platform.transform.position = position;
                body.position = position;
                yield return null;
                onFrame?.Invoke();
            }

            platform.transform.position = target;
            body.position = target;
            yield return null;
        }

        private void CreateBox(string name, Vector2 center, Vector2 size)
        {
            var box = new GameObject(name);
            box.transform.position = center;
            box.AddComponent<BoxCollider2D>().size = size;
            _objects.Add(box);
        }

        private GameObject CreatePlayer(Vector3 position, bool withPlatform = false)
        {
            // Add all components before activating, so that the brain collects them in Awake.
            var player = new GameObject("Player");
            player.SetActive(false);
            player.transform.position = position;

            var settings = player.AddComponent<CharacterSettings>();
            EnvironmentLayerField.SetValue(settings, (LayerMask)(1 << LayerMask.NameToLayer("Default")));
            player.AddComponent<CharacterBrain2D>();
            player.AddComponent<GroundCheck2D>();
            player.AddComponent<HeadContactCheck2D>();
            player.AddComponent<Gravity>();
            player.AddComponent<MoveControl>();
            player.AddComponent<JumpControl>();
            if (withPlatform)
                player.AddComponent<MoveWithPlatform>();

            _objects.Add(player);
            player.SetActive(true);
            return player;
        }
    }
}
