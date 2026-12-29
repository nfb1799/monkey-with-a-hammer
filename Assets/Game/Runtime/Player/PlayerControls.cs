using UnityEngine;
using UnityEngine.InputSystem;

namespace MonkeyHammer
{
    public struct PlayerInputs
    {
        /// <summary>World direction on the ground, length 0 to 1.</summary>
        public Vector3 Move;
        /// <summary>World direction on the ground, or zero to keep the last aim.</summary>
        public Vector3 Aim;
        public bool RollPressed, SwingPressed, SwingHeld;
    }

    public interface IPlayerControls
    {
        PlayerInputs Read(Vector3 playerPosition);
    }

    /// <summary>Keyboard, mouse and gamepad.</summary>
    public sealed class DeviceControls : IPlayerControls, System.IDisposable
    {
        readonly InputAction move, aim, swing, roll;
        static bool usingPad;

        /// <summary>Whether the last input came from a gamepad, so hints can name the right button.</summary>
        public static bool UsingPad => usingPad;

        public DeviceControls()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");
            aim = new InputAction("Aim", InputActionType.Value, "<Gamepad>/rightStick");
            swing = new InputAction("Swing", InputActionType.Button, "<Mouse>/leftButton");
            swing.AddBinding("<Gamepad>/buttonWest");
            roll = new InputAction("Roll", InputActionType.Button, "<Keyboard>/space");
            roll.AddBinding("<Gamepad>/buttonSouth");
            move.Enable(); aim.Enable(); swing.Enable(); roll.Enable();
        }

        public void Dispose() { move.Dispose(); aim.Dispose(); swing.Dispose(); roll.Dispose(); }

        public PlayerInputs Read(Vector3 playerPosition)
        {
            var camera = Camera.main;
            if (!camera) return default;
            if (move.activeControl != null) usingPad = move.activeControl.device is Gamepad;
            if (aim.activeControl != null) usingPad = true;
            if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0f) usingPad = false;

            var inputs = new PlayerInputs
            {
                Move = ToGround(camera, move.ReadValue<Vector2>()),
                RollPressed = roll.WasPressedThisFrame(),
                SwingPressed = swing.WasPressedThisFrame(),
                SwingHeld = swing.IsPressed()
            };
            if (usingPad)
            {
                var stick = ToGround(camera, aim.ReadValue<Vector2>());
                inputs.Aim = stick.sqrMagnitude > 0.1f ? stick.normalized : inputs.Move.normalized;
            }
            else if (Mouse.current != null)
            {
                var ray = camera.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (new Plane(Vector3.up, playerPosition).Raycast(ray, out float d))
                    inputs.Aim = Flat.Direction(playerPosition, ray.GetPoint(d), Vector3.zero);
            }
            return inputs;
        }

        static Vector3 ToGround(Camera camera, Vector2 stick)
        {
            var forward = Flat.Of(camera.transform.forward).normalized;
            var right = Flat.Of(camera.transform.right).normalized;
            return Vector3.ClampMagnitude(right * stick.x + forward * stick.y, 1f);
        }
    }
}
