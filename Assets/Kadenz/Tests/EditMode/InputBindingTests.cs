using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kadenz.Tests.EditMode
{
    /// <summary>Acceptance 2: keyboard and gamepad drive the same actions, together and after hot-plugging.</summary>
    public class InputBindingTests : InputTestFixture
    {
        private const string ActionsPath = "Assets/Kadenz/Hub/KadenzControls.inputactions";

        private InputActionAsset _asset;
        private InputAction _move;
        private InputAction _dash;
        private InputAction _interact;
        private InputAction _use;
        private InputAction _drop;

        public override void Setup()
        {
            base.Setup();
            _asset = InputActionAsset.FromJson(File.ReadAllText(ActionsPath));
            var map = _asset.FindActionMap("Crew", true);
            _move = map.FindAction("Move", true);
            _dash = map.FindAction("Dash", true);
            _interact = map.FindAction("Interact", true);
            _use = map.FindAction("Use", true);
            _drop = map.FindAction("Drop", true);
            map.FindAction("Throw", true);
            map.Enable();
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(_asset);
            base.TearDown();
        }

        [Test]
        public void Keyboard_WasdMoves_SpaceDashes_EInteracts_FUses_GDrops()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();

            Press(keyboard.dKey);
            Assert.That(_move.ReadValue<Vector2>().x, Is.EqualTo(1f).Within(1e-3f));
            Release(keyboard.dKey);

            Press(keyboard.wKey);
            Assert.That(_move.ReadValue<Vector2>().y, Is.EqualTo(1f).Within(1e-3f));
            Release(keyboard.wKey);

            Press(keyboard.spaceKey);
            Assert.That(_dash.WasPressedThisFrame(), Is.True);
            Release(keyboard.spaceKey);

            Press(keyboard.eKey);
            Assert.That(_interact.WasPressedThisFrame(), Is.True);
            Release(keyboard.eKey);

            Press(keyboard.fKey);
            Assert.That(_use.WasPressedThisFrame(), Is.True);
            Release(keyboard.fKey);

            Press(keyboard.gKey);
            Assert.That(_drop.WasPressedThisFrame(), Is.True);
        }

        [Test]
        public void Gamepad_StickMoves_SouthDashes_WestInteracts_NorthUses_EastDrops()
        {
            var gamepad = InputSystem.AddDevice<Gamepad>();

            Set(gamepad.leftStick, new Vector2(0f, 1f));
            Assert.That(_move.ReadValue<Vector2>().y, Is.GreaterThan(0.9f));
            Set(gamepad.leftStick, Vector2.zero);

            Press(gamepad.buttonSouth);
            Assert.That(_dash.WasPressedThisFrame(), Is.True);
            Release(gamepad.buttonSouth);

            Press(gamepad.buttonWest);
            Assert.That(_interact.WasPressedThisFrame(), Is.True);
            Release(gamepad.buttonWest);

            Press(gamepad.buttonNorth);
            Assert.That(_use.WasPressedThisFrame(), Is.True);
            Release(gamepad.buttonNorth);

            Press(gamepad.buttonEast);
            Assert.That(_drop.WasPressedThisFrame(), Is.True);
        }

        [Test]
        public void PilotMap_MouseAndGamepadFire_WhileTheOtherMoves()
        {
            var map = _asset.FindActionMap("Pilot", true);
            map.Enable();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var gamepad = InputSystem.AddDevice<Gamepad>();

            Press(keyboard.aKey);
            Set(gamepad.rightTrigger, 1f);
            Press(mouse.rightButton);
            Assert.That(map.FindAction("Move", true).ReadValue<Vector2>().x, Is.EqualTo(-1f).Within(1e-3f));
            Assert.That(map.FindAction("Primary", true).IsPressed(), Is.True);
            Assert.That(map.FindAction("Secondary", true).IsPressed(), Is.True);
            Assert.That(map.FindAction("Special", true).IsPressed(), Is.False);

            Release(mouse.rightButton);
            Press(mouse.leftButton);
            Press(gamepad.buttonSouth);
            Assert.That(map.FindAction("Primary", true).IsPressed(), Is.True);
            Assert.That(map.FindAction("Secondary", true).IsPressed(), Is.False);
            Assert.That(map.FindAction("Special", true).IsPressed(), Is.True);
        }

        [Test]
        public void KeyboardAndGamepad_WorkAtTheSameTime()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var gamepad = InputSystem.AddDevice<Gamepad>();

            Set(gamepad.leftStick, new Vector2(-1f, 0f));
            Assert.That(_move.ReadValue<Vector2>().x, Is.LessThan(-0.9f));

            Press(keyboard.spaceKey);
            Assert.That(_dash.WasPressedThisFrame(), Is.True);
        }

        [Test]
        public void GamepadPluggedInLater_WorksImmediately_AndUnpluggingKeepsKeyboard()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();

            var gamepad = InputSystem.AddDevice<Gamepad>();
            Press(gamepad.buttonSouth);
            Assert.That(_dash.WasPressedThisFrame(), Is.True);
            Release(gamepad.buttonSouth);

            InputSystem.RemoveDevice(gamepad);
            Press(keyboard.aKey);
            Assert.That(_move.ReadValue<Vector2>().x, Is.EqualTo(-1f).Within(1e-3f));
        }
    }
}
